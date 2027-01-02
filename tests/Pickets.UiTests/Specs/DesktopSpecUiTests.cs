using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Threading;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using Pickets.Services;
using Xunit;

namespace Pickets.UiTests.Specs
{
    /// <summary>docs/specs/desktop.md (DESK-), the parts that need windows: the app itself in a
    /// sandbox (its own settings and desktop folder; the real desktop is left alone, see
    /// Services/Sandbox), and in-process windows for the desktop gestures, Show desktop and the
    /// desktop layer. The gestures are fed made-up mouse events; no real hook is installed and
    /// no real click is sent.</summary>
    public class DesktopSpecUiTests
    {
        // =====================================================================
        // The app in a sandbox
        // =====================================================================

        [Fact]
        public void Organizing_the_desktop_takes_it_over()
        {
            var (sandbox, desktop, data) = NewSandbox();
            File.WriteAllText(Path.Combine(desktop, "Notes.txt"), "x");
            File.WriteAllText(Path.Combine(desktop, "Setup.exe"), "x");

            using var app = Start(sandbox);
            try
            {
                Click(Retry(() => FindWindow(app.Id, FirstRun.Text("Welcome_Title")), timeoutMs: 30000), FirstRun.Text("Welcome_Organize"));
                Click(Retry(() => FindWindow(app.Id, "Pickets", HasButton(FirstRun.Text("Dialog_OK")))), FirstRun.Text("Dialog_OK"));
                WaitForWindow(app.Id, FirstRun.Fence(FirstRun.Text("Import_Apps")));
                Thread.Sleep(1000);
                Assert.True(FindWindow(app.Id, FirstRun.Fence(FirstRun.Text("Desktop_Label"))) == null, "DESK-041 other fences hold everything: no Desktop fence");

                Quit(app);
                using var saved = ReadConfig(data);
                Assert.True(saved.RootElement.GetProperty("Options").GetProperty("DesktopTakenOver").GetBoolean(),
                    "DESK-004 Auto-Import from the welcome takes over and saves DesktopTakenOver true");
            }
            finally { Cleanup(app); }
        }

        [Theory]
        [InlineData("Work", "桌面")]
        [InlineData("桌面", "Desktop")]
        public void Desktop_label_keeps_unassigned_items_in_the_original_fence(string other, string label)
        {
            var (sandbox, desktop, data) = NewSandbox();
            var mine = Write(desktop, "Mine.txt");
            var loose = Write(desktop, "Loose.txt");
            WriteConfig(data, new
            {
                Fences = new[]
                {
                    new { Name = "Desktop", ItemPaths = Array.Empty<string>() },
                    new { Name = other, ItemPaths = new[] { mine } },
                },
                Options = new { Language = "zh-Hans", CheckForUpdates = false, DesktopTakenOver = true, AutoOrganize = false },
            });

            using var app = Start(sandbox);
            try
            {
                var window = WaitForWindow(app.Id, label + " 分区");
                // DESK-042 the list uses the visible label and still holds unassigned items
                Assert.Equal(new[] { "Loose.txt" }, TileNames(window, label));
                Assert.Equal(new[] { "Mine.txt" }, TileNames(WaitForWindow(app.Id, other + " 分区"), other));
                Quit(app);
                using var saved = ReadConfig(data);
                var fences = saved.RootElement.GetProperty("Fences").EnumerateArray().ToDictionary(f => f.GetProperty("Name").GetString()!, Items);
                Assert.Equal(new[] { loose }, fences["Desktop"]);
                Assert.Equal(new[] { mine }, fences[other]);
                Assert.True(File.Exists(mine) && File.Exists(loose));
            }
            finally { Cleanup(app); }
        }

        [Fact]
        public void Once_taken_over_new_removed_and_renamed_items_follow_the_desktop()
        {
            var (sandbox, desktop, data) = NewSandbox();
            var old = Write(desktop, "Old.txt");
            var notes = Write(desktop, "Notes.txt");
            var back = Write(desktop, "Back.txt");
            var gone = Write(desktop, "Gone.txt");
            var keep = Write(desktop, "Keep.txt");
            var budget = Write(desktop, "Budget.xlsx");
            var projects = Directory.CreateDirectory(Path.Combine(desktop, "Projects")).FullName;
            var draft = Write(desktop, "~draft.tmp");
            var hidden = Write(desktop, "Hidden.txt");
            File.SetAttributes(hidden, FileAttributes.Hidden);
            bool showHidden = DesktopItems.ExplorerShows.Read().Hidden;
            WriteConfig(data, new
            {
                Fences = new[] { new { Name = "Work", ItemPaths = new[] { old, notes, back, gone, keep }, Left = 600, Top = 120, Width = 500, Height = 300 } },
                Options = new { CheckForUpdates = false, DesktopTakenOver = true },
            });

            using var app = Start(sandbox);
            try
            {
                var work = WaitForWindow(app.Id, "Work fence");
                var desk = WaitForWindow(app.Id, "Desktop fence");
                var shown = TileNames(desk, "Desktop");
                Assert.True(shown.Contains("Budget.xlsx") && shown.Contains("Projects"), "DESK-040 items no fence holds go into the Desktop fence: " + string.Join(", ", shown));
                Assert.True(!shown.Contains("Notes.txt") && !shown.Contains("Old.txt"), "DESK-040 an item in another fence isn't also in Desktop");
                Assert.True(!shown.Contains("~draft.tmp"), "DESK-031 a .tmp file is no desktop item");
                Assert.True(shown.Contains("Hidden.txt") == showHidden, "DESK-031 a hidden file only with Show hidden items on");
                Assert.True(!shown.Contains("Recycle Bin") && !shown.Contains("This PC"), "DESK-033 a sandbox desktop has no special icons");

                // A new file shows in the Desktop fence; a .tmp one doesn't.
                Write(desktop, "New.txt");
                Write(desktop, "~WRD0002.tmp");
                Assert.True(WaitFor(() => TileNames(desk, "Desktop").Contains("New.txt")), "DESK-060 a new file appears in the Desktop fence");
                Assert.True(!TileNames(desk, "Desktop").Contains("~WRD0002.tmp"), "DESK-060 an item Explorer wouldn't show doesn't appear");

                // Renames: followed once settled; renamed back; renamed and then gone; renamed while in no fence.
                var renamed = Path.Combine(desktop, "Renamed.txt");
                File.Move(old, renamed);
                File.Move(back, Path.Combine(desktop, "Back.bak"));
                File.Move(Path.Combine(desktop, "Back.bak"), back);
                File.Move(gone, Path.Combine(desktop, "Gone2.txt"));
                File.Delete(Path.Combine(desktop, "Gone2.txt"));
                File.Move(draft, Path.Combine(desktop, "Draft.txt"));
                Thread.Sleep(1000);
                Assert.True(TileNames(work, "Work").Contains("Old.txt"), "DESK-062 a rename isn't followed before it has settled");
                Assert.True(WaitFor(() => TileNames(desk, "Desktop").Contains("Draft.txt")), "DESK-062 an item renamed while in no fence is a new item");
                Assert.True(WaitFor(() => TileNames(work, "Work").Contains("Renamed.txt")), "DESK-062 the renamed item stays in its fence under its new name");
                var afterRenames = TileNames(work, "Work");
                Assert.True(!TileNames(desk, "Desktop").Contains("Renamed.txt"), "DESK-062 ... and doesn't go to the Desktop fence");
                Assert.True(afterRenames.Contains("Back.txt"), "DESK-062 renamed back within 2 seconds: it stays as it was");
                Assert.True(!afterRenames.Contains("Gone.txt") && !afterRenames.Contains("Gone2.txt"), "DESK-062 renamed and then gone: it leaves its fence");

                // Deletes: one back within 2 seconds stays; one that stays gone leaves.
                File.Delete(budget);
                Thread.Sleep(300);
                Write(desktop, "Budget.xlsx");
                File.Delete(notes);
                Thread.Sleep(1200);
                Assert.True(TileNames(work, "Work").Contains("Notes.txt"), "DESK-061 a deleted item stays until the 2 seconds are over");
                Assert.True(WaitFor(() => !TileNames(work, "Work").Contains("Notes.txt")), "DESK-061 a deleted item leaves its fence");
                Thread.Sleep(500);
                Assert.True(TileNames(desk, "Desktop").Count(n => n == "Budget.xlsx") == 1,
                    "DESK-061 / DESK-060 an item back within 2 seconds stays in its fence, once");

                Quit(app);
                using var saved = ReadConfig(data);
                var fences = saved.RootElement.GetProperty("Fences").EnumerateArray().ToList();
                var workItems = Items(fences.Single(f => f.GetProperty("Name").GetString() == "Work"));
                var deskFence = fences.Single(f => f.GetProperty("Name").GetString() == "Desktop");
                // DESK-062 / DESK-061 what's saved: the rename in the same place, the deleted and gone items out
                Assert.Equal(new[] { renamed, back, keep }, workItems);
                var deskItems = Items(deskFence);
                Assert.True(deskItems.Contains(budget) && deskItems.Contains(projects) && deskItems.Contains(Path.Combine(desktop, "New.txt")),
                    "DESK-040 / DESK-060 the Desktop fence's items are saved");
            }
            finally { Cleanup(app); }
        }

