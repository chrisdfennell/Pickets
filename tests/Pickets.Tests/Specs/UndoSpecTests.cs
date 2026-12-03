using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.ExceptionServices;
using System.Text.Json;
using Pickets.Services;
using Xunit;

namespace Pickets.Tests.Specs
{
    /// <summary>What an undo step holds and what undoing does (docs/specs/undo.md). The UI side
    /// (actions that record steps, the tray entry, fences reopening) is in Pickets.UiTests.</summary>
    public class UndoSpecTests
    {
        private static bool Exists(string _) => true;

        private static FenceModel Fence(string name, params string[] items) => new() { Name = name, ItemPaths = items.ToList() };

        [Fact]
        public void Move_steps_name_the_count_and_where_the_items_went()
        {
            // UNDO-001 one item
            Assert.Equal("Move 1 item to “Apps”", FenceWindow.MoveDescription(1, "“Apps”"));
            // UNDO-001 several items
            Assert.Equal("Move 3 items to “Docs”", FenceWindow.MoveDescription(3, "“Docs”"));
        }

        [Fact]
        public void An_action_made_of_smaller_undoable_ones_records_one_step()
        {
            var fences = new List<FenceModel> { Fence("Desktop", "a", "b") };
            var w = Shell(fences);
            var history = Get<UndoHistory>(w, "_undo");
            int countWhenInnerRan = -1;

            Undoable(w, "Auto-Import", () =>
            {
                Assert.True(history.Count == 1, "UNDO-007 the step is recorded before the action runs");
                fences[0].ItemPaths.Remove("a");
                Undoable(w, "Move 1 item to “Apps”", () => countWhenInnerRan = history.Count);
                Undoable(w, "Move 1 item to “Documents”", () => { });
            });

            Assert.True(countWhenInnerRan == 1 && history.Count == 1, "UNDO-007 the inner moves record no step of their own");
            // UNDO-007 the one step is the outer action
            Assert.Equal("Auto-Import", history.NextDescription);
            history.Undo(fences, Exists);
            // UNDO-007 the step was taken before the action changed anything
            Assert.Equal(new[] { "a", "b" }, fences[0].ItemPaths);

            Undoable(w, "Rearrange items", () => { });
            Assert.True(history.Count == 1, "UNDO-007 the next action records its own step again");
        }

        [Fact]
        public void A_step_holds_items_tabs_sort_and_place_but_not_looks()
        {
            var work = Fence("Work", "a", "b", "c");
            work.Tabs = new List<FenceTab> { new() { Name = "Main" }, new() { Name = "Docs", ItemPaths = { "c" } } };
            work.ActiveTab = 1;
            work.Sort = FenceSort.Manual;
            work.Left = 10; work.Top = 20; work.Width = 300; work.Height = 200;
            work.AccentColor = "#FF0000";
            var fences = new List<FenceModel> { Fence("Desktop"), work };
            var history = new UndoHistory();
            history.Record("Rearrange items", fences);

            work.ItemPaths = new List<string> { "c", "a" };
            work.Tabs[1].Name = "Renamed";
            work.Tabs[1].ItemPaths.Clear();
            work.ActiveTab = 0;
            work.Sort = FenceSort.Name;
            work.Left = 500; work.Top = 600; work.Width = 111; work.Height = 99;
            work.AccentColor = "#00FF00";
            work.Collapsed = true;
            work.Closed = true;
            fences.Reverse();

            history.Undo(fences, Exists);

            // UNDO-010 items in order
            Assert.Equal(new[] { "a", "b", "c" }, work.ItemPaths);
            // UNDO-010 tabs with their items
            Assert.Equal(new[] { "Main", "Docs" }, work.Tabs.Select(t => t.Name));
            // UNDO-010 tab items
            Assert.Equal(new[] { "c" }, work.Tabs[1].ItemPaths);
            // UNDO-010 the showing tab
            Assert.Equal(1, work.ActiveTab);
            // UNDO-010 the sort order
            Assert.Equal(FenceSort.Manual, work.Sort);
            // UNDO-010 position, size, color and state are not part of a step
            Assert.Equal((500.0, 600.0, 111.0, 99.0, "#00FF00", true, true),
                         (work.Left, work.Top, work.Width, work.Height, work.AccentColor, work.Collapsed, work.Closed));
        }

