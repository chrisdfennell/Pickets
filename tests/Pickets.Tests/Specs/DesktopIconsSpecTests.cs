using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Win32;
using Pickets.Services;
using Xunit;

namespace Pickets.Tests.Specs
{
    /// <summary>docs/specs/desktop.md, DESK-010 to DESK-027: Windows' own desktop icons are never left hidden
    /// (issue #48). Everything runs against a stand-in Explorer: real windows on a thread of their own and a
    /// registry key made for the test. The real desktop, its setting and Explorer are never touched.</summary>
    public class DesktopIconsSpecTests
    {
        /// <summary>Behaves like Explorer's desktop as far as the icons go: its "Show desktop icons" command turns
        /// over the HideIcons value and a flag saved with the desktop's view, and a new icon window is visible
        /// unless one of the two says otherwise.</summary>
        private sealed class StandInExplorer : IDisposable
        {
            private sealed class View : NativeWindow
            {
                public required StandInExplorer Owner;
                protected override void WndProc(ref Message m)
                {
                    if (m.Msg == 0x0111 && (int)m.WParam == DesktopIcons.ToggleCommand) { Owner.Toggle(); return; }
                    base.WndProc(ref m);
                }
            }

            private readonly string _key = @"Software\Pickets.Tests\" + Guid.NewGuid().ToString("N");
            private volatile bool _silent;
            private readonly Control _thread;
            private View? _view;
            private NativeWindow? _list;

            public int Toggles;
            public bool ViewWithoutIcons; // the flag saved with the desktop's view

            public StandInExplorer(int? hideIcons = null, bool viewWithoutIcons = false)
            {
                using (var key = Registry.CurrentUser.CreateSubKey(_key))
                    if (hideIcons is int i) key.SetValue("HideIcons", i, RegistryValueKind.DWord);
                ViewWithoutIcons = viewWithoutIcons;
                Control? control = null;
                var ready = new ManualResetEventSlim();
                var thread = new Thread(() =>
                {
                    control = new Control();
                    control.CreateControl();
                    _ = control.Handle;
                    Open();
                    ready.Set();
                    System.Windows.Forms.Application.Run();
                })
                { IsBackground = true };
                thread.SetApartmentState(ApartmentState.STA);
                thread.Start();
                ready.Wait();
                _thread = control!;
                Icons = NewPickets();
            }

            public DesktopIcons Icons { get; }

            /// <summary>What a Pickets started now would use.</summary>
            public DesktopIcons NewPickets() => new(() => (_view?.Handle ?? IntPtr.Zero, _list?.Handle ?? IntPtr.Zero), _key);

            public int? Setting
            {
                get { using var key = Registry.CurrentUser.OpenSubKey(_key); return key?.GetValue("HideIcons") as int?; }
                set { using var key = Registry.CurrentUser.CreateSubKey(_key); key.SetValue("HideIcons", value ?? 0, RegistryValueKind.DWord); }
            }

            public bool Shows => _list != null && IsWindowVisible(_list.Handle);
            /// <summary>Hiding is only asked for: Explorer does it when it gets to it.</summary>
            public bool Hides => Until(() => !Shows);

            private void Open()
            {
                _view = new View { Owner = this };
                _view.CreateHandle(new CreateParams
                {
                    X = -32000,
                    Y = -32000,
                    Width = 50,
                    Height = 50,
                    Style = unchecked((int)0x90000000), // WS_POPUP | WS_VISIBLE
                    ExStyle = 0x08000080,               // no activation, no taskbar button
                });
                bool hidden = Setting == 1 || ViewWithoutIcons;
                _list = new NativeWindow();
                _list.CreateHandle(new CreateParams { Parent = _view.Handle, Width = 50, Height = 50, Style = 0x40000000 | (hidden ? 0 : 0x10000000) });
            }

            private void Close()
            {
                _list?.DestroyHandle();
                _view?.DestroyHandle();
                _list = null;
                _view = null;
            }

            private void Toggle()
            {
                Toggles++;
                Setting = Setting == 1 ? 0 : 1;
                ViewWithoutIcons = !ViewWithoutIcons;
                ShowWindow(_list!.Handle, ViewWithoutIcons ? 0 : 5);
            }

            public void Quit() => _thread.Invoke(Close);
            public void Begin() => _thread.Invoke(Open);
            /// <summary>Explorer restarts, or somebody signs in again.</summary>
            public void Restart() { Quit(); Begin(); }
            /// <summary>Its own View → Show desktop icons.</summary>
            public void Menu() => _thread.Invoke(Toggle);
            /// <summary>Waits until it has handled everything asked of it so far.</summary>
            public void Settle() => _thread.Invoke(() => { });

