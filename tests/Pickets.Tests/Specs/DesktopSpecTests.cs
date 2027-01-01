using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml.Linq;
using Microsoft.Win32;
using Pickets.Services;
using Xunit;

namespace Pickets.Tests.Specs
{
    /// <summary>docs/specs/desktop.md (DESK-): taking over the desktop, which items are on it,
    /// the Desktop fence, repairing a config, and the files that go with it. The parts that need
    /// windows are in tests/Pickets.UiTests/Specs/DesktopSpecUiTests.cs.</summary>
    public class DesktopSpecTests : IDisposable
    {
        private readonly string _dir = Path.Combine(Path.GetTempPath(), "Pickets.DeskSpec." + Guid.NewGuid().ToString("N"));

        public DesktopSpecTests() => Directory.CreateDirectory(_dir);

        public void Dispose()
        {
            try
            {
                foreach (var f in Directory.EnumerateFileSystemEntries(_dir, "*", SearchOption.AllDirectories))
                    File.SetAttributes(f, FileAttributes.Normal);
                Directory.Delete(_dir, recursive: true);
            }
            catch { /* the OS cleans temp */ }
        }

        private static FenceModel Fence(string name, params string[] items) => new() { Name = name, ItemPaths = items.ToList() };

        private const string ThisPc = "{20D04FE0-3AEA-1069-A2D8-08002B30309D}";
        private const string UsersFiles = "{59031A47-3F72-44A7-89C5-5595FE6B30EE}";
        private const string Network = "{F02C1A0D-BE21-4350-88B0-7367FC96EF3C}";
        private const string RecycleBin = "{645FF040-5081-101B-9F08-00AA002F954E}";
        private const string ControlPanel = "{5399E694-6CE5-4D6C-8FCE-1D8870FDCBA0}";

        // ----- Taking over -----

        [Fact]
        public void Desktop_label_checks_all_names_ignoring_case()
        {
            var names = new[] { "Desktop", "BUREAU" };
            // DESK-043 the layout already uses the French translation
            Assert.Equal("Desktop", DesktopTakeover.DesktopLabel(names, "Bureau"));
            Assert.Equal("桌面", DesktopTakeover.DesktopLabel(names, "桌面"));
        }

        [Fact]
        public void Without_a_saved_answer_only_items_in_a_fence_for_desktop_items_count()
        {
            var portal = new FenceModel { Name = "P", IsPortal = true, FolderPath = @"C:\Docs", ItemPaths = new() { @"C:\Docs\a.txt" } };
            var monitor = new FenceModel { Name = "M", IsMonitor = true, ItemPaths = new() { @"C:\x.txt" } };
            Assert.False(DesktopTakeover.IsTakenOver(null, new[] { portal, monitor, Fence("Empty") }),
                "DESK-003 portals, monitors and empty fences don't count as holding desktop items");
            Assert.True(DesktopTakeover.IsTakenOver(null, new[] { portal, Fence("Empty"), Fence("Work", @"C:\Users\a\Desktop\x.txt") }),
                "DESK-003 one fence holding one desktop item is enough");
            Assert.True(DesktopTakeover.HoldsDesktopItems(new[] { Fence("Work", "x") }),
                "DESK-004 a fence holding an item is what starts the takeover");
            Assert.False(DesktopTakeover.HoldsDesktopItems(new[] { monitor, portal }),
                "DESK-004 items in a portal or monitor never start the takeover");
        }

        [Fact]
        public void A_saved_answer_wins_either_way()
        {
            Assert.False(DesktopTakeover.IsTakenOver(false, new[] { Fence("Work", "x") }), "DESK-002 a saved false wins over a fence holding items");
            Assert.True(DesktopTakeover.IsTakenOver(true, new List<FenceModel>()), "DESK-002 a saved true wins over no fences");
        }

        [Fact]
        public void The_desktop_settings_start_as_documented()
        {
            var o = new AppOptions();
            Assert.Null(o.DesktopTakenOver); // DESK-003 a config from before the setting has no saved answer
            Assert.False(o.DoubleClickPeekFences, "DESK-090 double-click to hide fences is off by default");
            Assert.True(o.DoubleClickDesktopToToggleIcons, "DESK-090 double-click to show desktop icons is on by default");
            Assert.False(DesktopHelper.RestoreIconsOnExit, "DESK-011 nothing is restored on exit until MainWindow says it has taken over");
        }

