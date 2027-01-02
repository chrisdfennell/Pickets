using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Interop;

namespace Pickets.Services
{
    /// <summary>
    /// Keeps fences visible on "Show desktop" (Win+D, or the corner of the taskbar). Windows does
    /// that by lifting the desktop window above every other window, which covered the fences
    /// (they're ordinary windows kept low in the z-order, not part of the desktop). So: when the
    /// desktop comes to the front above the fences, they're lifted just above it; as soon as
    /// anything else comes to the front, or app windows are above the desktop again, they go back down. A plain click on the desktop doesn't
    /// lift anything, since the desktop window stays at the bottom then.
    /// This class notices when to look; <see cref="FenceLayer"/> decides and moves the fences.
    /// </summary>
    internal static class ShowDesktopWatcher
    {
        private static readonly FenceLayer Layer = new(new Screen());

        /// <summary>Fences are lifted above the shown desktop right now.</summary>
        public static bool Lifted => Layer.Lifted;

        private static IntPtr _hook;
        private static WinEventDelegate? _proc; // kept alive while the hook exists

        public static void Start()
        {
            if (_hook != IntPtr.Zero) return;
            _proc = OnForegroundChanged;
            // Out-of-context events arrive through this (the UI) thread's message loop.
            _hook = SetWinEventHook(EVENT_SYSTEM_FOREGROUND, EVENT_SYSTEM_FOREGROUND, IntPtr.Zero, _proc,
                                    0, 0, WINEVENT_OUTOFCONTEXT);
            if (_hook == IntPtr.Zero) Log("Fences can't follow Show desktop: Windows refused the window hook", null);
        }

        public static void Stop()
        {
            _check?.Stop();
            if (_hook != IntPtr.Zero) UnhookWinEvent(_hook);
            _hook = IntPtr.Zero;
            _proc = null;
            Layer.Reset();
        }

        // Another window came to the front. The event can be late on a busy PC, so what counts is what is in
        // front now. Any window but a fence or the desktop, ours too (the Pickets window, a dialog), puts the
        // fences back down, or they'd cover it. Nothing to do and nothing lifted: no further looks.
        private static void OnForegroundChanged(IntPtr hook, uint evt, IntPtr hwnd, int idObject, int idChild,
                                                uint thread, uint time)
        {
            try
            {
                if (!Layer.Look() || Lifted || IsDesktop(hwnd)) LookAgain();
            }
            catch (Exception ex) { Log("Following the window in front", ex); } // never take the app down
        }

        /// <summary>
        /// Lift the fences if the desktop is shown above them, or put back what shouldn't be up. Called
        /// whenever a fence goes back to the desktop layer (shown again with Ctrl+Alt+H, a new fence, a fence
        /// clicked), since that can happen while the desktop is shown. The desktop becomes the foreground
        /// window a moment before Windows lifts it, so this looks a few times over the next second.
        /// </summary>
        public static void CheckSoon()
        {
            if (_hook == IntPtr.Zero) return;
            Layer.Look();
            LookAgain();
        }

        /// <summary>Puts every shown fence where it belongs, after what the user asked for changed.</summary>
        public static void Apply()
        {
            Layer.Apply();
            CheckSoon();
        }

        /// <summary>Puts one fence that was shown or clicked where it belongs.</summary>
        public static void Place(IntPtr fence)
        {
            Layer.Place(fence);
            CheckSoon();
        }

        private static readonly TimeSpan Soon = TimeSpan.FromMilliseconds(125);
        // Only while fences are lifted: the windows can come back without one of them coming to the front.
        private static readonly TimeSpan WhileLifted = TimeSpan.FromMilliseconds(250);
        private static System.Windows.Threading.DispatcherTimer? _check;
        private static int _looksLeft;

        private static void LookAgain()
        {
            _looksLeft = FenceLayer.Looks;
            _check ??= CreateCheckTimer();
            _check.Stop();
            _check.Interval = Soon;
            _check.Start();
        }