            public void StopAnswering()
            {
                _silent = true;
                var stopped = new ManualResetEventSlim();
                // Windows' own Sleep: a .NET wait on this kind of thread would still answer sent messages.
                _thread.BeginInvoke(() => { stopped.Set(); while (_silent) Sleep(10); });
                stopped.Wait();
            }

            public void AnswerAgain() { _silent = false; Settle(); }

            public void Dispose()
            {
                _silent = false;
                _thread.Invoke(() => { Close(); System.Windows.Forms.Application.ExitThread(); });
                Registry.CurrentUser.DeleteSubKeyTree(_key, throwOnMissingSubKey: false);
            }

            [DllImport("user32.dll")] private static extern bool IsWindowVisible(IntPtr hWnd);
            [DllImport("user32.dll")] private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);
            [DllImport("kernel32.dll")] private static extern void Sleep(uint ms);
        }

        private static DesktopIconKeeper Keeper(StandInExplorer explorer, SerialWorker? worker = null, List<string>? log = null) =>
            new(explorer.Icons, worker ?? new SerialWorker("test Explorer", TimeSpan.FromSeconds(5), recovers: true),
                (tag, ex) => { if (log != null) lock (log) log.Add(tag + ": " + ex.Message); });

        private static bool Until(Func<bool> condition, int ms = 5000)
        {
            var watch = Stopwatch.StartNew();
            while (!condition())
            {
                if (watch.ElapsedMilliseconds > ms) return false;
                Thread.Sleep(10);
            }
            return true;
        }

        // ----- Every way it can end -----

        [Theory]
        [InlineData(null)]
        [InlineData(0)]
        public void Killed_or_no_power_the_next_sign_in_shows_the_icons(int? setting)
        {
            using var explorer = new StandInExplorer(setting);
            Assert.True(explorer.Icons.Prepare(null, firstTime: true) == true);
            explorer.Icons.Hide();
            Assert.True(explorer.Hides, "DESK-010 the icons are hidden while Pickets has the desktop");
            // DESK-010 Explorer's own setting stays as it was
            Assert.Equal(setting, explorer.Setting);
            Assert.True(explorer.Toggles == 0 && !explorer.ViewWithoutIcons, "DESK-010 nothing Explorer saves was changed");

            // Killed, crashed, power gone, folder deleted: not a line of Pickets runs any more.
            explorer.Restart();
            Assert.True(explorer.Shows, "DESK-010 Explorer shows the icons again by itself");
        }

        [Fact]
        public async Task Quitting_shows_the_icons_and_says_so_in_the_note()
        {
            using var explorer = new StandInExplorer(0);
            var keeper = Keeper(explorer);
            var notes = new List<(bool Hidden, bool Showing)>();
            keeper.Start(null, hidden => notes.Add((hidden, explorer.Shows)));
            await keeper.TakeOver(firstTime: true);
            Assert.True(explorer.Hides);
            // DESK-014 true is saved while the icons still show, before they are hidden
            Assert.Equal((true, true), Assert.Single(notes));

            Assert.True(keeper.PutBackOnExit(takenOver: true) && explorer.Shows, "DESK-011 quitting shows them again");
            Assert.True(keeper.HiddenByPickets == false, "DESK-014 then the note is false");
            Assert.True(explorer.Toggles == 0 && explorer.Setting == 0, "DESK-011 without changing Explorer's setting");
            Assert.True(keeper.PutBackOnExit(takenOver: true), "DESK-012 a second exit path does no harm");
        }

        [Fact]
        public async Task Giving_the_desktop_back_shows_them_and_clears_the_note()
        {
            using var explorer = new StandInExplorer(0);
            var keeper = Keeper(explorer);
            bool? note = null;
            keeper.Start(null, hidden => note = hidden);
            await keeper.TakeOver(firstTime: true);
            Assert.True(explorer.Hides);
            await keeper.GiveDesktopBack();
            Assert.True(explorer.Shows, "DESK-006 the icons Pickets hid are shown again");
            Assert.True(note == false, "DESK-014 the note is false after Delete all fences");
            keeper.PutBackOnExit(false);
        }