        [Fact]
        public void An_old_config_with_the_removed_HideIconsOnStartup_key_still_loads()
        {
            var path = Path.Combine(_dir, "config.json");
            File.WriteAllText(path, """{ "Fences": [ { "Name": "Work" } ], "Options": { "HideIconsOnStartup": true, "DesktopTakenOver": true, "DoubleClickPeekFences": true } }""");
            var args = new object?[] { path, null };
            var ok = (bool)typeof(MainWindow).GetMethod("TryReadConfig", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)!.Invoke(null, args)!;
            var cfg = (AppConfig)args[1]!;
            Assert.True(ok && cfg.Fences.Single().Name == "Work", "DESK-010 a settings file with the removed key still loads");
            Assert.True(cfg.Options.DesktopTakenOver == true && cfg.Options.DoubleClickPeekFences,
                        "DESK-010 its other settings are kept (the taken-over desktop still hides the icons)");
        }

        [Fact]
        public void Before_the_takeover_a_double_click_never_touches_the_desktop_icons()
        {
            Assert.False(DesktopTakeover.DoubleClickTogglesIcons(toggleIconsSetting: true, takenOver: false),
                "DESK-095 before the takeover the icon toggle is off even with its switch on");
            Assert.True(DesktopTakeover.DoubleClickTogglesIcons(toggleIconsSetting: true, takenOver: true),
                "DESK-095 once taken over the switch toggles the icons");
            Assert.False(DesktopTakeover.DoubleClickTogglesIcons(toggleIconsSetting: false, takenOver: true),
                "DESK-091 with the switch off a double-click never toggles the icons");

            Assert.False(DesktopTakeover.WatchDoubleClicks(peekFencesSetting: false, toggleIconsSetting: true, takenOver: false),
                "DESK-095 before the takeover, with only the icon switch on, clicks aren't watched");
            Assert.True(DesktopTakeover.WatchDoubleClicks(peekFencesSetting: true, toggleIconsSetting: true, takenOver: false),
                "DESK-095 before the takeover the hide-fences switch still has clicks watched");
            Assert.True(DesktopTakeover.WatchDoubleClicks(peekFencesSetting: false, toggleIconsSetting: true, takenOver: true),
                "DESK-095 once taken over the icon switch has clicks watched");
            Assert.False(DesktopTakeover.WatchDoubleClicks(peekFencesSetting: false, toggleIconsSetting: false, takenOver: true),
                "DESK-091 with neither switch on, clicks aren't watched");
        }

        // ----- Repairing a config -----

        [Fact]
        public void Same_named_fences_merge_into_the_biggest_with_items_once_ignoring_case()
        {
            var small = Fence("Apps", @"C:\D\A.lnk", @"C:\D\new.lnk");
            var big = Fence("APPS", @"C:\D\a.lnk", @"C:\D\b.lnk", @"C:\D\c.lnk");
            var fences = new List<FenceModel> { small, big, Fence("Other", @"C:\D\o.txt") };

            Assert.True(FenceRepair.Repair(fences, "Desktop"), "DESK-050 a merge is a change");

            Assert.Equal(2, fences.Count); // DESK-050 the smaller copy is removed
            Assert.Same(big, fences.Single(f => f.Name.Equals("apps", StringComparison.OrdinalIgnoreCase))); // DESK-050 the biggest copy stays
            // DESK-050 its own items first, then the others' items it didn't have (ignoring case)
            Assert.Equal(new[] { @"C:\D\a.lnk", @"C:\D\b.lnk", @"C:\D\c.lnk", @"C:\D\new.lnk" }, big.ItemPaths);
        }

        [Fact]
        public void Each_item_stays_in_one_fence_specific_fences_first()
        {
            var desktop = Fence("desktop", "x", "y", "z");
            var first = Fence("Work", "y", "Y", "w");
            var second = Fence("Games", "w", "z", "g");
            var fences = new List<FenceModel> { desktop, first, second };

            Assert.True(FenceRepair.Repair(fences, "Desktop"), "DESK-051 dropping a duplicate is a change");

            // DESK-051 the catch-all is matched ignoring case and loses to every other fence
            Assert.Equal(new[] { "x" }, desktop.ItemPaths);
            // DESK-051 repeats inside one fence are dropped (ignoring case)
            Assert.Equal(new[] { "y", "w" }, first.ItemPaths);
            // DESK-051 between two other fences, the first one in the config keeps the item
            Assert.Equal(new[] { "z", "g" }, second.ItemPaths);
        }

