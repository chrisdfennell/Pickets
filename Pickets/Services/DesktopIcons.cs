using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;
using Microsoft.Win32;

namespace Pickets.Services
{
    /// <summary>
    /// Hides Windows' own desktop icons so that nothing can leave them hidden for good (issue #48).
    ///
    /// Pickets only hides the window the icons are in (Explorer's "SysListView32"). That lasts as
    /// long as that window: Explorer makes a new, visible one at every sign-in and restart, whatever
    /// became of Pickets. It never turns off Explorer's own "Show desktop icons" (the HideIcons value
    /// and a flag Explorer keeps with the desktop's view), as versions up to 1.19.1 did: that one is
    /// saved, so a Pickets that was killed left an empty desktop behind even after a restart.
    ///
    /// Every method here may wait for Explorer, so none belongs on the UI thread (DesktopHelper runs
    /// them on its Explorer worker), except <see cref="ShowWithoutWaiting"/>. The windows and the
    /// registry key are passed in: tests use stand-ins, never the real desktop.
    /// </summary>
    internal sealed class DesktopIcons
    {
        public const string ExplorerKey = @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced";

        /// <summary>Explorer's own "Show desktop icons" command. It's a toggle: only ever sent while
        /// the icons are really hidden.</summary>
        public const int ToggleCommand = 0x7402;

        /// <summary>Explorer may still be setting its desktop up this long after its icon window
        /// appears, and show it (again) then.</summary>
        internal TimeSpan NewWindowGrace { get; init; } = TimeSpan.FromSeconds(10);

        private readonly Func<(IntPtr View, IntPtr List)> _find;
        private readonly string _key;
        private readonly object _gate = new();
        private bool _hide;         // Pickets wants the icons hidden
        private IntPtr _list;       // the icon window hidden last
        private long _graceUntil;

        public DesktopIcons(Func<(IntPtr View, IntPtr List)> find, string explorerKey)
        {
            _find = find;
            _key = explorerKey;
        }

        /// <summary>Whether Explorer's own setting says the icons are off.</summary>
        public bool SettingHides
        {
            get
            {
                try
                {
                    using var key = Registry.CurrentUser.OpenSubKey(_key);
                    return key?.GetValue("HideIcons") is int i && i == 1;
                }
                catch { return false; }
            }
        }

        internal Func<(IntPtr View, IntPtr List)> Find => _find;

        /// <summary>Pickets wants the icons hidden now.</summary>
        public bool WantsHidden { get { lock (_gate) return _hide; } }

        public bool Visible
        {
            get
            {
                var list = _find().List;
                return list != IntPtr.Zero && IsWindowVisible(list);
            }
        }

        /// <summary>
        /// Before hiding: whether the icons are Pickets' to hide. False when their owner keeps them
        /// off in Explorer; nothing is changed then. When an earlier Pickets left them off, Explorer's
        /// setting is put right first. Null while Explorer's desktop isn't there or doesn't answer.
        /// </summary>
        /// <param name="hiddenByPickets">The saved note: true while Pickets hides the icons, false once
        /// it put them back, null from a version without the note.</param>
        /// <param name="firstTime">Pickets takes over the desktop only now, so it never hid them.</param>
        public bool? Prepare(bool? hiddenByPickets, bool firstTime)
        {
            bool byPickets = hiddenByPickets ?? !firstTime;
            bool off = SettingHides;
            if (off && !byPickets) return false;

            var (view, list) = _find();
            if (view == IntPtr.Zero || list == IntPtr.Zero || !Answers(view)) return null;
            // The window can also be hidden while the setting says the icons show. With a note, Pickets
            // was killed a moment ago (fine: it goes on hiding it); without one, a version up to 1.19.1
            // left Explorer's own view of the desktop without icons.
            if (byPickets && (off || (hiddenByPickets == null && !IsWindowVisible(list)))) GiveBack();
            return true;
        }

        /// <summary>Hides the icons until <see cref="PutBack"/>, or until Explorer makes a new window.</summary>
        public void Hide()
        {
            lock (_gate)
            {
                _hide = true;
                _list = IntPtr.Zero;
            }
            KeepHidden();
        }