        [Fact]
        public void Turned_off_in_Explorers_menu_meanwhile_they_still_come_back()
        {
            using var explorer = new StandInExplorer(0);
            explorer.Icons.Hide();
            Assert.True(explorer.Hides);
            explorer.Menu(); // "Show desktop icons" was still ticked: this unticks it
            Assert.True(!explorer.Shows && explorer.Setting == 1);
            Assert.True(explorer.Icons.PutBack() && explorer.Shows, "DESK-011 also when HideIcons was turned on while Pickets hid them");
            explorer.Restart();
            Assert.True(explorer.Shows, "DESK-011 and they stay after the next sign-in");
        }

        [Fact]
        public async Task Killed_and_started_again_it_goes_on_and_quitting_shows_them()
        {
            using var explorer = new StandInExplorer(0);
            explorer.Icons.Hide(); // the first Pickets, killed now
            Assert.True(explorer.Hides);
            var next = new DesktopIconKeeper(explorer.NewPickets(), new SerialWorker("test", TimeSpan.FromSeconds(5), true), (_, _) => { });
            next.Start(true, _ => { });
            await next.TakeOver(firstTime: false);
            Assert.True(explorer.Hides && explorer.Toggles == 0, "DESK-015 nothing to repair, so no command to Explorer");
            Assert.True(next.PutBackOnExit(true) && explorer.Shows, "DESK-012 the next quit brings them back");
        }

        // ----- Whose icons are they? -----

        [Theory]
        [InlineData(null, true)]   // Pickets takes over only now
        [InlineData(false, false)] // Pickets had put them back, then their owner hid them
        [InlineData(false, true)]
        public async Task Icons_their_owner_keeps_off_stay_off(bool? note, bool firstTime)
        {
            using var explorer = new StandInExplorer(1, viewWithoutIcons: true);
            var keeper = Keeper(explorer);
            keeper.Start(note, _ => { });
            await keeper.TakeOver(firstTime);
            Assert.True(!explorer.Shows && explorer.Setting == 1 && explorer.Toggles == 0, "DESK-015 the icons and the setting are left alone");
            Assert.True(keeper.HiddenByPickets == false, "DESK-014 the note says Pickets didn't hide them");
            keeper.PutBackOnExit(takenOver: true);
            Assert.True(!explorer.Shows && explorer.Setting == 1 && explorer.Toggles == 0, "DESK-011 and quitting leaves them off");
        }

        [Fact]
        public void Quitting_before_the_first_takeover_was_decided_changes_nothing()
        {
            using var explorer = new StandInExplorer(1, viewWithoutIcons: true);
            var keeper = Keeper(explorer);
            keeper.Start(null, _ => { });
            explorer.Quit(); // Explorer is restarting: no answer yet
            keeper.TakeOver(firstTime: true).Wait();
            explorer.Begin();
            keeper.PutBackOnExit(takenOver: true);
            Assert.True(explorer.Setting == 1 && explorer.Toggles == 0, "DESK-011 icons Pickets never hid stay as they are");
        }

        [Theory]
        [InlineData(1, true)]  // left by 1.19.1 after it was killed
        [InlineData(0, true)]  // the same, with HideIcons put back to 0 by hand (issue #48)
        [InlineData(1, false)]
        public async Task What_an_older_version_left_hidden_is_put_right_at_the_start(int setting, bool viewWithoutIcons)
        {
            using var explorer = new StandInExplorer(setting, viewWithoutIcons);
            Assert.False(explorer.Shows);
            var keeper = Keeper(explorer);
            keeper.Start(new AppOptions().DesktopIconsHidden, _ => { }); // no note in its config.json
            await keeper.TakeOver(firstTime: false);
            Assert.True(explorer.Setting == 0 && explorer.Hides, "DESK-015 Explorer has its icons back, and Pickets hides them its own way");

            keeper.PutBackOnExit(true);
            Assert.True(explorer.Shows, "DESK-011 quitting shows them");
            explorer.Restart();
            Assert.True(explorer.Shows, "DESK-015 and the next sign-in too");
        }

        // ----- Explorer restarts -----