        [Fact]
        public void Portals_and_monitors_are_never_touched_by_the_repair()
        {
            var monitorA = new FenceModel { Name = "PC", IsMonitor = true };
            var monitorB = new FenceModel { Name = "pc", IsMonitor = true };
            var portal = new FenceModel { Name = "Desktop", IsPortal = true, FolderPath = @"C:\A", ItemPaths = new() { "x" } };
            var desktop = Fence("Desktop", "x");
            var fences = new List<FenceModel> { monitorA, monitorB, portal, desktop };

            Assert.False(FenceRepair.Repair(fences, "Desktop"), "DESK-052 same-named monitors and a portal named Desktop are no duplicates");
            Assert.Equal(4, fences.Count); // DESK-052 nothing removed
            Assert.Equal(new[] { "x" }, portal.ItemPaths); // DESK-052 a portal's paths aren't claimed
            Assert.Equal(new[] { "x" }, desktop.ItemPaths); // DESK-052 ... so the Desktop fence keeps its item
        }

        [Fact]
        public void A_config_without_duplicates_is_unchanged()
        {
            var fences = new List<FenceModel> { Fence("Apps", "a", "b"), Fence("Desktop", "c"), new() { Name = "Apps", IsPortal = true, FolderPath = @"C:\A" } };
            Assert.False(FenceRepair.Repair(fences, "Desktop"), "DESK-053 nothing to repair, nothing changed");
            Assert.Equal(new[] { "a", "b" }, fences[0].ItemPaths); // DESK-053 items left as they were
            Assert.Equal(3, fences.Count); // DESK-053 every fence still there
        }

        // ----- Which items are on the desktop -----

        [Fact]
        public void A_desktop_folder_lists_folders_first_and_only_what_Explorer_shows()
        {
            Directory.CreateDirectory(Path.Combine(_dir, "zFolder"));
            File.WriteAllText(Path.Combine(_dir, "a.txt"), "x");
            File.WriteAllText(Path.Combine(_dir, "b.lnk"), "x");
            File.WriteAllText(Path.Combine(_dir, "~lock.tmp"), "x");
            var hidden = Path.Combine(_dir, "hidden.txt");
            File.WriteAllText(hidden, "x");
            File.SetAttributes(hidden, FileAttributes.Hidden);
            var ini = Path.Combine(_dir, "desktop.ini");
            File.WriteAllText(ini, "x");
            File.SetAttributes(ini, FileAttributes.Hidden | FileAttributes.System);

            var entries = DesktopItems.SafeEntries(_dir).ToList();
            var shows = DesktopItems.ExplorerShows.Read();

            Assert.True(entries.Count > 0 && entries[0] == Path.Combine(_dir, "zFolder"), "DESK-030 folders come first");
            Assert.Contains(Path.Combine(_dir, "a.txt"), entries); // DESK-030 files directly in the folder are items
            Assert.Contains(Path.Combine(_dir, "b.lnk"), entries); // DESK-030
            Assert.DoesNotContain(Path.Combine(_dir, "~lock.tmp"), entries); // DESK-031 .tmp files never
            Assert.True(entries.Contains(hidden) == shows.Hidden, "DESK-031 a hidden item only with Show hidden items on");
            Assert.True(entries.Contains(ini) == (shows.Hidden && shows.ProtectedSystem), "DESK-031 desktop.ini only with protected files shown too");
            Assert.Empty(DesktopItems.SafeEntries(Path.Combine(_dir, "missing"))); // DESK-030 a missing desktop folder has no items
        }

        [Fact]
        public void Only_items_Explorer_shows_are_shown()
        {
            var plain = Path.Combine(_dir, "Plain.txt");
            File.WriteAllText(plain, "x");
            var temp = Path.Combine(_dir, "~WRD0001.tmp");
            File.WriteAllText(temp, "x");
            var sys = Path.Combine(_dir, "System.dat");
            File.WriteAllText(sys, "x");
            File.SetAttributes(sys, FileAttributes.System);

            Assert.True(DesktopItems.IsShown(plain), "DESK-031 a normal file is shown");
            Assert.True(DesktopItems.IsShown(sys), "DESK-031 a system file that isn't hidden is shown");
            Assert.False(DesktopItems.IsShown(temp), "DESK-031 a .tmp file never is");
            Assert.False(DesktopItems.IsShown(Path.Combine(_dir, "gone.txt")), "DESK-031 an item that's gone counts as not shown");

            var shows = new DesktopItems.ExplorerShows(Hidden: false, ProtectedSystem: true);
            Assert.False(shows.Shows(@"C:\D\desktop.ini", FileAttributes.Hidden | FileAttributes.System),
                "DESK-031 protected files need Show hidden items too");
            Assert.False(shows.Shows(@"C:\D\TEMP.TMP", FileAttributes.Normal), "DESK-031 .tmp in any case");
        }