        [Fact]
        public void Thirty_steps_are_kept_and_the_oldest_goes_first()
        {
            // UNDO-011 the limit is 30
            Assert.Equal(30, UndoHistory.Limit);
            var fences = new List<FenceModel> { Fence("Desktop") };
            var history = new UndoHistory();
            for (int i = 1; i <= 31; i++) history.Record($"Step {i}", fences);
            // UNDO-011 30 kept
            Assert.Equal(30, history.Count);
            var undone = new List<string>();
            while (history.Undo(fences, Exists) is { } r) undone.Add(r.Description);
            // UNDO-011 the oldest (Step 1) was forgotten; newest first
            Assert.Equal(Enumerable.Range(2, 30).Reverse().Select(i => $"Step {i}"), undone);
        }

        [Fact]
        public void The_history_is_not_saved_and_is_cleared_when_fences_are_replaced()
        {
            var json = JsonSerializer.Serialize(new AppConfig());
            Assert.False(json.Contains("Undo", StringComparison.OrdinalIgnoreCase), "UNDO-012 config.json holds no undo history");
            Assert.True(typeof(AppConfig).GetProperties().All(p => p.PropertyType != typeof(UndoHistory)), "UNDO-012 not part of the settings");

            var history = new UndoHistory();
            history.Record("Add tab", new List<FenceModel> { Fence("Desktop") });
            history.Clear();
            Assert.True(history.Count == 0 && history.NextDescription == null, "UNDO-012 Clear forgets every step");
        }

        [Fact]
        public void Undo_uses_up_the_step_and_with_none_left_changes_nothing()
        {
            var desktop = Fence("Desktop", "a");
            var fences = new List<FenceModel> { desktop };
            var history = new UndoHistory();
            history.Record("Remove from fence", fences);
            history.Record("Rearrange items", fences);
            desktop.ItemPaths.Add("z");

            // UNDO-020 the latest step first
            Assert.Equal("Rearrange items", history.Undo(fences, Exists)!.Description);
            // UNDO-020 the step is used up
            Assert.Equal(1, history.Count);
            // UNDO-020 the items as recorded
            Assert.Equal(new[] { "a" }, desktop.ItemPaths);
            Assert.NotNull(history.Undo(fences, Exists));
            desktop.ItemPaths.Add("y");
            Assert.True(history.Undo(fences, Exists) == null, "UNDO-020 nothing left: nothing to undo");
            // UNDO-020 and nothing changed
            Assert.Equal(new[] { "a", "y" }, desktop.ItemPaths);
        }

        [Fact]
        public void A_deleted_fence_returns_to_its_place_or_the_end_with_items_and_tabs()
        {
            var a = Fence("A"); var b = Fence("B"); var c = Fence("C", "x", "y");
            c.Tabs = new List<FenceTab> { new() { Name = "One" }, new() { Name = "Two", ItemPaths = { "y" } } };
            var fences = new List<FenceModel> { a, b, c };
            var history = new UndoHistory();
            history.Record("Delete fence “C”", fences);
            fences.Remove(c);
            fences.Remove(b); // the list got shorter since

            var result = history.Undo(fences, Exists)!;

            // UNDO-021 B goes back to index 1, C to index 2
            Assert.Equal(new[] { a, b, c }, fences);
            // UNDO-021 reported as added, so their windows open
            Assert.Equal(new[] { b, c }, result.Added);
            // UNDO-021 with its items
            Assert.Equal(new[] { "x", "y" }, c.ItemPaths);
            // UNDO-021 and its tabs
            Assert.Equal(new[] { "One", "Two" }, c.Tabs.Select(t => t.Name));

            var d = Fence("D"); var e = Fence("E");
            var two = new List<FenceModel> { d, e };
            var h2 = new UndoHistory();
            h2.Record("Delete fence “E”", two);
            two.Clear();
            h2.Undo(two, Exists);
            // UNDO-021 an index past the end lands at the end
            Assert.Equal(new[] { d, e }, two);
        }

        [Fact]
        public void A_fence_made_since_gives_items_back_and_goes_only_if_left_empty()
        {
            var desktop = Fence("Desktop", "a", "b");
            var fences = new List<FenceModel> { desktop };
            var history = new UndoHistory();
            history.Record("Move 2 items to a new fence", fences);

            desktop.ItemPaths.Clear();
            var made = Fence("Fence 1", "a");
            var mixed = Fence("Fence 2", "b", "own");          // also holds an item the step doesn't place
            var empty = Fence("Fence 3");
            var portal = new FenceModel { Name = "Downloads", IsPortal = true, ItemPaths = { "a" } };
            var monitor = new FenceModel { Name = "System", IsMonitor = true };
            fences.AddRange(new[] { made, mixed, empty, portal, monitor });

            var result = history.Undo(fences, Exists)!;

            // UNDO-022 the items go back where the step had them
            Assert.Equal(new[] { "a", "b" }, desktop.ItemPaths);
            // UNDO-022 the fence left empty is removed
            Assert.Equal(new[] { made }, result.Removed);
            // UNDO-022 the others stay
            Assert.Equal(new[] { desktop, mixed, empty, portal, monitor }, fences);
            // UNDO-022 a fence with other items keeps them
            Assert.Equal(new[] { "own" }, mixed.ItemPaths);
            Assert.True(result.Changed.Contains(mixed), "UNDO-022 the fence that gave items back is updated");
            // UNDO-022 portals are left alone
            Assert.Equal(new[] { "a" }, portal.ItemPaths);
        }