        [Fact]
        public async Task A_new_icon_window_is_hidden_too_but_not_one_somebody_shows()
        {
            using var explorer = new StandInExplorer(0);
            var icons = new DesktopIcons(explorer.NewPickets().Find, "Software\\Pickets.Tests\\none") { NewWindowGrace = TimeSpan.FromMilliseconds(300) };
            icons.Hide();
            Assert.True(explorer.Hides);
            explorer.Restart();
            Assert.True(explorer.Shows);
            icons.KeepHidden();
            Assert.True(explorer.Hides, "DESK-016 Explorer restarted: its new icon window is hidden too");

            await Task.Delay(400);
            explorer.Menu();
            explorer.Menu();
            Assert.True(explorer.Shows);
            icons.KeepHidden();
            explorer.Settle();
            Thread.Sleep(200);
            Assert.True(explorer.Shows, "DESK-016 icons brought back with Explorer's menu stay");

            Assert.Equal(TimeSpan.FromSeconds(10), explorer.Icons.NewWindowGrace); // DESK-016 the first 10 seconds
            Assert.Equal(TimeSpan.FromSeconds(2), DesktopIconKeeper.LookEvery); // DESK-016 within 2 seconds
        }

        [Fact]
        public async Task Started_before_Explorers_desktop_it_hides_the_icons_once_they_are_there()
        {
            using var explorer = new StandInExplorer(0);
            explorer.Quit();
            var keeper = Keeper(explorer);
            keeper.Start(null, _ => { });
            await keeper.TakeOver(firstTime: true);
            Assert.Null(keeper.HiddenByPickets); // DESK-014 nothing hidden, nothing noted
            explorer.Begin();
            await keeper.Look();
            Assert.True(explorer.Hides && keeper.HiddenByPickets == true, "DESK-016 hidden at the next look");
            keeper.PutBackOnExit(true);
        }

        // ----- Giving them back for good (--restore-icons) -----

        [Theory]
        [InlineData(0, false, false, 0)] // showing: nothing to do
        [InlineData(1, true, false, 1)]  // off in Explorer
        [InlineData(0, false, true, 2)]  // only the window hidden (a Pickets killed just now)
        [InlineData(0, true, false, 1)]  // issue #48 after HideIcons was set to 0 by hand
        public void Explorer_gets_its_icons_back_for_good(int setting, bool viewWithoutIcons, bool windowHidden, int commands)
        {
            using var explorer = new StandInExplorer(setting, viewWithoutIcons);
            if (windowHidden) { explorer.Icons.Hide(); Assert.True(explorer.Hides); }

            Assert.True(explorer.NewPickets().GiveBack() && explorer.Shows, "DESK-027 the icons show");
            Assert.NotEqual(1, explorer.Setting); // DESK-027 the setting agrees
            Assert.Equal(commands, explorer.Toggles); // DESK-027 the command only while they're really hidden
            Assert.True(explorer.NewPickets().GiveBack() && explorer.Toggles == commands && explorer.Shows, "DESK-026 a second run changes nothing");
            explorer.Restart();
            Assert.True(explorer.Shows, "DESK-027 still there after the next sign-in");
        }

        [Theory]
        [InlineData("--restore-icons", true)]
        [InlineData("/RESTORE-ICONS", true)]
        [InlineData("--show-icons", true)]
        [InlineData("--Show-Icons", true)]
        [InlineData("/show-icons", true)]
        [InlineData("--icons", false)]
        public void Both_names_of_the_command_work(string argument, bool restores) =>
            Assert.True(App.IsRestoreIcons(argument) == restores, "DESK-020 " + argument);

        // ----- An Explorer that doesn't answer -----

        [Fact]
        public void A_silent_Explorer_gets_no_command_and_shows_the_icons_when_it_is_back()
        {
            using var explorer = new StandInExplorer(1, viewWithoutIcons: true);
            explorer.StopAnswering();
            var watch = Stopwatch.StartNew();
            Assert.False(explorer.Icons.GiveBack(), "DESK-027 not brought back");
            Assert.True(watch.ElapsedMilliseconds < 3000, "DESK-018 it doesn't wait for good");
            explorer.AnswerAgain();
            Assert.True(explorer.Toggles == 0, "DESK-027 no command to an Explorer that isn't answering");
            Assert.True(explorer.Icons.GiveBack() && explorer.Shows && explorer.Setting == 0, "DESK-027 now they are");
        }