        [Fact]
        public void Explorers_two_settings_are_read_from_its_Advanced_key()
        {
            using var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced");
            bool hidden = key?.GetValue("Hidden") is int h && h == 1;
            bool super = key?.GetValue("ShowSuperHidden") is int s && s == 1;
            var read = DesktopItems.ExplorerShows.Read();
            Assert.True(read.Hidden == hidden, "DESK-032 Hidden = 1 means Show hidden items");
            Assert.True(read.ProtectedSystem == super, "DESK-032 ShowSuperHidden = 1 means protected files are shown");
            Assert.False(default(DesktopItems.ExplorerShows).Hidden || default(DesktopItems.ExplorerShows).ProtectedSystem,
                "DESK-032 missing values mean off");
        }

        [Fact]
        public void Special_icons_show_as_Windows_shows_them()
        {
            using var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Explorer\HideDesktopIcons\NewStartPanel");
            foreach (var clsid in new[] { ThisPc, UsersFiles, Network, RecycleBin, ControlPanel })
            {
                object? value = key?.GetValue(clsid);
                bool expected = value is int i ? i == 0 : clsid == RecycleBin;
                Assert.True(DesktopItems.IsSpecialShown(clsid) == expected,
                    $"DESK-033 {clsid}: shown when its value is 0, without a value only the Recycle Bin");
            }
            Assert.False(DesktopItems.IsSpecialShown("{00000000-0000-0000-0000-000000000001}"), "DESK-033 an unknown icon without a value isn't shown");
        }

        [Theory]
        [InlineData("shell:::" + ThisPc, "This PC")]
        [InlineData("shell:::" + UsersFiles, "User's Files")]
        [InlineData("shell:::" + Network, "Network")]
        [InlineData("shell:::" + RecycleBin, "Recycle Bin")]
        [InlineData("shell:::" + ControlPanel, "Control Panel")]
        [InlineData(@"C:\D\Word.lnk", "Word")]
        [InlineData(@"C:\D\Site.URL", "Site")]
        [InlineData(@"C:\D\Budget.xlsx", "Budget.xlsx")]
        [InlineData(@"C:\D\Notes", "Notes")]
        public void Tiles_are_labeled_like_the_desktop(string path, string label)
        {
            Assert.True(DesktopItems.LabelFor(path) == label, $"DESK-034 {path} is labeled {label}, got {DesktopItems.LabelFor(path)}");
        }

        [Fact]
        public void A_folder_is_labeled_by_its_whole_name()
        {
            var folder = Directory.CreateDirectory(Path.Combine(_dir, "Old.lnk")).FullName;
            Assert.True(DesktopItems.LabelFor(folder) == "Old.lnk", "DESK-034 folders keep their whole name, even one ending in .lnk");
        }

        [Fact]
        public void Desktop_items_are_those_directly_in_a_desktop_folder()
        {
            var user = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
            var common = Environment.GetFolderPath(Environment.SpecialFolder.CommonDesktopDirectory);
            Assert.True(DesktopItems.IsOnDesktop(Path.Combine(user, "Report.docx")), "DESK-035 directly on the user's desktop");
            Assert.True(DesktopItems.IsOnDesktop(Path.Combine(user.ToUpperInvariant(), "Report.docx")), "DESK-035 in any case");
            if (!string.IsNullOrEmpty(common))
                Assert.True(DesktopItems.IsOnDesktop(Path.Combine(common, "Shared.lnk")), "DESK-035 directly on the Public Desktop");
            Assert.False(DesktopItems.IsOnDesktop(Path.Combine(user, "Folder", "Report.docx")), "DESK-035 not inside a subfolder");
            Assert.False(DesktopItems.IsOnDesktop(Path.Combine(_dir, "x.txt")), "DESK-035 not elsewhere");
            Assert.True(DesktopItems.IsOnDesktop("shell:::" + RecycleBin), "DESK-035 shell: items count");
            Assert.False(DesktopItems.IsOnDesktop(" "), "DESK-035 an empty path doesn't");
            Assert.True(DesktopItems.Roots().SequenceEqual(new[] { user, common }), "DESK-030 the user's and the Public Desktop folder");
        }