        /// <summary>
        /// Explorer restarted (or only now shows its desktop): its new icon window is hidden too. Icons
        /// that show in the window hidden before stay: someone brought them back with Explorer's menu.
        /// </summary>
        public void KeepHidden()
        {
            lock (_gate)
            {
                if (!_hide) return;
                var list = _find().List;
                if (list == IntPtr.Zero) return;
                if (list != _list)
                {
                    _list = list;
                    _graceUntil = Environment.TickCount64 + (long)NewWindowGrace.TotalMilliseconds;
                }
                if (Environment.TickCount64 <= _graceUntil && IsWindowVisible(list)) ShowWindowAsync(list, SW_HIDE);
            }
        }

        /// <summary>Ends the hiding and shows the icons, also when Explorer's setting was turned off
        /// meanwhile. True once they show (or will, right after a hide Explorer hasn't got to yet).</summary>
        public bool PutBack()
        {
            lock (_gate) _hide = false;
            var list = _find().List;
            if (list == IntPtr.Zero) return !SettingHides; // Explorer isn't running: it starts with them showing
            if (SettingHides) return GiveBack();
            // Asked for even when they show: a hide Explorer hasn't got to yet would still come after this.
            ShowWindowAsync(list, SW_SHOWNA);
            return WaitVisible(list);
        }

        /// <summary>Asks for the icon window to be shown and returns at once, whatever state Explorer is
        /// in: Windows keeps the request until Explorer handles it, also after Pickets has ended.</summary>
        public void ShowWithoutWaiting()
        {
            var list = _find().List;
            if (list != IntPtr.Zero) ShowWindowAsync(list, SW_SHOWNA); // also when they show, see PutBack
        }

        /// <summary>
        /// Makes Explorer itself show the icons again, for good: with its own command when the icons
        /// are really hidden. The command turns Explorer's idea of the icons over, so when only their
        /// window was hidden the first one turns them "off" and the second one on. True once they show
        /// and the setting agrees.
        /// </summary>
        public bool GiveBack()
        {
            var (view, list) = _find();
            if (view == IntPtr.Zero || list == IntPtr.Zero) return false;
            for (int i = 0; i < 2 && !IsWindowVisible(list); i++)
            {
                // No answer: a second command would undo a first one that is only late.
                if (!Answers(view) || !Send(view, WM_COMMAND, new IntPtr(ToggleCommand), 1000)) break;
                WaitVisible(list);
            }
            ShowWindowAsync(list, SW_SHOWNA); // also when they show, see PutBack
            if (!WaitVisible(list)) return false;
            if (SettingHides) TurnSettingOn();
            return !SettingHides;
        }

        // The icons show, but the setting would hide them at the next sign-in.
        private void TurnSettingOn()
        {
            try
            {
                using var key = Registry.CurrentUser.OpenSubKey(_key, writable: true);
                key?.SetValue("HideIcons", 0, RegistryValueKind.DWord);
            }
            catch { /* reported by the caller: the setting still says off */ }
        }

        private static bool WaitVisible(IntPtr list)
        {
            var watch = Stopwatch.StartNew();
            while (!IsWindowVisible(list))
            {
                if (watch.ElapsedMilliseconds > 500) return false;
                Thread.Sleep(10);
            }
            return true;
        }

        private static bool Answers(IntPtr view) => Send(view, WM_NULL, IntPtr.Zero, 500);

        private static bool Send(IntPtr hwnd, uint message, IntPtr wParam, uint timeoutMs) =>
            SendMessageTimeout(hwnd, message, wParam, IntPtr.Zero, SMTO_ABORTIFHUNG, timeoutMs, out _) != IntPtr.Zero;

        private const uint WM_NULL = 0x0000, WM_COMMAND = 0x0111, SMTO_ABORTIFHUNG = 0x0002;
        private const int SW_HIDE = 0, SW_SHOWNA = 8;

        [DllImport("user32.dll")] private static extern bool IsWindowVisible(IntPtr hWnd);
        [DllImport("user32.dll")] private static extern bool ShowWindowAsync(IntPtr hWnd, int nCmdShow);
        [DllImport("user32.dll", EntryPoint = "SendMessageTimeoutW", SetLastError = true)]
        private static extern IntPtr SendMessageTimeout(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam,
                                                        uint flags, uint timeoutMs, out IntPtr result);
    }
}