        [Fact]
        public async Task With_a_silent_Explorer_Pickets_goes_on_and_catches_up_later()
        {
            using var explorer = new StandInExplorer(0);
            var worker = new SerialWorker("test", TimeSpan.FromMilliseconds(400), recovers: true);
            int stalls = 0;
            worker.HasStalled += () => stalls++; // it may be back before this test looks
            var keeper = Keeper(explorer, worker);
            keeper.Start(null, _ => { });
            explorer.StopAnswering();

            var watch = Stopwatch.StartNew();
            var hiding = keeper.TakeOver(firstTime: true);
            Assert.True(watch.ElapsedMilliseconds < 200, "DESK-018 the UI thread doesn't wait for Explorer");
            await hiding;
            Assert.True(stalls == 1 && keeper.HiddenByPickets == null, "DESK-018 no answer in time counts as not done");

            explorer.AnswerAgain();
            Assert.True(Until(() => !worker.Stalled), "DESK-018 once Explorer is back it can be asked again");
            for (int i = 0; i < 20 && keeper.HiddenByPickets != true; i++) await keeper.Look(); // as its timer does
            Assert.True(explorer.Hides && keeper.HiddenByPickets == true, "DESK-018 and what was wanted happens then");
            keeper.PutBackOnExit(true);
        }

        [Fact]
        public async Task Quitting_doesnt_wait_for_a_silent_Explorer_and_the_icons_come_back_later()
        {
            using var explorer = new StandInExplorer(0);
            var keeper = Keeper(explorer);
            keeper.Start(null, _ => { });
            await keeper.TakeOver(firstTime: true);
            Assert.True(explorer.Hides);
            explorer.StopAnswering();
            var watch = Stopwatch.StartNew();
            Assert.False(keeper.PutBackOnExit(true));
            Assert.True(watch.Elapsed < DesktopIconKeeper.QuitLimit + TimeSpan.FromSeconds(1), "DESK-018 quitting waits 3 seconds at most");
            Assert.True(keeper.HiddenByPickets == true, "DESK-014 the note still says they're hidden");
            explorer.AnswerAgain();
            Assert.True(Until(() => explorer.Shows), "DESK-011 Explorer shows them as soon as it's back");
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void A_hide_Explorer_only_gets_to_later_doesnt_win_over_putting_them_back(bool wait)
        {
            using var explorer = new StandInExplorer(0);
            explorer.StopAnswering();
            explorer.Icons.Hide(); // asked for, but the icons still show: Explorer is busy
            Assert.True(explorer.Shows);
            if (wait) explorer.Icons.PutBack();
            else explorer.Icons.ShowWithoutWaiting();
            explorer.AnswerAgain();
            Thread.Sleep(300);
            Assert.True(explorer.Shows, "DESK-011 quitting right after the start leaves no empty desktop");
        }

        [Fact]
        public async Task A_call_that_never_comes_back_doesnt_hold_up_quitting()
        {
            using var explorer = new StandInExplorer(0);
            using var forever = new ManualResetEventSlim();
            var worker = new SerialWorker("test", TimeSpan.FromMilliseconds(1500), recovers: true);
            var keeper = Keeper(explorer, worker);
            keeper.Start(null, _ => { });
            await keeper.TakeOver(firstTime: true);
            Assert.True(explorer.Hides);
            await worker.TryRun(() => { forever.Wait(); return 0; }); // stuck in Windows for good
            var watch = Stopwatch.StartNew();
            keeper.PutBackOnExit(true);
            Assert.True(watch.ElapsedMilliseconds < 1000 && Until(() => explorer.Shows), "DESK-018 the icons still come back, at once");
            forever.Set();
        }

        // ----- A frozen Pickets -----

        [Fact]
        public async Task A_frozen_Pickets_gives_the_icons_back_until_it_responds()
        {
            using var explorer = new StandInExplorer(0);
            var log = new List<string>();
            var keeper = Keeper(explorer, log: log);
            keeper.Start(null, _ => { });
            await keeper.TakeOver(firstTime: true);
            Assert.True(explorer.Hides);

            Action? alive = null;
            var watch = new FreezeWatch(a => alive = a, keeper.Frozen, keeper.Unfrozen);
            watch.Look();
            for (int i = 0; i < FreezeWatch.LooksUntilFrozen - 1; i++) watch.Look();
            explorer.Settle();
            Assert.False(explorer.Shows, "DESK-017 not before the 30 seconds are over");
            watch.Look();
            Assert.True(Until(() => explorer.Shows), "DESK-017 a frozen Pickets doesn't keep the desktop empty");
            Assert.Single(log);
            // DESK-017 counted in looks, 30 seconds in all
            Assert.Equal(30, FreezeWatch.LooksUntilFrozen * FreezeWatch.LookEvery.TotalSeconds);

            alive!();
            watch.Look();
            Assert.True(Until(() => !explorer.Shows), "DESK-017 hidden again once it responds");
            keeper.PutBackOnExit(true);
        }
    }
}