        [Fact]
        public void Old_name_based_items_resolve_to_paths()
        {
            Assert.True(DesktopItems.ResolvePath("recycle bin") == "shell:::" + RecycleBin, "DESK-036 a special icon's name, any case");
            Assert.True(DesktopItems.ResolvePath("This PC") == "shell:::" + ThisPc, "DESK-036 This PC");
            var profile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            Assert.True(DesktopItems.ResolvePath(Path.GetFileName(profile).ToUpperInvariant()) == profile, "DESK-036 the account name gives the profile folder");
            Assert.Null(DesktopItems.ResolvePath(" ")); // DESK-036 an empty name matches nothing
            Assert.Null(DesktopItems.ResolvePath("No such item " + Guid.NewGuid().ToString("N"))); // DESK-036 nothing matches: dropped
        }

        // ----- Renames outside Pickets -----

        [Fact]
        public void A_rename_that_only_changes_case_is_followed()
        {
            var lower = Path.Combine(_dir, "report.docx");
            File.WriteAllText(lower, "x");
            var upper = Path.Combine(_dir, "Report.docx");
            File.Move(lower, upper); // as Explorer does it: the old spelling still "exists" on this file system
            Assert.True(Directory.GetFiles(_dir).Contains(upper), "the rename happened on disk");
            // DESK-062 a case-only rename is a rename, not a save in place
            Assert.Equal(MainWindow.PendingRename.Renamed, MainWindow.SettleRename(lower, upper));

            var doc = Path.Combine(_dir, "Notes.docx");
            File.WriteAllText(doc, "saved");
            // DESK-062 renamed away and the original's name back (a save by renaming): it stays as it was
            Assert.Equal(MainWindow.PendingRename.SavedInPlace, MainWindow.SettleRename(doc, Path.Combine(_dir, "~WRL0001.tmp")));
            // DESK-062 a plain rename is followed
            Assert.Equal(MainWindow.PendingRename.Renamed, MainWindow.SettleRename(Path.Combine(_dir, "Old.txt"), doc));
            // DESK-062 renamed and then gone: it leaves its fence
            Assert.Equal(MainWindow.PendingRename.Gone, MainWindow.SettleRename(Path.Combine(_dir, "Old.txt"), Path.Combine(_dir, "Gone.txt")));
            // DESK-062 a case-only rename whose file is gone by then is gone too
            Assert.Equal(MainWindow.PendingRename.Gone, MainWindow.SettleRename(Path.Combine(_dir, "gone.txt"), Path.Combine(_dir, "Gone.txt")));
        }

        // ----- Right-drag -----