        [Fact]
        public void Not_taken_over_the_desktop_is_left_alone()
        {
            var (sandbox, desktop, data) = NewSandbox();
            var notes = Write(desktop, "Notes.txt");
            Write(desktop, "Budget.xlsx");
            WriteConfig(data, new
            {
                Fences = new[] { new { Name = "Work", ItemPaths = new[] { notes }, Left = 600, Top = 120, Width = 400, Height = 240 } },
                Options = new { CheckForUpdates = false, DesktopTakenOver = false },
            });

            using var app = Start(sandbox);
            try
            {
                WaitForWindow(app.Id, "Work fence");
                Thread.Sleep(1500);
                Assert.True(FindWindow(app.Id, "Desktop fence") == null, "DESK-002 a saved false: no Desktop fence, though a fence holds items");
                Write(desktop, "New.txt");
                Thread.Sleep(2000);
                Assert.True(FindWindow(app.Id, "Desktop fence") == null, "DESK-005 a new file goes into no fence before the takeover");

                Quit(app);
                using var saved = ReadConfig(data);
                Assert.False(saved.RootElement.GetProperty("Options").GetProperty("DesktopTakenOver").GetBoolean(), "DESK-002 the saved false stays");
                Assert.Equal(1, saved.RootElement.GetProperty("Fences").GetArrayLength()); // DESK-005 no fence was added
            }
            finally { Cleanup(app); }
        }

        [Fact]
        public void Taken_over_with_no_fences_shows_an_empty_Desktop_fence_at_its_default_spot()
        {
            var (sandbox, _, data) = NewSandbox();
            WriteConfig(data, new { Fences = Array.Empty<object>(), Options = new { CheckForUpdates = false, DesktopTakenOver = true } });

            using var app = Start(sandbox);
            try
            {
                WaitForWindow(app.Id, "Desktop fence");
                Quit(app);
                using var saved = ReadConfig(data);
                var fence = saved.RootElement.GetProperty("Fences").EnumerateArray().Single();
                Assert.True(fence.GetProperty("Name").GetString() == "Desktop", "DESK-041 an empty Desktop fence when no fence holds desktop items");
                Assert.Empty(Items(fence)); // DESK-041 empty
                // DESK-041 a new Desktop fence is at 80, 80 and 420 x 260
                Assert.Equal(new[] { 80.0, 80.0, 420.0, 260.0 },
                    new[] { "Left", "Top", "Width", "Height" }.Select(p => Math.Round(fence.GetProperty(p).GetDouble())).ToArray());
            }
            finally { Cleanup(app); }
        }

        [Fact]
        public void Startup_repairs_the_config_and_reads_old_name_based_items()
        {
            var (sandbox, desktop, data) = NewSandbox();
            var a = Write(desktop, "A.txt");
            var b = Write(desktop, "B.txt");
            var notes = Write(desktop, "Notes.txt");
            var reports = Directory.CreateDirectory(Path.Combine(desktop, "Reports")).FullName;
            WriteConfig(data, new
            {
                Fences = new object[]
                {
                    new { Name = "desktop", ItemPaths = new[] { a }, IconNames = Array.Empty<string>(), Left = 100, Top = 100, Width = 300, Height = 200 },
                    new { Name = "Desktop", ItemPaths = new[] { a, b }, IconNames = Array.Empty<string>(), Left = 100, Top = 400, Width = 300, Height = 200 },
                    new { Name = "Apps", ItemPaths = new[] { b }, IconNames = Array.Empty<string>(), Left = 500, Top = 100, Width = 300, Height = 200 },
                    new { Name = "Old", ItemPaths = Array.Empty<string>(), IconNames = new[] { "notes", "Reports", "Nothing here" }, Left = 500, Top = 400, Width = 300, Height = 200 },
                },
                Options = new { CheckForUpdates = false, DesktopTakenOver = true },
            });

            using var app = Start(sandbox);
            try
            {
                WaitForWindow(app.Id, "Old fence");
                Thread.Sleep(1000);
                Quit(app);
                using var saved = ReadConfig(data);
                var fences = saved.RootElement.GetProperty("Fences").EnumerateArray().ToList();
                var desks = fences.Where(f => string.Equals(f.GetProperty("Name").GetString(), "Desktop", StringComparison.OrdinalIgnoreCase)).ToList();
                Assert.True(desks.Count == 1, "DESK-050 same-named fences (any case) merged into one");
                Assert.True(desks[0].GetProperty("Top").GetDouble() == 400, "DESK-050 the copy with the most items is kept, with its position");
                // DESK-051 B stays in Apps, the specific fence; A in Desktop
                Assert.Equal(new[] { a }, Items(desks[0]));
                Assert.Equal(new[] { b }, Items(fences.Single(f => f.GetProperty("Name").GetString() == "Apps")));
                var oldFence = fences.Single(f => f.GetProperty("Name").GetString() == "Old");
                // DESK-036 a file by its name without extension (any case), a folder by its name; no match is dropped
                Assert.Equal(new[] { notes, reports }.OrderBy(p => p), Items(oldFence).OrderBy(p => p));
                Assert.True(oldFence.GetProperty("IconNames").GetArrayLength() == 0, "DESK-036 IconNames is emptied");
            }
            finally { Cleanup(app); }
        }

        [Fact]
        public void Deleting_all_fences_gives_the_desktop_back()
        {
            var (sandbox, desktop, data) = NewSandbox();
            var notes = Write(desktop, "Notes.txt");
            WriteConfig(data, new
            {
                Fences = new[] { new { Name = "Work", ItemPaths = new[] { notes }, Left = 600, Top = 120, Width = 400, Height = 240 } },
                Options = new { CheckForUpdates = false, DesktopTakenOver = true },
            });

            using var app = Start(sandbox);
            try
            {
                WaitForWindow(app.Id, "Work fence");
                var main = WaitForWindow(app.Id, "Pickets");
                var settings = Retry(() => main.FindFirst(TreeScope.Descendants, new AndCondition(
                    new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.RadioButton),
                    new PropertyCondition(AutomationElement.NameProperty, "Settings"))));
                ((SelectionItemPattern)settings.GetCurrentPattern(SelectionItemPattern.Pattern)).Select();
                var toggles = Retry(() =>
                {
                    var names = main.FindAll(TreeScope.Descendants, new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.CheckBox))
                                    .Cast<AutomationElement>().Select(t => t.Current.Name).ToList();
                    return names.Count > 5 ? names : null;
                });
                Assert.True(toggles.Contains("Double-click the desktop to hide fences") && toggles.Contains("Double-click the desktop to show desktop icons"),
                    "DESK-090 Settings has both double-click switches: " + string.Join(", ", toggles));
                Click(main, "Delete all fences…");
                Click(Retry(() => FindWindow(app.Id, "Delete All Fences")), "OK");
                Assert.True(WaitFor(() => FindWindow(app.Id, "Work fence") == null), "DESK-006 every fence goes");