        private static System.Windows.Threading.DispatcherTimer CreateCheckTimer()
        {
            var timer = new System.Windows.Threading.DispatcherTimer();
            timer.Tick += (_, __) =>
            {
                bool wasLifted = Lifted;
                Layer.Look();
                if (wasLifted && !Lifted) LookAgain(); // just put back: see that it lasts
                else if (--_looksLeft > 0) return;
                else if (!Lifted) timer.Stop();
                else if (timer.Interval != WhileLifted) timer.Interval = WhileLifted;
            };
            return timer;
        }

        /// <summary>The real screen.</summary>
        private sealed class Screen : IFenceScreen
        {
            public FrontWindow Front()
            {
                var hwnd = GetForegroundWindow();
                return hwnd == IntPtr.Zero ? FrontWindow.None
                     : IsDesktop(hwnd) ? FrontWindow.Desktop
                     : FenceWindow.AllFences.Any(f => HandleOf(f) == hwnd) ? FrontWindow.Fence
                     : FrontWindow.App;
            }

            public IReadOnlyList<IntPtr> Fences()
            {
                var shown = FenceWindow.AllFences.Where(f => f.IsVisible).Select(HandleOf).Where(h => h != IntPtr.Zero).ToList();
                // The z-order can change while it's walked: one that was missed still counts.
                return ZOrder(shown).Union(shown).ToList();
            }

            public bool IsOnTop(IntPtr fence) => DesktopHelper.IsTopmost(fence);

            public bool IsAskedFor(IntPtr fence) =>
                FencesInFront.IsActive || FenceWindow.AllFences.Any(f => f.IsRaised && HandleOf(f) == fence);

            public bool DesktopIsAbove(ICollection<IntPtr> fences) => ShowDesktopWatcher.DesktopIsAbove(fences);

            public bool AppIsAboveDesktop() => ShowDesktopWatcher.AppIsAboveDesktop();

            public bool IsAboveApp(IntPtr fence) => ShowDesktopWatcher.IsAboveApp(fence);

            /// <summary>Above the shown desktop, without activating it. Windows keeps the shown desktop above
            /// every normal window (the top of them isn't enough), so this is "always on top".</summary>
            public void PutOnTop(IntPtr fence) => Check(DesktopHelper.SetTopmost(fence, true));

            public void PutBack(IntPtr fence) => Check(DesktopHelper.SendToDesktopLayer(fence));

            public void Log(string what, Exception? error) => ShowDesktopWatcher.Log(what, error);

            private static void Check(bool moved)
            {
                if (!moved) throw new System.ComponentModel.Win32Exception(); // the last Windows error
            }

            private static IntPtr HandleOf(FenceWindow f) => new WindowInteropHelper(f).Handle;
        }

        private static void Log(string what, Exception? error) =>
            (System.Windows.Application.Current as App)?.SafeLog(what, error);

        internal static bool IsDesktop(IntPtr hwnd) => ClassOf(hwnd) is "Progman" or "WorkerW";

        /// <summary>Whether a desktop window sits above every fence: "Show desktop", not a plain
        /// click on the desktop (which leaves it at the bottom).</summary>
        internal static bool DesktopIsAbove(ICollection<IntPtr> fences)
        {
            for (var h = GetTopWindow(IntPtr.Zero); h != IntPtr.Zero; h = GetWindow(h, GW_HWNDNEXT))
            {
                if (fences.Contains(h)) return false;
                if (IsWindowVisible(h) && IsDesktop(h)) return true;
            }
            return false;
        }

        internal static bool AppIsAboveDesktop()
        {
            for (var h = GetTopWindow(IntPtr.Zero); h != IntPtr.Zero; h = GetWindow(h, GW_HWNDNEXT))
            {
                if (IsWindowVisible(h) && IsDesktop(h)) return false;
                if (IsAppWindow(h)) return true;
            }
            return false;
        }