        [Fact]
        public void Right_presses_on_Windows_icons_go_back_to_Explorer()
        {
            var (iconsVisible, underCursor, emptyAt, post, handBack) = (DesktopRightDragFenceSelector.IconsVisible,
                DesktopRightDragFenceSelector.DesktopUnderCursor, DesktopRightDragFenceSelector.EmptyDesktopAt,
                DesktopRightDragFenceSelector.Post, DesktopRightDragFenceSelector.HandBack);
            var askExplorer = DesktopRightDragFenceSelector.AskExplorer;
            var data = System.Runtime.InteropServices.Marshal.AllocHGlobal(64);
            try
            {
                DesktopRightDragFenceSelector.AskExplorer = (ask, then) => then(ask()); // answers at once
                System.Runtime.InteropServices.Marshal.Copy(new byte[64], 0, data, 64); // at (0, 0), not one of Pickets' own clicks
                const int WM_MOUSEMOVE = 0x200, WM_RBUTTONDOWN = 0x204, WM_RBUTTONUP = 0x205;
                bool visible = true, onEmpty = false;
                int handBacks = 0;
                var posted = new List<Action>();
                DesktopRightDragFenceSelector.IconsVisible = () => visible;
                DesktopRightDragFenceSelector.DesktopUnderCursor = () => true;
                DesktopRightDragFenceSelector.EmptyDesktopAt = (_, _) => onEmpty;
                DesktopRightDragFenceSelector.Post = posted.Add; // run by hand: no dispatcher, no real input
                DesktopRightDragFenceSelector.HandBack = () => handBacks++;

                // Icons showing, press on an icon: taken in the hook, then given back once the check has run.
                var s = new DesktopRightDragFenceSelector(_ => { }, _ => { }, _ => { });
                Assert.Equal(new IntPtr(1), s.MouseHookProc(0, new IntPtr(WM_RBUTTONDOWN), data));
                Assert.True(posted.Count == 1, "DESK-077 with Windows' icons showing, an icon check follows the press");
                posted[0]();
                Assert.True(handBacks == 1 && !s._rightDownOnDesktop, "DESK-077 a press on an icon goes back to Explorer");
                Assert.True(s.MouseHookProc(0, new IntPtr(WM_MOUSEMOVE), data) != new IntPtr(1) &&
                            s.MouseHookProc(0, new IntPtr(WM_RBUTTONUP), data) != new IntPtr(1),
                            "DESK-077 and so does the rest of that drag");

                // Icons showing, press on empty desktop: Pickets keeps it for its box.
                posted.Clear(); onEmpty = true;
                var t = new DesktopRightDragFenceSelector(_ => { }, _ => { }, _ => { });
                Assert.Equal(new IntPtr(1), t.MouseHookProc(0, new IntPtr(WM_RBUTTONDOWN), data));
                posted.ForEach(a => a());
                Assert.True(handBacks == 1 && t._rightDownOnDesktop, "DESK-077 on empty desktop the box works as with the icons hidden");

                // Explorer answers only after the button was released: the release has dealt with it.
                posted.Clear(); onEmpty = false;
                var waiting = new List<Action>();
                DesktopRightDragFenceSelector.AskExplorer = (ask, then) => waiting.Add(() => then(ask()));
                var v = new DesktopRightDragFenceSelector(_ => { }, _ => { }, _ => { });
                v.MouseHookProc(0, new IntPtr(WM_RBUTTONDOWN), data);
                posted.ForEach(a => a());
                Assert.True(waiting.Count == 1 && v._rightDownOnDesktop, "DESK-018 the press goes on while Explorer is asked");
                v._rightDownOnDesktop = false; // released
                waiting.ForEach(a => a());
                Assert.True(handBacks == 1, "DESK-077 a late answer never presses the button again");
                DesktopRightDragFenceSelector.AskExplorer = (ask, then) => then(ask());

                // Icons hidden: taken, nothing to check (DESK-070).
                posted.Clear(); visible = false;
                var u = new DesktopRightDragFenceSelector(_ => { }, _ => { }, _ => { });
                Assert.True(u.MouseHookProc(0, new IntPtr(WM_RBUTTONDOWN), data) == new IntPtr(1) && u._rightDownOnDesktop && posted.Count == 0,
                            "DESK-070 with the icons hidden Pickets takes the press");

                // A box released before the check ran opens its menu only if it started on empty desktop; one that
                // started on an icon is handed to Explorer as a right-drag instead.
                int drags = 0;
                void Drag() => drags++;
                Assert.False(DesktopRightDragFenceSelector.ShowsMenu(bigEnough: true, checkStart: true, startedOnEmpty: () => false, Drag),
                             "DESK-077 a box that started on an icon opens no menu");
                Assert.True(drags == 1, "DESK-077 a box released before the check that started on an icon is given to Explorer as a right-drag");
                Assert.False(DesktopRightDragFenceSelector.ShowsMenu(false, true, () => false, Drag));
                Assert.True(drags == 2, "DESK-077 so is a box too small for Pickets' menu: the drag was Explorer's");
                Assert.True(DesktopRightDragFenceSelector.ShowsMenu(true, true, () => true, Drag) &&
                            DesktopRightDragFenceSelector.ShowsMenu(true, false, () => false, Drag) &&
                            !DesktopRightDragFenceSelector.ShowsMenu(false, false, () => true, Drag),
                            "DESK-077 otherwise the menu follows DESK-074");
                Assert.True(drags == 2, "DESK-077 a box that started on empty desktop, or whose check already ran, gives Explorer nothing");
            }
            finally
            {
                System.Runtime.InteropServices.Marshal.FreeHGlobal(data);
                DesktopRightDragFenceSelector.IconsVisible = iconsVisible;
                DesktopRightDragFenceSelector.DesktopUnderCursor = underCursor;
                DesktopRightDragFenceSelector.EmptyDesktopAt = emptyAt;
                DesktopRightDragFenceSelector.Post = post;
                DesktopRightDragFenceSelector.HandBack = handBack;
                DesktopRightDragFenceSelector.AskExplorer = askExplorer;
            }
        }