                Write(desktop, "New.txt");
                Thread.Sleep(2000);
                Assert.True(FindWindow(app.Id, "Desktop fence") == null, "DESK-006 nothing is taken over until items are put in a fence again");

                Quit(app);
                using var saved = ReadConfig(data);
                Assert.False(saved.RootElement.GetProperty("Options").GetProperty("DesktopTakenOver").GetBoolean(), "DESK-006 DesktopTakenOver is saved false");
                Assert.Equal(0, saved.RootElement.GetProperty("Fences").GetArrayLength()); // DESK-006 no fences left
            }
            finally { Cleanup(app); }
        }

        // ----- --restore-icons -----

        private static readonly string CouldNot = FirstRun.Text("Startup_PicketsCouldntBringYourDesktopIcons");
        private static readonly string Running = FirstRun.Text("Startup_PicketsIsRunningWhileItRuns");
        private static readonly string Stuck = FirstRun.Text("Startup_AnotherCopyOfPicketsIsStuck");

        [Theory]
        [InlineData("--restore-icons")]
        [InlineData("/RESTORE-ICONS")]
        public void Restore_icons_only_restores_and_quits(string argument)
        {
            var (sandbox, _, data) = NewSandbox();
            using var app = Start(sandbox, argument);
            try
            {
                var box = Retry(() => FindWindow(app.Id, "Pickets", HasButton("OK")), timeoutMs: 30000);
                var text = Text(box);
                Assert.True(text.Contains(CouldNot),
                    "DESK-020 / DESK-022 in a sandbox it leaves the real desktop alone and says it couldn't: " + text);
                Assert.True(FindWindow(app.Id, FirstRun.Fence(FirstRun.Text("Desktop_Label"))) == null && FindWindow(app.Id, FirstRun.Text("Welcome_Title")) == null,
                    "DESK-020 no fences, no welcome");
                Click(box, "OK");
                Assert.True(app.WaitForExit(20000), "DESK-020 it quits after the message");
                Assert.False(File.Exists(Path.Combine(data, "config.json")), "DESK-020 no config.json is written");
            }
            finally { Cleanup(app); }
        }

        [Fact]
        public void Restore_icons_while_Pickets_runs_leaves_the_icons_alone()
        {
            var (sandbox, _, data) = NewSandbox();
            WriteConfig(data, new { Fences = Array.Empty<object>(), Options = new { CheckForUpdates = false } });
            using var running = Start(sandbox);
            Process? second = null;
            try
            {
                WaitForWindow(running.Id, "Pickets");
                second = Start(sandbox, "--restore-icons");
                var box = Retry(() => FindWindow(second.Id, "Pickets", HasButton("OK")), timeoutMs: 30000);
                var text = Text(box);
                Assert.True(text.Contains(Running),
                    "DESK-023 a running copy that answers: say so, leave the icons alone: " + text);
                Assert.True(!text.Contains(CouldNot), "DESK-023 no attempt to restore the icons");
                Click(box, "OK");
                Assert.True(second.WaitForExit(20000), "DESK-023 the second copy quits");
                Assert.False(running.HasExited, "DESK-023 the running copy keeps running");
            }
            finally { Cleanup(running); if (second != null) Cleanup(second); }
        }

        [Fact]
        public void A_copy_too_old_to_answer_counts_as_answering()
        {
            var (sandbox, _, _) = NewSandbox();
            using var mutex = new Mutex(true, @"Local\Pickets.SingleInstance" + InstanceSuffix(sandbox), out bool created);
            Assert.True(created);
            using var app = Start(sandbox, "--restore-icons");
            try
            {
                var box = Retry(() => FindWindow(app.Id, "Pickets", HasButton("OK")), timeoutMs: 30000);
                Assert.True(Text(box).Contains(Running), "DESK-023 a copy without the answer events (before 1.16.3) counts as answering");
                Click(box, "OK");
                Assert.True(app.WaitForExit(20000));
            }
            finally { Cleanup(app); mutex.ReleaseMutex(); }
        }

        [Theory]
        [InlineData("--restore-icons")]
        [InlineData(null)]
        public void A_stuck_copy_is_reported_and_the_icons_brought_back(string? argument)
        {
            var (sandbox, _, data) = NewSandbox();
            string suffix = InstanceSuffix(sandbox);
            using var mutex = new Mutex(true, @"Local\Pickets.SingleInstance" + suffix, out bool created);
            using var ping = new EventWaitHandle(false, EventResetMode.AutoReset, @"Local\Pickets.Ping" + suffix);
            using var pong = new EventWaitHandle(false, EventResetMode.AutoReset, @"Local\Pickets.Pong" + suffix);
            Assert.True(created);
            var started = Stopwatch.StartNew();
            using var app = argument == null ? Start(sandbox) : Start(sandbox, argument);
            try
            {
                var box = Retry(() => FindWindow(app.Id, "Pickets", HasButton("OK")), timeoutMs: 30000);
                Assert.True(started.Elapsed >= TimeSpan.FromSeconds(4.5), "DESK-024 it waits 5 seconds for an answer");
                var text = Text(box);
                Assert.True(text.StartsWith(Stuck) && text.Contains(CouldNot), "DESK-024 says the copy is stuck, then the restore result: " + text);
                Click(box, "OK");
                Assert.True(app.WaitForExit(20000), "DESK-024 then quits");
                Assert.False(File.Exists(Path.Combine(data, "config.json")), "DESK-024 without starting fences");
            }
            finally { Cleanup(app); mutex.ReleaseMutex(); }
        }

        // =====================================================================
        // In-process: the desktop gestures, fed made-up mouse events
        // =====================================================================

        [StructLayout(LayoutKind.Sequential)]
        private struct HookEvent { public int X, Y; public uint MouseData, Flags, Time; public IntPtr ExtraInfo; }

        private const int WM_MOUSEMOVE = 0x200, WM_LBUTTONDOWN = 0x201, WM_LBUTTONUP = 0x202, WM_RBUTTONDOWN = 0x204, WM_RBUTTONUP = 0x205;

        private static IntPtr Feed(Func<int, IntPtr, IntPtr, IntPtr> hook, int message, int x, int y)
        {
            var p = Marshal.AllocHGlobal(Marshal.SizeOf<HookEvent>());
            try
            {
                Marshal.StructureToPtr(new HookEvent { X = x, Y = y }, p, false);
                return hook(0, new IntPtr(message), p);
            }
            finally { Marshal.FreeHGlobal(p); }
        }

        /// <summary>The gestures post to Application.Current's dispatcher; give them one on this
        /// test's thread, and take it away again afterwards so other tests see none.</summary>
        private static void WithApplication(Action body)
        {
            var t = typeof(System.Windows.Application);
            var instance = t.GetField("_appInstance", BindingFlags.NonPublic | BindingFlags.Static)!;
            var createdFlag = t.GetField("_appCreatedInThisAppDomain", BindingFlags.NonPublic | BindingFlags.Static)!;
            void Reset() { instance.SetValue(null, null); createdFlag.SetValue(null, false); }
            if (System.Windows.Application.Current != null) Reset();
            _ = new System.Windows.Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
            try { body(); }
            finally { Reset(); }
        }

        private static ContextMenu? OpenContextMenu()
        {
            foreach (PresentationSource source in PresentationSource.CurrentSources)
                if (source.RootVisual is DependencyObject root && FindVisual<ContextMenu>(root) is { IsOpen: true } menu)
                    return menu;
            return null;
        }

        private static T? FindVisual<T>(DependencyObject node) where T : DependencyObject
        {
            if (node is T hit) return hit;
            for (int i = 0; i < VisualTreeHelper.GetChildrenCount(node); i++)
                if (FindVisual<T>(VisualTreeHelper.GetChild(node, i)) is T found) return found;
            return null;
        }

        private static DesktopRightDragFenceSelector RightPressed(int x, int y, Action<string, Rect> chosen)
        {
            var s = new DesktopRightDragFenceSelector(r => chosen("fence", r), r => chosen("portal", r), r => chosen("monitor", r));
            s._rightDownOnDesktop = true; // as if pressed on the desktop (the real press looks under the real mouse)
            s._ptStartPx = new DesktopRightDragFenceSelector.POINT { X = x, Y = y };
            return s;
        }

        [Fact]
        public void Right_drag_needs_6_pixels_to_draw_a_box()
        {
            Ui.Run(() => WithApplication(() =>
            {
                var across = RightPressed(300, 300, (_, __) => { });
                Feed(across.MouseHookProc, WM_MOUSEMOVE, 305, 305);
                Assert.False(across._dragging, "DESK-071 5 px is still a click");
                Feed(across.MouseHookProc, WM_MOUSEMOVE, 306, 300);
                Assert.True(across._dragging, "DESK-071 6 px across draws the box");

                var down = RightPressed(300, 300, (_, __) => { });
                Feed(down.MouseHookProc, WM_MOUSEMOVE, 300, 294);
                Assert.True(down._dragging, "DESK-071 6 px up draws the box too");
                Ui.Pump(200);
                foreach (var s in new[] { across, down }) s.Dispose();
            }));
        }

        [Fact]
        public void A_right_drag_box_opens_the_menu_and_runs_the_choice_after_it_closes()
        {
            Ui.Run(() => WithApplication(() =>
            {
                // The smallest box, in pixels from (200, 200), that is 16 x 16 in that monitor's units.
                int min = Enumerable.Range(4, 100).First(px => ScreenLayout.DipFromPx(new Rect(200, 200, px, px)).Width >= 16);

                string? which = null;
                Rect got = Rect.Empty;
                ContextMenu? Drag(int w, int h)
                {
                    var s = RightPressed(200, 200, (k, r) => { which = k; got = r; });
                    Feed(s.MouseHookProc, WM_MOUSEMOVE, 210, 210);
                    var swallowed = Feed(s.MouseHookProc, WM_RBUTTONUP, 200 + w, 200 + h);
                    Assert.True(swallowed == new IntPtr(1), "DESK-070 the release is kept from Explorer");
                    Ui.Pump(400);
                    return OpenContextMenu();
                }

                void NoMenu(int w, int h, string why)
                {
                    var wrong = Drag(w, h);
                    if (wrong != null) CloseMenu(wrong, null); // don't leave it open when this fails
                    Assert.True(wrong == null, why);
                }
                NoMenu(min - 1, 200, "DESK-074 a box narrower than 16 opens no menu");
                NoMenu(200, min - 1, "DESK-074 a box lower than 16 opens no menu");

                var menu = Drag(min, min);
                Assert.True(menu != null, "DESK-074 a 16 x 16 box opens the menu");
                CloseMenu(menu!, null);

                foreach (var (index, kind) in new[] { (0, "fence"), (1, "portal"), (2, "monitor") })
                {
                    which = null;
                    menu = Drag(300, 150)!;
                    var items = menu.Items.Cast<object>().ToList();
                    Assert.Equal(new[] { "Create fence here", "Create folder portal here…", "Create system monitor here", "Cancel" }, // DESK-074 the menu
                                 items.OfType<MenuItem>().Select(m => (string)m.Header));
                    Assert.True(items[3] is Separator, "DESK-074 a separator before Cancel");
                    CloseMenu(menu, (MenuItem)items[index], () => Assert.True(which == null, "DESK-075 nothing runs while the menu is open"));
                    Assert.True(which == kind, $"DESK-075 '{((MenuItem)items[index]).Header}' runs the {kind} choice, got {which}");
                    var expected = ScreenLayout.DipFromPx(new Rect(200, 200, 300, 150));
                    Assert.True(Near(got, expected), $"DESK-075 with the box from press to release in that monitor's units: {got} vs {expected}");
                }

                which = null;
                menu = Drag(300, 150)!;
                CloseMenu(menu, menu.Items.OfType<MenuItem>().Last());
                Assert.True(which == null, "DESK-075 Cancel does nothing");
            }));
        }

        private static void CloseMenu(ContextMenu menu, MenuItem? click, Action? whileOpen = null)
        {
            click?.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent, click));
            Ui.Pump(100);
            whileOpen?.Invoke();
            menu.IsOpen = false;
            Ui.Pump(300);
        }

        private static bool Near(Rect a, Rect b) =>
            Math.Abs(a.X - b.X) < 0.01 && Math.Abs(a.Y - b.Y) < 0.01 && Math.Abs(a.Width - b.Width) < 0.01 && Math.Abs(a.Height - b.Height) < 0.01;

        [Fact]
        public void The_lasso_starts_past_4_pixels_reports_its_box_and_never_blocks_a_click()
        {
            Ui.Run(() => WithApplication(() =>
            {
                Rect? box = null;
                bool? additive = null;
                int ends = 0;
                var lasso = new DesktopLeftDragLasso((r, a) => { box = r; additive = a; }, () => ends++);
                lasso._armed = true; // as if pressed on the bare desktop with its icons hidden
                lasso._startPx = lasso._lastPx = new DesktopLeftDragLasso.POINT { X = 300, Y = 300 };
                lasso._additive = true;

                Assert.Equal(IntPtr.Zero, Feed(lasso.MouseHookProc, WM_MOUSEMOVE, 304, 296)); // DESK-081 moves pass through
                Ui.Pump(100);
                Assert.True(!lasso._dragging && box == null, "DESK-081 4 px isn't a lasso yet");

                Feed(lasso.MouseHookProc, WM_MOUSEMOVE, 296, 305);
                Ui.Pump(200);
                Assert.True(lasso._dragging, "DESK-081 more than 4 px (down) starts it");
                // DESK-081 the box spans from the press to the mouse, in screen pixels
                Assert.Equal(new Rect(296, 300, 4, 5), box);
                Assert.True(additive == true, "DESK-082 Ctrl held at the start: tiles outside the box keep their selection");
                Assert.True(lasso._overlay is { IsVisible: true }, "DESK-083 the box is drawn while dragging");

                Assert.Equal(IntPtr.Zero, Feed(lasso.MouseHookProc, WM_LBUTTONUP, 296, 305)); // DESK-081 the release passes through
                Ui.Pump(200);
                Assert.True(ends == 1, "DESK-083 releasing ends the lasso");
                Assert.True(lasso._overlay == null, "DESK-083 ... and removes the box");

                lasso._armed = true; // a press and release without moving: no lasso
                lasso._startPx = lasso._lastPx = new DesktopLeftDragLasso.POINT { X = 300, Y = 300 };
                Feed(lasso.MouseHookProc, WM_MOUSEMOVE, 300, 304);
                Feed(lasso.MouseHookProc, WM_LBUTTONUP, 300, 304);
                Ui.Pump(100);
                Assert.True(ends == 1, "DESK-081 a click is no lasso");
                lasso.Dispose();
            }));
        }

        [Fact]
        public void The_lasso_selects_the_tiles_its_box_touches()
        {
            Ui.Run(() =>
            {
                var dir = Ui.TempFolder();
                var paths = new[] { "a.txt", "b.txt", "c.txt" }.Select(n => Write(dir, n)).ToList();
                var fence = new FenceWindow(new FenceModel { Name = "Lasso", Left = 200, Top = 200, Width = 400, Height = 200, ItemPaths = paths.ToList() });
                fence.Show();
                Ui.Pump(700);
                Rect Tile(int i)
                {
                    var c = (FrameworkElement)fence.Items.ItemContainerGenerator.ContainerFromIndex(i);
                    return new Rect(c.PointToScreen(new Point(0, 0)), c.PointToScreen(new Point(c.ActualWidth, c.ActualHeight)));
                }
                var first = Tile(0);
                var lassoPx = new Rect(first.X + 2, first.Y + 2, 4, 4);
                Assert.False(lassoPx.IntersectsWith(Tile(2)));

                fence.ItemsSource[2].IsSelected = true;
                fence.SelectItemsInScreenRectPx(lassoPx, additive: true);
                Assert.True(fence.ItemsSource[0].IsSelected && fence.ItemsSource[2].IsSelected && !fence.ItemsSource[1].IsSelected,
                    "DESK-082 with Ctrl: the touched tile is selected, the others keep theirs");

                fence.SelectItemsInScreenRectPx(lassoPx, additive: false);
                Assert.True(fence.ItemsSource[0].IsSelected && !fence.ItemsSource[2].IsSelected,
                    "DESK-082 without Ctrl: tiles outside the box are deselected");
            });
        }

        [Fact]
        public void The_lasso_never_selects_tiles_out_of_view_or_in_a_rolled_up_fence()
        {
            Ui.Run(() =>
            {
                FenceWindow.Options = new AppOptions();
                var dir = Ui.TempFolder();
                var paths = Enumerable.Range(1, 24).Select(i => Write(dir, $"f{i:00}.txt")).ToList();
                var fence = new FenceWindow(new FenceModel { Name = "Scrolls", Left = 200, Top = 150, Width = 320, Height = 220, ItemPaths = paths.ToList() });
                fence.Show();
                Ui.Pump(700);
                Assert.True(fence.Scroller.ScrollableHeight > 0, "the tiles don't all fit: the fence scrolls");
                Rect Tile(int i)
                {
                    var c = (FrameworkElement)fence.Items.ItemContainerGenerator.ContainerFromIndex(i);
                    return new Rect(c.PointToScreen(new Point(0, 0)), c.PointToScreen(new Point(c.ActualWidth, c.ActualHeight)));
                }
                var win = DesktopHelper.WindowRectPx(new WindowInteropHelper(fence).Handle);
                int last = fence.ItemsSource.Count - 1;
                Assert.True(Tile(last).Top > win.Bottom, "the last tile lies below the fence's bottom edge");

                // A lasso on the desktop just under the fence, over where the hidden tiles lie.
                var underPx = new Rect(win.Left - 20, win.Bottom + 2, win.Width + 40, Tile(last).Bottom - win.Bottom + 20);
                Assert.True(underPx.IntersectsWith(Tile(last)), "the box covers a hidden tile");
                fence.SelectItemsInScreenRectPx(underPx, additive: true);
                Assert.True(fence.SelectedCount == 0, "DESK-082 tiles scrolled out of view are never selected by the lasso");

                fence.ItemsSource[last].IsSelected = true;
                fence.SelectItemsInScreenRectPx(underPx, additive: false);
                Assert.False(fence.ItemsSource[last].IsSelected, "DESK-082 without Ctrl a hidden tile is untouched, so deselected");

                // Rolled up: the tiles keep their old places under the title bar, but can't be seen.
                fence.ToggleCollapsed();
                Ui.Pump(700);
                Assert.True(fence.IsCollapsed && fence.Scroller.Visibility != Visibility.Visible, "rolled up");
                var bodyPx = new Rect(win.Left, win.Top + 60, win.Width, win.Height * 3);
                Assert.True(bodyPx.IntersectsWith(Tile(0)), "the box covers where the first tile was");
                fence.SelectItemsInScreenRectPx(bodyPx, additive: true);
                Assert.True(fence.SelectedCount == 0, "DESK-082 a rolled-up fence's tiles are never selected by the lasso");
            });
        }

        [DllImport("user32.dll")] private static extern int GetDoubleClickTime();
        [DllImport("user32.dll")] private static extern int GetSystemMetrics(int index);

        [Fact]
        public void A_double_click_is_two_presses_within_Windows_time_and_distance()
        {
            Ui.Run(() => WithApplication(() =>
            {
                // Clicks over a window of ours, which is never empty desktop: nothing is toggled.
                var w = new Window { Topmost = true, ShowActivated = false, WindowStyle = WindowStyle.None, Left = 300, Top = 300, Width = 300, Height = 300 };
                w.Show();
                Ui.Pump(200);
                var r = DesktopHelper.WindowRectPx(new WindowInteropHelper(w).Handle);
                int x = (int)(r.X + 50), y = (int)(r.Y + 50);
                int time = GetDoubleClickTime(), cx = GetSystemMetrics(36), cy = GetSystemMetrics(37);
                int calls = 0;
                DesktopDoubleClickMonitor._onDoubleClick = () => calls++;
                IntPtr Down(int px, int py) => Feed(DesktopDoubleClickMonitor.HookProc, WM_LBUTTONDOWN, px, py);
                void Apart() { Ui.WaitUntil(() => !DesktopDoubleClickMonitor._guardBusy, 3000); Thread.Sleep(time + 50); }

                try
                {
                    Apart();
                    Down(x, y);
                    Down(x + cx, y + cy);
                    Assert.True(DesktopDoubleClickMonitor._guardBusy, "DESK-093 two presses within the double-click time and distance are a double-click");
                    var since = Stopwatch.StartNew();
                    Ui.Pump(500);
                    Assert.True(DesktopDoubleClickMonitor._guardBusy, "DESK-093 further double-clicks are ignored for a while");
                    Assert.True(Ui.WaitUntil(() => !DesktopDoubleClickMonitor._guardBusy, 3000), "DESK-093 ... and counted again afterwards");
                    Assert.InRange(since.ElapsedMilliseconds, 800, 2000); // DESK-093 for 0.9 seconds
                    Assert.True(calls == 0, "DESK-094 a double-click on a Pickets window doesn't count");

                    Apart();
                    Down(x, y);
                    Down(x + cx + 1, y);
                    Assert.False(DesktopDoubleClickMonitor._guardBusy, "DESK-093 too far across is no double-click");

                    Apart();
                    Down(x, y);
                    Down(x, y + cy + 1);
                    Assert.False(DesktopDoubleClickMonitor._guardBusy, "DESK-093 too far down is no double-click");

                    Apart();
                    Down(x, y);
                    Thread.Sleep(time + 100);
                    Down(x, y);
                    Assert.False(DesktopDoubleClickMonitor._guardBusy, "DESK-093 too slow is no double-click");
                }
                finally
                {
                    DesktopDoubleClickMonitor._onDoubleClick = null;
                    Ui.WaitUntil(() => !DesktopDoubleClickMonitor._guardBusy, 3000);
                    w.Close();
                }
            }));
        }

        // =====================================================================
        // In-process: the overlay, Show desktop and the desktop layer
        // =====================================================================

        private const int GWL_EXSTYLE = -20;
        private const long WS_EX_TOPMOST = 0x8, WS_EX_TOOLWINDOW = 0x80, WS_EX_APPWINDOW = 0x40000;
        private const uint GW_HWNDNEXT = 2;

        [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW")] private static extern IntPtr GetWindowLongPtr(IntPtr hWnd, int index);
        [DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW")] private static extern IntPtr SetWindowLongPtr(IntPtr hWnd, int index, IntPtr value);
        [DllImport("user32.dll")] private static extern IntPtr GetWindow(IntPtr hWnd, uint cmd);
        [DllImport("user32.dll")] private static extern IntPtr GetTopWindow(IntPtr hWnd);
        [DllImport("user32.dll")] private static extern bool SetWindowPos(IntPtr hWnd, IntPtr after, int x, int y, int cx, int cy, uint flags);
        [DllImport("user32.dll")] private static extern uint GetDpiForWindow(IntPtr hWnd);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern IntPtr FindWindow(string? cls, string? title);
        [DllImport("user32.dll")] private static extern bool IsWindowVisible(IntPtr hWnd);

        private static long ExStyle(IntPtr h) => GetWindowLongPtr(h, GWL_EXSTYLE).ToInt64();
        private static bool IsTopmost(Window w) => (ExStyle(Handle(w)) & WS_EX_TOPMOST) != 0;
        private static IntPtr Handle(Window w) => new WindowInteropHelper(w).Handle;

        private static Window Plain(double left, double top)
        {
            var w = new Window { ShowActivated = false, WindowStyle = WindowStyle.None, Left = left, Top = top, Width = 120, Height = 80 };
            w.Show();
            return w;
        }

        // Our windows in z-order, top first.
        private static List<IntPtr> Order(params Window[] windows)
        {
            var set = windows.Select(Handle).ToHashSet();
            var list = new List<IntPtr>();
            for (var h = GetTopWindow(IntPtr.Zero); h != IntPtr.Zero; h = GetWindow(h, GW_HWNDNEXT))
                if (set.Contains(h)) list.Add(h);
            return list;
        }

        private static void ToTop(Window w) => SetWindowPos(Handle(w), IntPtr.Zero, 0, 0, 0, 0, 0x1 | 0x2 | 0x10); // HWND_TOP, no move/size/activate

        [Fact]
        public void The_overlay_covers_every_monitor_and_draws_the_box_at_its_pixels()
        {
            Ui.Run(() =>
            {
                var overlay = new ScreenOverlay(Brushes.Red, 1, Brushes.Transparent, 6, topmost: true);
                overlay.Show();
                Ui.Pump(200);
                var v = new Rect(GetSystemMetrics(76), GetSystemMetrics(77), GetSystemMetrics(78), GetSystemMetrics(79));
                Assert.Equal(v, DesktopHelper.WindowRectPx(Handle(overlay))); // DESK-122 the whole virtual screen, in pixels
                Assert.True(!overlay.IsActive && !overlay.ShowActivated && overlay.Topmost, "DESK-122 never activated; on top when asked");
                Assert.True(overlay._rect.Visibility != Visibility.Visible, "DESK-122 nothing shows before the first box");

                double s = VisualTreeHelper.GetDpi(overlay).DpiScaleX;
                overlay.UpdateRectPx(new Rect(v.X + 100, v.Y + 50, 40, 30));
                Assert.True(overlay._rect.Visibility == Visibility.Visible, "DESK-122 the box shows once given");
                // DESK-122 at its screen-pixel spot, in the overlay's own units
                Assert.Equal(new[] { 100 / s, 50 / s, 40 / s, 30 / s },
                             new[] { Canvas.GetLeft(overlay._rect), Canvas.GetTop(overlay._rect), overlay._rect.Width, overlay._rect.Height });

                overlay.UpdateRectPx(Rect.Empty);
                Assert.True(overlay._rect.Width == 40 / s, "DESK-122 a box with a negative size is ignored");
                overlay.Close();
            });
        }

        [Fact]
        public void The_overlays_leave_the_taskbars_alone_and_the_lasso_stays_above_the_fences()
        {
            Ui.Run(() =>
            {
                var real = ScreenOverlay.IsTaskbar;
                // This machine's taskbars that are on top now (none while a full-screen app runs, or without Explorer).
                var shell = TopDown().Where(h => real(h) && IsWindowVisible(h) && (ExStyle(h) & WS_EX_TOPMOST) != 0).ToList();
                var standIn = Plain(100, 100); // a taskbar of its own, for a machine without one
                var fence = new FenceWindow(new FenceModel { Name = "Lifted", Left = 200, Top = 200, Width = 300, Height = 200 });
                ScreenOverlay? lasso = null, box = null;
                try
                {
                    DesktopHelper.SetTopmost(Handle(standIn), true);
                    ScreenOverlay.IsTaskbar = h => h == Handle(standIn) || real(h);
                    fence.Show();
                    Ui.Pump(300);
                    // As on Show desktop (DESK-100): the fence is on top of everything, the taskbar too.
                    ShowDesktopWatcher.Lift(new List<IntPtr> { Handle(fence) });

                    lasso = new ScreenOverlay(Brushes.Red, 1, Brushes.Transparent, 0, topmost: true);
                    lasso.Show();
                    Ui.Pump(1000); // Windows looks for full-screen windows a moment after they show
                    var z = TopDown();
                    Assert.True(shell.All(h => (ExStyle(h) & WS_EX_TOPMOST) != 0),
                        "DESK-123 the lasso leaves every taskbar on top: Windows doesn't take it for a full-screen app");
                    var bars = shell.Append(Handle(standIn)).ToList();
                    Assert.True(bars.All(b => z.IndexOf(b) < z.IndexOf(Handle(lasso))), "DESK-123 the lasso is below every taskbar");
                    Assert.True(z.IndexOf(Handle(lasso)) < z.IndexOf(Handle(fence)) && (ExStyle(Handle(lasso)) & WS_EX_TOPMOST) != 0,
                        "DESK-123 and above a fence that was lifted over the taskbar, still on top of the desktop");
                    Assert.True(IsTopmost(fence), "DESK-123 the fence stays lifted");
                    lasso.Close();
                    Ui.Pump(500);

                    box = new ScreenOverlay(Brushes.Red, 1, Brushes.Transparent, 6, topmost: false);
                    box.Show();
                    Ui.Pump(1000);
                    z = TopDown();
                    Assert.True(shell.All(h => (ExStyle(h) & WS_EX_TOPMOST) != 0 && z.IndexOf(h) < z.IndexOf(Handle(box))),
                        "DESK-123 the right-drag box leaves every taskbar on top and stays below it");
                }
                finally
                {
                    ScreenOverlay.IsTaskbar = real;
                    ShowDesktopWatcher.Stop();
                    lasso?.Close();
                    box?.Close();
                    standIn.Close();
                }
            });
        }

        private static List<IntPtr> TopDown()
        {
            var list = new List<IntPtr>();
            for (var h = GetTopWindow(IntPtr.Zero); h != IntPtr.Zero && list.Count < 10000; h = GetWindow(h, GW_HWNDNEXT))
                list.Add(h);
            return list;
        }

        [Fact]
        public void Lifted_fences_keep_their_order_and_go_back_down()
        {
            Ui.Run(() =>
            {
                var a = Plain(100, 100);
                var b = Plain(150, 150);
                try
                {
                    ToTop(b);
                    ToTop(a);
                    Ui.Pump(100);
                    Assert.Equal(new[] { Handle(a), Handle(b) }, Order(a, b));

                    ShowDesktopWatcher.Lift(new List<IntPtr> { Handle(b), Handle(a) });
                    Assert.True(ShowDesktopWatcher.Lifted && IsTopmost(a) && IsTopmost(b), "DESK-103 lifted above the shown desktop");
                    Assert.Equal(new[] { Handle(a), Handle(b) }, Order(a, b)); // DESK-103 keeping their order among themselves
                    Assert.True(!a.IsActive && !b.IsActive, "DESK-103 without taking the focus");

                    Assert.False(ShowDesktopWatcher.DesktopIsAbove(new[] { Handle(a), Handle(b) }), "DESK-101 a fence above every desktop window: not Show desktop");
                    var progman = FindWindow("Progman", null);
                    if (progman != IntPtr.Zero && IsWindowVisible(progman))
                    {
                        // Windows keeps the desktop below every other window, so the only way to
                        // have it above "every fence" here is a fence that isn't on screen anymore.
                        var gone = Plain(200, 200);
                        var goneHandle = Handle(gone);
                        gone.Close();
                        Assert.True(ShowDesktopWatcher.DesktopIsAbove(new[] { goneHandle }), "DESK-101 a desktop window above every fence: Show desktop");
                    }

                    ShowDesktopWatcher.Stop();
                    Assert.False(ShowDesktopWatcher.Lifted, "DESK-104 stopping puts the fences back down");
                }
                finally
                {
                    ShowDesktopWatcher.Stop();
                    a.Close();
                    b.Close();
                }
            });
        }

        [Fact]
        public void A_fence_above_an_app_window_goes_below_it_without_anything_coming_to_the_front()
        {
            Ui.Run(() =>
            {
                var app = Plain(200, 200);
                var fence = new FenceWindow(new FenceModel { Name = "Corner", Left = 200, Top = 200, Width = 300, Height = 200 });
                fence.Show();
                Ui.Pump(300);
                try
                {
                    var h = Handle(app);
                    Assert.True(ShowDesktopWatcher.IsAppWindow(h), "DESK-117 a normal window counts");
                    Assert.False(ShowDesktopWatcher.IsAppWindow(Handle(fence)), "DESK-117 a fence doesn't");
                    DesktopHelper.SetTopmost(h, true);
                    Assert.False(ShowDesktopWatcher.IsAppWindow(h), "DESK-117 nor one that's always on top");
                    DesktopHelper.SetTopmost(h, false);
                    app.WindowState = WindowState.Minimized;
                    Ui.Pump(300);
                    Assert.False(ShowDesktopWatcher.IsAppWindow(h), "DESK-117 nor a minimized one");

                    // What the second click on the corner of the taskbar does: the window is back, under the fence.
                    ShowDesktopWatcher.Start();
                    app.WindowState = WindowState.Normal;
                    ToTop(app);
                    ToTop(fence);
                    Assert.True(ShowDesktopWatcher.IsAboveApp(Handle(fence)), "the fence is above the window");
                    ShowDesktopWatcher.CheckSoon();
                    Ui.Pump(300);
                    Assert.Equal(new[] { h, Handle(fence) }, Order(app, fence)); // DESK-116 the fence went below the window
                    Assert.True(ShowDesktopWatcher.AppIsAboveDesktop(), "DESK-117 and that window is above the desktop");
                }
                finally
                {
                    ShowDesktopWatcher.Stop();
                    fence.Close();
                    app.Close();
                }
            });
        }

        [Fact]
        public void A_fence_shown_while_lifted_goes_above_the_desktop_and_is_never_minimized()
        {
            Ui.Run(() =>
            {
                var fence = new FenceWindow(new FenceModel { Name = "Layer", Left = 200, Top = 200, Width = 300, Height = 200 });
                fence.Show();
                Ui.Pump(300);
                try
                {
                    var h = Handle(fence);
                    Assert.True((ExStyle(h) & WS_EX_TOOLWINDOW) != 0 && (ExStyle(h) & WS_EX_APPWINDOW) == 0 && !fence.ShowInTaskbar,
                        "DESK-111 a fence is a tool window: not in Alt+Tab or on the taskbar");

                    ShowDesktopWatcher.Lift(new List<IntPtr>());
                    fence.EnsureBottomZOrder();
                    Assert.True(IsTopmost(fence), "DESK-105 a fence shown while lifted goes above the shown desktop");
                    ShowDesktopWatcher.Stop();
                    fence.EnsureBottomZOrder();
                    Assert.False(IsTopmost(fence), "DESK-105 otherwise it goes back to the desktop layer");

                    fence.WindowState = WindowState.Minimized;
                    Ui.Pump(200);
                    Assert.True(fence.WindowState == WindowState.Normal && fence.IsVisible, "DESK-106 a fence never stays minimized");
                }
                finally { ShowDesktopWatcher.Stop(); }
            });
        }

        [Fact]
        public void A_clicked_fence_goes_just_above_the_highest_other_fence()
        {
            Ui.Run(() =>
            {
                var a = Plain(100, 100);
                var b = Plain(130, 130);
                var c = Plain(160, 160);
                try
                {
                    ToTop(c); ToTop(b); ToTop(a);
                    Ui.Pump(100);
                    Assert.Equal(new[] { Handle(a), Handle(b), Handle(c) }, Order(a, b, c));

                    DesktopHelper.RaiseAbove(Handle(c), new[] { Handle(a), Handle(b) });
                    Assert.Equal(new[] { Handle(c), Handle(a), Handle(b) }, Order(a, b, c)); // DESK-112 above the highest other fence
                    Assert.True(GetWindow(Handle(c), GW_HWNDNEXT) == Handle(a), "DESK-112 directly above it");
                    Assert.False(IsTopmost(c), "DESK-112 still below app windows");

                    ToTop(b);
                    Ui.Pump(50);
                    DesktopHelper.RaiseAbove(Handle(b), new[] { Handle(a), Handle(c) });
                    Assert.Equal(new[] { Handle(b), Handle(c), Handle(a) }, Order(a, b, c)); // DESK-112 one already above them all stays put
                }
                finally { a.Close(); b.Close(); c.Close(); }
            });
        }

        [Fact]
        public void Fences_can_be_lifted_above_app_windows_and_dropped_back()
        {
            Ui.Run(() =>
            {
                var w = Plain(100, 100);
                try
                {
                    DesktopHelper.SetTopmost(Handle(w), true);
                    Assert.True(IsTopmost(w), "DESK-113 lifted above app windows");
                    DesktopHelper.SetTopmost(Handle(w), false);
                    Assert.False(IsTopmost(w), "DESK-113 dropped back");

                    SetWindowLongPtr(Handle(w), GWL_EXSTYLE, new IntPtr(ExStyle(Handle(w)) | WS_EX_APPWINDOW));
                    DesktopHelper.HideFromAltTab(Handle(w));
                    Assert.True((ExStyle(Handle(w)) & WS_EX_TOOLWINDOW) != 0 && (ExStyle(Handle(w)) & WS_EX_APPWINDOW) == 0,
                        "DESK-111 hidden from Alt+Tab: a tool window, no app window");
                }
                finally { w.Close(); }
            });
        }

        [Fact]
        public void Windows_are_placed_in_screen_pixels_at_their_monitors_scale()
        {
            Ui.Run(() =>
            {
                var dip = new Rect(140, 120, 333, 222);
                var w = new Window { ShowActivated = false, WindowStyle = WindowStyle.None };
                DesktopHelper.PlaceWindow(w, dip);
                Assert.Equal(dip, new Rect(w.Left, w.Top, w.Width, w.Height)); // DESK-121 before the window exists: taken as given
                w.Show();
                Ui.Pump(200);
                try
                {
                    var px = ScreenLayout.PxFromDip(dip);
                    double s = GetDpiForWindow(Handle(w)) / 96.0;
                    var r = DesktopHelper.WindowRectPx(Handle(w));
                    // DESK-121 placed in pixels at the spot, sized with the scale of the monitor it's on
                    Assert.Equal(new Rect(Math.Round(px.X), Math.Round(px.Y), Math.Round(dip.Width * s), Math.Round(dip.Height * s)), r);

                    DesktopHelper.PlaceWindow(w, new Rect(180, 160, double.NaN, double.NaN));
                    var moved = DesktopHelper.WindowRectPx(Handle(w));
                    var to = ScreenLayout.PxFromDip(new Rect(180, 160, 0, 0));
                    // DESK-121 a window sized to its content is only moved
                    Assert.Equal(new Rect(Math.Round(to.X), Math.Round(to.Y), r.Width, r.Height), moved);

                    DesktopHelper.MoveWindowPx(Handle(w), (int)r.X + 7, (int)r.Y + 9);
                    Assert.Equal(new Rect(r.X + 7, r.Y + 9, r.Width, r.Height), DesktopHelper.WindowRectPx(Handle(w))); // DESK-121 moved in pixels, same size
                }
                finally { w.Close(); }
            });
        }

        // =====================================================================
        // Helpers for the sandboxed app
        // =====================================================================

        private static string Write(string dir, string name)
        {
            var p = Path.Combine(dir, name);
            File.WriteAllText(p, "x");
            return p;
        }

        private static bool WaitFor(Func<bool> condition, int ms = 8000)
        {
            var until = DateTime.UtcNow.AddMilliseconds(ms);
            while (true)
            {
                try { if (condition()) return true; }
                catch (ElementNotAvailableException) { }
                catch (TimeoutException) { }
                if (DateTime.UtcNow > until) return false;
                Thread.Sleep(200);
            }
        }

        private static (string Sandbox, string Desktop, string Data) NewSandbox()
        {
            var sandbox = Ui.TempFolder();
            var desktop = Directory.CreateDirectory(Path.Combine(sandbox, "Desktop")).FullName;
            var data = Directory.CreateDirectory(Path.Combine(sandbox, "AppData")).FullName;
            return (sandbox, desktop, data);
        }

        private static void WriteConfig(string data, object config) =>
            File.WriteAllText(Path.Combine(data, "config.json"), JsonSerializer.Serialize(config));

        private static JsonDocument ReadConfig(string data) => JsonDocument.Parse(File.ReadAllText(Path.Combine(data, "config.json")));

        private static string[] Items(JsonElement fence) =>
            fence.GetProperty("ItemPaths").EnumerateArray().Select(p => p.GetString()!).ToArray();

        private static Process Start(string sandbox, params string[] args)
        {
            var start = new ProcessStartInfo(PicketsExe()) { UseShellExecute = false };
            foreach (var a in args) start.ArgumentList.Add(a);
            start.Environment["PICKETS_SANDBOX"] = sandbox;
            return Process.Start(start)!;
        }

        private static void Quit(Process app)
        {
            ((WindowPattern)WaitForWindow(app.Id, "Pickets").GetCurrentPattern(WindowPattern.Pattern)).Close();
            Assert.True(app.WaitForExit(20000), "Pickets didn't quit after its window was closed.");
        }

        private static void Cleanup(Process app)
        {
            try { if (!app.HasExited) app.Kill(); } catch { /* gone */ }
            Ui.DeleteTempFolders();
        }

        /// <summary>Services/Sandbox's suffix for the single-instance names of a sandbox folder.</summary>
        private static string InstanceSuffix(string sandbox)
        {
            var root = Path.GetFullPath(sandbox.Trim()).ToUpperInvariant();
            uint hash = root.Aggregate(2166136261u, (h, c) => (h ^ c) * 16777619u);
            return "." + Convert.ToHexString(BitConverter.GetBytes(hash));
        }

        // Windows translates the caption on a native message box's only button.
        private static AutomationElement? FindButton(AutomationElement window, string name)
        {
            var button = new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Button);
            if (name == "OK" && window.Current.ClassName == "#32770")
            {
                var buttons = window.FindAll(TreeScope.Children, button); // exclude the title bar's Close button
                return buttons.Count == 1 ? buttons[0] : null;
            }
            return window.FindFirst(TreeScope.Descendants, new AndCondition(button,
                new PropertyCondition(AutomationElement.NameProperty, name)));
        }

        private static Func<AutomationElement, bool> HasButton(string name) => w => FindButton(w, name) != null;

        private static string Text(AutomationElement window) =>
            string.Join("\n", window.FindAll(TreeScope.Descendants, new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Text))
                                    .Cast<AutomationElement>().Select(e => e.Current.Name));

        private static AutomationElement? FindWindow(int processId, string name, Func<AutomationElement, bool>? where = null)
        {
            var named = new AndCondition(
                new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Window),
                new PropertyCondition(AutomationElement.NameProperty, name));
            var tops = AutomationElement.RootElement.FindAll(TreeScope.Children,
                new PropertyCondition(AutomationElement.ProcessIdProperty, processId)).Cast<AutomationElement>().ToList();
            return tops.Where(t => t.Current.Name == name)
                       .Concat(tops.SelectMany(t => t.FindAll(TreeScope.Descendants, named).Cast<AutomationElement>()))
                       .FirstOrDefault(w => where == null || where(w));
        }

        private static void Click(AutomationElement window, string button)
        {
            var found = Retry(() => FindButton(window, button));
            ((InvokePattern)found.GetCurrentPattern(InvokePattern.Pattern)).Invoke();
        }

        private static string[] TileNames(AutomationElement fenceWindow, string listName)
        {
            var list = Retry(() => fenceWindow.FindFirst(TreeScope.Descendants, new AndCondition(
                new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.List),
                new PropertyCondition(AutomationElement.NameProperty, listName))));
            return list.FindAll(TreeScope.Children, new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.ListItem))
                       .Cast<AutomationElement>().Select(e => e.Current.Name).ToArray();
        }

        private static AutomationElement WaitForWindow(int processId, string name) =>
            Retry(() => AutomationElement.RootElement.FindFirst(TreeScope.Children, new AndCondition(
                new PropertyCondition(AutomationElement.ProcessIdProperty, processId),
                // At startup the same handle can first appear as a Win32 window with no children.
                new PropertyCondition(AutomationElement.FrameworkIdProperty, "WPF"),
                new PropertyCondition(AutomationElement.NameProperty, name))), timeoutMs: 30000);

        private static T Retry<T>(Func<T?> attempt, int timeoutMs = 10000) where T : class
        {
            var until = DateTime.UtcNow.AddMilliseconds(timeoutMs);
            while (true)
            {
                try { if (attempt() is T found) return found; }
                catch (ElementNotAvailableException) { /* the UI changed under us; look again */ }
                if (DateTime.UtcNow > until) throw new TimeoutException("Gave up waiting for the UI.");
                Thread.Sleep(200);
            }
        }

        private static string PicketsExe()
        {
            var here = AppContext.BaseDirectory;
            var dir = new DirectoryInfo(here);
            while (dir != null && !File.Exists(Path.Combine(dir.FullName, "Pickets.sln"))) dir = dir.Parent;
            if (dir == null) throw new FileNotFoundException("Couldn't find the repository root from " + here);
            var config = new DirectoryInfo(here.TrimEnd('\\')).Parent!.Name;
            var exe = Path.Combine(dir.FullName, "Pickets", "bin", config, "net8.0-windows", "Pickets.exe");
            if (!File.Exists(exe)) throw new FileNotFoundException("Build Pickets first.", exe);
            return exe;
        }
    }
}