        internal static bool IsAboveApp(IntPtr fence)
        {
            for (var h = GetWindow(fence, GW_HWNDNEXT); h != IntPtr.Zero; h = GetWindow(h, GW_HWNDNEXT))
                if (IsAppWindow(h)) return true;
            return false;
        }

        /// <summary>A normal window the user can see. Always on top, tool and no-activate windows say nothing: they
        /// can stay up while the desktop is shown. Windows cloaks those of other virtual desktops and of sleeping
        /// Store apps.</summary>
        internal static bool IsAppWindow(IntPtr h) =>
            IsWindowVisible(h) && !IsIconic(h)
            && (GetWindowLong(h, GWL_EXSTYLE) & (WS_EX_TOPMOST | WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE)) == 0
            && GetWindowRect(h, out var r) && r.Right > r.Left && r.Bottom > r.Top
            && !IsDesktop(h)
            && !(DwmGetWindowAttribute(h, DWMWA_CLOAKED, out int cloaked, sizeof(int)) == 0 && cloaked != 0);

        /// <summary>Puts these windows above the shown desktop, keeping their order among themselves.</summary>
        internal static void Lift(IList<IntPtr> fences) => Layer.Lift(ZOrder(fences));

        private static List<IntPtr> ZOrder(ICollection<IntPtr> windows)
        {
            var list = new List<IntPtr>();
            for (var h = GetTopWindow(IntPtr.Zero); h != IntPtr.Zero && list.Count < windows.Count; h = GetWindow(h, GW_HWNDNEXT))
                if (windows.Contains(h)) list.Add(h);
            return list; // top first
        }

        private static string ClassOf(IntPtr hwnd)
        {
            var sb = new StringBuilder(64);
            return GetClassName(hwnd, sb, sb.Capacity) > 0 ? sb.ToString() : "";
        }

        // ----- P/Invoke -----
        private const uint EVENT_SYSTEM_FOREGROUND = 0x0003;
        private const uint WINEVENT_OUTOFCONTEXT = 0x0000;
        private const uint GW_HWNDNEXT = 2;
        private const int GWL_EXSTYLE = -20, DWMWA_CLOAKED = 14;
        private const int WS_EX_TOPMOST = 0x8, WS_EX_TOOLWINDOW = 0x80, WS_EX_NOACTIVATE = 0x08000000;

        [StructLayout(LayoutKind.Sequential)]
        private struct RECT { public int Left, Top, Right, Bottom; }

        private delegate void WinEventDelegate(IntPtr hWinEventHook, uint eventType, IntPtr hwnd, int idObject,
                                               int idChild, uint dwEventThread, uint dwmsEventTime);

        [DllImport("user32.dll")]
        private static extern IntPtr SetWinEventHook(uint eventMin, uint eventMax, IntPtr hmodWinEventProc,
                                                     WinEventDelegate lpfnWinEventProc, uint idProcess,
                                                     uint idThread, uint dwFlags);
        [DllImport("user32.dll")] private static extern bool UnhookWinEvent(IntPtr hWinEventHook);
        [DllImport("user32.dll")] private static extern IntPtr GetTopWindow(IntPtr hWnd);
        [DllImport("user32.dll")] private static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] private static extern IntPtr GetWindow(IntPtr hWnd, uint uCmd);
        [DllImport("user32.dll")] private static extern bool IsWindowVisible(IntPtr hWnd);
        [DllImport("user32.dll")] private static extern bool IsIconic(IntPtr hWnd);
        [DllImport("user32.dll")] private static extern int GetWindowLong(IntPtr hWnd, int index);
        [DllImport("user32.dll")] private static extern bool GetWindowRect(IntPtr hWnd, out RECT rect);
        [DllImport("dwmapi.dll")] private static extern int DwmGetWindowAttribute(IntPtr hWnd, int attribute, out int value, int size);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern int GetClassName(IntPtr hWnd, StringBuilder sb, int max);
    }
}