        // ----- Restoring the icons, DPI: the files that ship -----

        private static string RepoRoot()
        {
            var dir = new DirectoryInfo(AppContext.BaseDirectory);
            while (dir != null && !File.Exists(Path.Combine(dir.FullName, "Pickets.sln"))) dir = dir.Parent;
            return dir?.FullName ?? throw new FileNotFoundException("Couldn't find the repository root.");
        }

        [Fact]
        public void The_installer_has_a_restore_icons_shortcut_in_the_Start_menu()
        {
            var doc = XDocument.Load(Path.Combine(RepoRoot(), "Pickets.Installer", "Package.wxs"));
            var menu = doc.Descendants().Single(e => e.Name.LocalName == "StandardDirectory" && (string?)e.Attribute("Id") == "ProgramMenuFolder");
            var shortcut = menu.Descendants().SingleOrDefault(e => e.Name.LocalName == "Shortcut" && (string?)e.Attribute("Name") == "Pickets - Restore desktop icons");
            Assert.True(shortcut != null, "DESK-025 the Start menu has 'Pickets - Restore desktop icons'");
            Assert.True((string?)shortcut!.Attribute("Arguments") == "--restore-icons", "DESK-025 it starts Pickets with --restore-icons");
            Assert.True((string?)shortcut.Attribute("Target") == "[INSTALLFOLDER]Pickets.exe", "DESK-025 it starts the installed Pickets.exe");
        }

        [Fact]
        public void The_app_is_per_monitor_DPI_aware()
        {
            var doc = XDocument.Load(Path.Combine(RepoRoot(), "Pickets", "app.manifest"));
            var awareness = doc.Descendants().Single(e => e.Name.LocalName == "dpiAwareness").Value.Trim();
            var aware = doc.Descendants().Single(e => e.Name.LocalName == "dpiAware").Value.Trim();
            // DESK-120 PerMonitorV2 first, PerMonitor as the fallback
            Assert.Equal("PerMonitorV2, PerMonitor", awareness);
            // DESK-120 and per monitor for Windows versions before dpiAwareness
            Assert.Equal("true/pm", aware);
            var os = doc.Descendants().Where(e => e.Name.LocalName == "supportedOS").Select(e => (string?)e.Attribute("Id")).ToList();
            Assert.True(os.Contains("{8e0f7a12-bfb3-4fe8-b9a5-48fd50a15a9a}"), "DESK-120 declares Windows 10 and 11");
            var csproj = File.ReadAllText(Path.Combine(RepoRoot(), "Pickets", "Pickets.csproj"));
            Assert.True(csproj.Contains("<ApplicationManifest>app.manifest</ApplicationManifest>"), "DESK-120 the manifest is the app's");
        }

        // ----- Lasso -----

        [Fact]
        public void The_lasso_counts_only_the_part_of_a_tile_the_fence_shows()
        {
            var shown = new System.Windows.Rect(100, 100, 300, 200);        // the fence's scroll area on screen
            var inView = new System.Windows.Rect(110, 110, 90, 90);
            var below = new System.Windows.Rect(110, 320, 90, 90);          // scrolled out of view, under the fence
            var cut = new System.Windows.Rect(210, 250, 90, 90);            // half shown: 250-300 seen, 300-340 not
            Assert.True(FenceWindow.LassoTouchesTile(new System.Windows.Rect(150, 150, 10, 10), inView, shown),
                "DESK-082 a tile in view that the box touches is selected");
            Assert.False(FenceWindow.LassoTouchesTile(new System.Windows.Rect(100, 310, 300, 200), below, shown),
                "DESK-082 a tile scrolled out of view is never selected by the lasso");
            Assert.False(FenceWindow.LassoTouchesTile(new System.Windows.Rect(200, 310, 200, 100), cut, shown),
                "DESK-082 the hidden part of a tile cut by the edge doesn't count");
            Assert.True(FenceWindow.LassoTouchesTile(new System.Windows.Rect(220, 280, 10, 10), cut, shown),
                "DESK-082 the visible part of a tile cut by the edge counts");
        }
    }
}