        [Fact]
        public void Missing_files_are_skipped_but_special_items_always_stay()
        {
            var work = Fence("Work", "a", "gone", "shell:::{20D04FE0-3AEA-1069-A2D8-08002B30309D}");
            work.Tabs = new List<FenceTab> { new() { Name = "Main" }, new() { Name = "Old", ItemPaths = { "gone" } } };
            var fences = new List<FenceModel> { work };
            var history = new UndoHistory();
            history.Record("Remove from fence", fences);
            work.ItemPaths.Clear();

            history.Undo(fences, p => p != "gone" && !p.StartsWith("shell:"));

            // UNDO-023 the missing file is skipped, This PC is kept although no file stands behind it
            Assert.Equal(new[] { "a", "shell:::{20D04FE0-3AEA-1069-A2D8-08002B30309D}" }, work.ItemPaths);
            Assert.True(work.Tabs.SelectMany(t => t.ItemPaths).All(p => p != "gone"), "UNDO-023 skipped on tabs too");
        }

        [Fact]
        public void Undo_never_brings_files_back_but_a_restored_file_goes_back_to_its_fence()
        {
            var work = Fence("Work", "report.docx", "notes.txt");
            var fences = new List<FenceModel> { work };
            var onDisk = new HashSet<string> { "report.docx", "notes.txt" };
            var history = new UndoHistory();
            history.Record("Remove from fence", fences);
            history.Record("Rearrange items", fences);

            // report.docx goes to the Recycle Bin.
            onDisk.Remove("report.docx");
            work.ItemPaths.Remove("report.docx");
            history.Undo(fences, onDisk.Contains);
            Assert.True(!work.ItemPaths.Contains("report.docx"), "UNDO-008 undo doesn't bring a recycled file back");
            Assert.True(!onDisk.Contains("report.docx"), "UNDO-008 undo doesn't touch files");

            // Restored from the Recycle Bin: the next undo puts it back in its fence.
            onDisk.Add("report.docx");
            history.Undo(fences, onDisk.Contains);
            // UNDO-008 back in its fence once it's back on the desktop
            Assert.Equal(new[] { "report.docx", "notes.txt" }, work.ItemPaths);
        }

        [Fact]
        public void The_tray_says_what_it_will_undo()
        {
            var fences = new List<FenceModel> { Fence("Desktop") };
            var w = Shell(fences);
            // UNDO-032 plain Undo with nothing to undo
            Assert.Equal("Undo", UndoMenuText(w));
            Undoable(w, "Delete fence “Work”", () => { });
            // UNDO-032 Undo: and the step
            Assert.Equal("Undo: Delete fence “Work”", UndoMenuText(w));
        }

        // ---------- helpers ----------

        /// <summary>A MainWindow whose constructor never ran (no desktop, tray or settings file
        /// touched), with the fields undo recording reads.</summary>
        private static MainWindow Shell(List<FenceModel> fences)
        {
            var w = (MainWindow)RuntimeHelpers.GetUninitializedObject(typeof(MainWindow));
            Set(w, "_config", new AppConfig { Fences = fences });
            Set(w, "_undo", new UndoHistory());
            return w;
        }

        private static void Undoable(MainWindow w, string description, Action action) => Call(w, "Undoable", description, action);

        private static string UndoMenuText(MainWindow w) =>
            (string)typeof(MainWindow).GetProperty("UndoMenuText", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(w)!;

        private static FieldInfo Field(string name) =>
            typeof(MainWindow).GetField(name, BindingFlags.NonPublic | BindingFlags.Instance) ?? throw new MissingFieldException(name);

        private static void Set(object o, string name, object? value) => Field(name).SetValue(o, value);
        private static T Get<T>(object o, string name) => (T)Field(name).GetValue(o)!;

        private static object? Call(object o, string name, params object?[] args)
        {
            var m = typeof(MainWindow).GetMethod(name, BindingFlags.NonPublic | BindingFlags.Instance) ?? throw new MissingMethodException(name);
            try { return m.Invoke(o, args); }
            catch (TargetInvocationException e) { ExceptionDispatchInfo.Capture(e.InnerException!).Throw(); throw; }
        }
    }
}
