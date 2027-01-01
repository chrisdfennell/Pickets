// File: Services/DesktopRightDragFenceSelector.cs
using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace Pickets.Services
{
    /// <summary>
    /// Global right-button "rubber-band" selection on the empty desktop.
    /// Shows a context menu with "Create fence here", "Create folder portal here…" or "Cancel".
    /// Multi-monitor & DPI aware.
    /// </summary>
    public sealed class DesktopRightDragFenceSelector : IDisposable
    {
        // ---------- Public static API ----------
        private static DesktopRightDragFenceSelector? _instance;

        public static void Start(Action<Rect> onConfirm, Action<Rect> onPortal, Action<Rect> onMonitor)
        {
            // Ensure WPF Application exists
            if (System.Windows.Application.Current == null)
                _ = new System.Windows.Application();

            _instance ??= new DesktopRightDragFenceSelector(onConfirm, onPortal, onMonitor);
            _instance.Hook();
        }

        public static void Stop()
        {
            if (_instance is null) return;
            _instance.Unhook();
            _instance.Dispose();
            _instance = null;
        }

        // ---------- Instance ----------
        private readonly Action<Rect> _onConfirm;
        private readonly Action<Rect> _onPortal;
        private readonly Action<Rect> _onMonitor;
        private IntPtr _hook = IntPtr.Zero;
        private LowLevelMouseProc? _proc;

        // Drag state (screen pixels)
        internal bool _rightDownOnDesktop;   // we've taken over the current right-press
        internal bool _dragging;             // movement passed the drag threshold
        internal POINT _ptStartPx;
        private POINT _ptLastPx;

        private const int DragThresholdPx = 6;

        // What the hook asks about the desktop; tests swap them so no real desktop is involved.
        internal static Func<bool> IconsVisible = DesktopHelper.AreIconsVisible;
        internal static Func<bool> DesktopUnderCursor = DesktopHelper.IsLikelyDesktopUnderCursor;
        // The icon check (asks Explorer, so never in the hook), how it's queued on the UI thread, and the
        // replayed press that gives a press on an icon back to Explorer (DESK-077).
        internal static Func<int, int, bool> EmptyDesktopAt = DesktopHelper.IsEmptyDesktopAt;
        internal static Action<Func<bool>, Action<bool>> AskExplorer = DesktopHelper.AskExplorer; // never on the UI thread (DESK-018)
        internal static Action<Action> Post = a => System.Windows.Application.Current?.Dispatcher.BeginInvoke(a);
        internal static Action HandBack = ReplayRightDown;

        // Gives a drag that was Explorer's back to it, from the press to the release point (DESK-077).
        internal static Action<POINT, POINT> HandBackDrag = ReplayRightDrag;

        /// <summary>Whether a released box opens the menu (DESK-074, DESK-077). A box released before its icon
        /// check ran that started on an icon (whatever its size) is handed to Explorer as a right-drag instead.</summary>
        internal static bool ShowsMenu(bool bigEnough, bool checkStart, Func<bool> startedOnEmpty, Action handBackDrag)
        {
            if (checkStart && !startedOnEmpty())
            {
                handBackDrag();
                return false;
            }
            return bigEnough;
        }

        // The current press still waits for its icon check (Windows' icons showing), and which press it is.
        private bool _iconCheckPending;
        private int _press;

        /// <summary>
        /// Runs on the UI thread just after a press taken while Windows' icons show: on an icon (or when Explorer
        /// can't be asked) the press is replayed to Explorer and the rest of the drag passes through (DESK-077).
        /// </summary>
        internal void ResolvePress()
        {
            if (!_iconCheckPending || !_rightDownOnDesktop) return;
            int press = _press;
            var start = _ptStartPx;
            AskExplorer(() => EmptyDesktopAt(start.X, start.Y), empty =>
            {
                // Released (or another press) before the answer: the release sorts it out itself.
                if (press != _press || !_iconCheckPending || !_rightDownOnDesktop) return;
                _iconCheckPending = false;
                if (empty) return; // empty desktop: Pickets' box
                _rightDownOnDesktop = false;
                _dragging = false;
                if (_overlay is not null) { try { _overlay.Close(); } catch { } _overlay = null; }
                HandBack();
            });
        }

        // Tag for right-clicks we synthesize ourselves, so the hook lets them through.
        private const long InjectedMarker = 0x0F0E;

        // Overlay
        private ScreenOverlay? _overlay;

        internal DesktopRightDragFenceSelector(Action<Rect> onConfirm, Action<Rect> onPortal, Action<Rect> onMonitor)
        {
            _onConfirm = onConfirm;
            _onPortal = onPortal;
            _onMonitor = onMonitor;
        }

        // ---------- Hook lifecycle ----------
        private void Hook()
        {
            if (_hook != IntPtr.Zero) return;
            _proc = MouseHookProc;
            using var curProcess = Process.GetCurrentProcess();
            using var curModule = curProcess.MainModule!;
            _hook = SetWindowsHookEx(WH_MOUSE_LL, _proc, GetModuleHandle(curModule.ModuleName), 0);
        }

        private void Unhook()
        {
            if (_hook == IntPtr.Zero) return;
            UnhookWindowsHookEx(_hook);
            _hook = IntPtr.Zero;
        }

        public void Dispose()
        {
            try { _overlay?.Close(); } catch { }
            _overlay = null;
        }

        // ---------- Mouse hook ----------
        internal IntPtr MouseHookProc(int nCode, IntPtr wParam, IntPtr lParam)
        {
            if (nCode >= 0)
            {
                var msg = (MouseMessage)wParam;
                var data = Marshal.PtrToStructure<MSLLHOOKSTRUCT>(lParam);

                // Let our own synthesized right-clicks flow straight to Explorer.
                if ((long)data.dwExtraInfo == InjectedMarker)
                    return CallNextHookEx(_hook, nCode, wParam, lParam);

                switch (msg)
                {
                    case MouseMessage.WM_RBUTTONDOWN:
                        // Cheap classification only — IsLikelyDesktopUnderCursor avoids the
                        // blocking LVM_HITTEST that must never run on a hook thread. While Windows'
                        // icons show, whether the press is on an icon is checked just after, on the
                        // UI thread; a press on an icon then goes back to Explorer (DESK-077).
                        if (DesktopUnderCursor())
                        {
                            // Take over this entire right-press. We must swallow BOTH the down
                            // and the up; swallowing only the up leaves the button "stuck down".
                            _rightDownOnDesktop = true;
                            _dragging = false;
                            _ptStartPx = data.pt;
                            _ptLastPx = data.pt;
                            _press++;
                            _iconCheckPending = IconsVisible();
                            if (_iconCheckPending) Post(ResolvePress);
                            return (IntPtr)1;
                        }
                        _rightDownOnDesktop = false;
                        _iconCheckPending = false;
                        break;

                    case MouseMessage.WM_MOUSEMOVE:
                        if (_rightDownOnDesktop)
                        {
                            _ptLastPx = data.pt;
                            if (!_dragging &&
                                (Math.Abs(data.pt.X - _ptStartPx.X) >= DragThresholdPx ||
                                 Math.Abs(data.pt.Y - _ptStartPx.Y) >= DragThresholdPx))
                            {
                                _dragging = true;
                                ShowOverlay();
                            }
                            if (_dragging) UpdateOverlay();
                        }
                        break;

                    case MouseMessage.WM_RBUTTONUP:
                        if (_rightDownOnDesktop)
                        {
                            _rightDownOnDesktop = false;
                            bool checkStart = _iconCheckPending; // released before the icon check ran
                            _iconCheckPending = false;

                            if (_dragging)
                            {
                                _dragging = false;
                                var rectDip = ScreenToDipRect(RectFromPointsPx(_ptStartPx, data.pt));
                                bool valid = rectDip.Width >= 16 && rectDip.Height >= 16;
                                var (start, end) = (_ptStartPx, data.pt);
                                void Finish(bool startedOnEmpty)
                                {
                                    if (ShowsMenu(valid, checkStart, () => startedOnEmpty, () => HandBackDrag(start, end)))
                                        OpenMenu(rectDip);
                                }
                                FinishSelection(() =>
                                {
                                    if (checkStart) AskExplorer(() => EmptyDesktopAt(start.X, start.Y), Finish);
                                    else Finish(true);
                                });
                            }
                            else
                            {
                                // Just a right-click, no drag: replay a clean right-click so
                                // Explorer shows its normal desktop menu.
                                SynthesizeRightClick();
                            }
                            return (IntPtr)1; // swallow the real up
                        }
                        break;
                }
            }
            return CallNextHookEx(_hook, nCode, wParam, lParam);
        }

        private void ShowOverlay()
        {
            var startPx = _ptStartPx;
            System.Windows.Application.Current!.Dispatcher.BeginInvoke(() =>
            {
                if (_overlay is not null) { try { _overlay.Close(); } catch { } _overlay = null; }
                _overlay = new ScreenOverlay(
                    new SolidColorBrush(System.Windows.Media.Color.FromArgb(200, 120, 180, 255)), 1.5,
                    new SolidColorBrush(System.Windows.Media.Color.FromArgb(55, 120, 180, 255)), 6, topmost: false);
                _overlay.Show();
                _overlay.UpdateRectPx(new Rect(startPx.X, startPx.Y, 0, 0));
            });
        }

        private void UpdateOverlay()
        {
            // BeginInvoke (non-blocking) so the hook thread never stalls on the UI thread.
            var r = RectFromPointsPx(_ptStartPx, _ptLastPx);
            var rectPx = new Rect(r.X, r.Y, r.Width, r.Height);
            System.Windows.Application.Current!.Dispatcher.BeginInvoke(() =>
            {
                _overlay?.UpdateRectPx(rectPx);
            });
        }

        private static void ReplayRightDown() =>
            mouse_event(MOUSEEVENTF_RIGHTDOWN, 0, 0, 0, (UIntPtr)InjectedMarker);

        // One batch, so nothing real gets in between; marked so our hook lets every part through. The move in the
        // middle is past Explorer's drag threshold before the end, so it starts its drag as for a real one.
        private static void ReplayRightDrag(POINT from, POINT to)
        {
            var mid = new POINT { X = (from.X + to.X) / 2, Y = (from.Y + to.Y) / 2 };
            var inputs = new[]
            {
                MouseInput(MOUSEEVENTF_MOVE | MOUSEEVENTF_ABSOLUTE | MOUSEEVENTF_VIRTUALDESK, from),
                MouseInput(MOUSEEVENTF_RIGHTDOWN, default),
                MouseInput(MOUSEEVENTF_MOVE | MOUSEEVENTF_ABSOLUTE | MOUSEEVENTF_VIRTUALDESK, mid),
                MouseInput(MOUSEEVENTF_MOVE | MOUSEEVENTF_ABSOLUTE | MOUSEEVENTF_VIRTUALDESK, to),
                MouseInput(MOUSEEVENTF_RIGHTUP, default),
            };
            SendInput((uint)inputs.Length, inputs, Marshal.SizeOf<INPUT>());
        }

        // Absolute coordinates run 0..65535 over the whole virtual desktop.
        private static INPUT MouseInput(uint flags, POINT pt)
        {
            int dx = 0, dy = 0;
            if ((flags & MOUSEEVENTF_ABSOLUTE) != 0)
            {
                int left = GetSystemMetrics(SM_XVIRTUALSCREEN), top = GetSystemMetrics(SM_YVIRTUALSCREEN);
                int width = Math.Max(2, GetSystemMetrics(SM_CXVIRTUALSCREEN)), height = Math.Max(2, GetSystemMetrics(SM_CYVIRTUALSCREEN));
                dx = (int)Math.Round((pt.X - left) * 65535.0 / (width - 1));
                dy = (int)Math.Round((pt.Y - top) * 65535.0 / (height - 1));
            }
            return new INPUT
            {
                type = INPUT_MOUSE,
                mi = new MOUSEINPUT { dx = dx, dy = dy, dwFlags = flags, dwExtraInfo = (IntPtr)InjectedMarker },
            };
        }

        private static void SynthesizeRightClick()
        {
            // Cursor is already at the release point; tag these so our hook passes them through.
            mouse_event(MOUSEEVENTF_RIGHTDOWN, 0, 0, 0, (UIntPtr)InjectedMarker);
            mouse_event(MOUSEEVENTF_RIGHTUP, 0, 0, 0, (UIntPtr)InjectedMarker);
        }

        // ---------- Selection complete / menu ----------
        private void FinishSelection(Action then)
        {
            System.Windows.Application.Current!.Dispatcher.BeginInvoke(
                new Action(() =>
                {
                    // Tear down overlay FIRST so it can't eat clicks
                    if (_overlay is not null)
                    {
                        _overlay.IsHitTestVisible = false;
                        try { _overlay.Hide(); } catch { }
                        try { _overlay.Close(); } catch { }
                        _overlay = null;
                    }

                    then();
                }),
                System.Windows.Threading.DispatcherPriority.Background);
        }

        private void OpenMenu(Rect rectDip)
        {
            // A tiny, activated owner window so the menu reliably receives the click —
            // Explorer (not us) was the foreground app during the drag, and a bare
            // ContextMenu popup with no active owner won't capture the mouse.
            var owner = new Window
            {
                WindowStyle = WindowStyle.None,
                ResizeMode = ResizeMode.NoResize,
                AllowsTransparency = true,
                Background = System.Windows.Media.Brushes.Transparent,
                ShowInTaskbar = false,
                Width = 1,
                Height = 1,
                Left = rectDip.Right,
                Top = rectDip.Bottom,
                Topmost = true
            };
            owner.Show();
            owner.Activate();

            var cm = new System.Windows.Controls.ContextMenu
            {
                Placement = System.Windows.Controls.Primitives.PlacementMode.MousePoint,
                StaysOpen = false,
                PlacementTarget = owner
            };
            if (System.Windows.Application.Current?.TryFindResource("DarkContextMenuStyle") is Style dark)
                cm.Style = dark;

            // Run the choice only after the menu and its owner window are gone: a dialog
            // opened from the click (the portal's folder picker) would otherwise belong to
            // the owner window and close with it.
            Action<Rect>? chosen = null;
            var miCreate = new System.Windows.Controls.MenuItem { Header = Loc.Get("Desktop_CreateFenceHere") };
            miCreate.Click += (_, __) => chosen = _onConfirm;

            var miPortal = new System.Windows.Controls.MenuItem { Header = Loc.Get("Desktop_CreateFolderPortalHere") };
            miPortal.Click += (_, __) => chosen = _onPortal;

            var miMonitor = new System.Windows.Controls.MenuItem { Header = Loc.Get("Desktop_CreateSystemMonitorHere") };
            miMonitor.Click += (_, __) => chosen = _onMonitor;

            var miCancel = new System.Windows.Controls.MenuItem { Header = Loc.Get("Dialog_Cancel") };

            cm.Items.Add(miCreate);
            cm.Items.Add(miPortal);
            cm.Items.Add(miMonitor);
            cm.Items.Add(new System.Windows.Controls.Separator());
            cm.Items.Add(miCancel);

            cm.Closed += (_, __) =>
            {
                try { owner.Close(); } catch { }
                if (chosen is { } action)
                    System.Windows.Application.Current!.Dispatcher.BeginInvoke(() => action(rectDip));
            };
            cm.IsOpen = true;
        }

        // ---------- Helpers ----------
        private static RectPx RectFromPointsPx(POINT a, POINT b)
        {
            int x1 = Math.Min(a.X, b.X);
            int y1 = Math.Min(a.Y, b.Y);
            int x2 = Math.Max(a.X, b.X);
            int y2 = Math.Max(a.Y, b.Y);
            return new RectPx(x1, y1, x2 - x1, y2 - y1);
        }

        // The new fence's rect in WPF units of the monitor where the drag started (see ScreenLayout).
        private static Rect ScreenToDipRect(RectPx rPx) =>
            ScreenLayout.DipFromPx(new Rect(rPx.X, rPx.Y, rPx.Width, rPx.Height));

        // ---------- P/Invoke ----------
        private delegate IntPtr LowLevelMouseProc(int nCode, IntPtr wParam, IntPtr lParam);
        private const int WH_MOUSE_LL = 14;

        private enum MouseMessage
        {
            WM_MOUSEMOVE = 0x0200,
            WM_RBUTTONDOWN = 0x0204,
            WM_RBUTTONUP = 0x0205,
        }

        [StructLayout(LayoutKind.Sequential)]
        internal struct POINT { public int X; public int Y; }

        [StructLayout(LayoutKind.Sequential)]
        private struct MSLLHOOKSTRUCT
        {
            public POINT pt;
            public uint mouseData;
            public uint flags;
            public uint time;
            public IntPtr dwExtraInfo;
        }

        [DllImport("user32.dll", SetLastError = true)]
        private static extern IntPtr SetWindowsHookEx(int idHook, LowLevelMouseProc lpfn, IntPtr hMod, uint dwThreadId);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool UnhookWindowsHookEx(IntPtr hhk);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);

        [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        private static extern IntPtr GetModuleHandle(string lpModuleName);

        private const uint MOUSEEVENTF_RIGHTDOWN = 0x0008;
        private const uint MOUSEEVENTF_RIGHTUP = 0x0010;

        [DllImport("user32.dll")]
        private static extern void mouse_event(uint dwFlags, uint dx, uint dy, uint dwData, UIntPtr dwExtraInfo);

        private const uint MOUSEEVENTF_MOVE = 0x0001;
        private const uint MOUSEEVENTF_VIRTUALDESK = 0x4000;
        private const uint MOUSEEVENTF_ABSOLUTE = 0x8000;
        private const uint INPUT_MOUSE = 0;
        private const int SM_XVIRTUALSCREEN = 76, SM_YVIRTUALSCREEN = 77, SM_CXVIRTUALSCREEN = 78, SM_CYVIRTUALSCREEN = 79;

        // INPUT with its union reduced to the mouse member, the largest one, so the size matches Windows' own.
        [StructLayout(LayoutKind.Sequential)]
        private struct INPUT
        {
            public uint type;
            public MOUSEINPUT mi;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct MOUSEINPUT
        {
            public int dx;
            public int dy;
            public uint mouseData;
            public uint dwFlags;
            public uint time;
            public IntPtr dwExtraInfo;
        }

        [DllImport("user32.dll", SetLastError = true)]
        private static extern uint SendInput(uint nInputs, INPUT[] pInputs, int cbSize);

        [DllImport("user32.dll")]
        private static extern int GetSystemMetrics(int nIndex);

        // Small int rect helper in pixels
        private readonly struct RectPx
        {
            public readonly int X, Y, Width, Height;
            public RectPx(int x, int y, int w, int h) { X = x; Y = y; Width = w; Height = h; }
        }
    }
}
