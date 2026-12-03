using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using Pickets.Services;
using Xunit;

using Button = System.Windows.Controls.Button;

namespace Pickets.UiTests.Specs.Fences
{
    public class TabSpecUiTests
    {
        private static FenceWindow Open(FenceModel m) => SpecUi.Open(m);
        private static void Settle() => SpecUi.Settle();

        /// <summary>A fence with items a, b, c and tabs Main, Two (b) and Three (c).</summary>
        private static (FenceWindow Fence, FenceModel Model, List<string> Items) Tabbed(double left = 100)
        {
            var items = SpecUi.Files(3);
            var model = SpecUi.Fence("Work", left, 100, 360, 260);
            model.ItemPaths.AddRange(items);
            model.Tabs.Add(new FenceTab { Name = "Main" });
            model.Tabs.Add(new FenceTab { Name = "Two", ItemPaths = { items[1] } });
            model.Tabs.Add(new FenceTab { Name = "Three", ItemPaths = { items[2] } });
            var fence = Open(model);
            Settle();
            return (fence, model, items);
        }

        private static string[] Shown(FenceWindow f) => f.ItemsSource.Select(i => i.Path).ToArray();
        private static Border Header(FenceWindow f, int i) => (Border)f.TabHeaders.Children[i];

        [Fact]
        public void Add_tab_asks_for_a_name_and_shows_the_new_tab()
        {
            Ui.Run(() =>
            {
                FenceWindow.Options = new AppOptions();
                var model = SpecUi.Fence("Work", 100, 100, 360, 260);
                var fence = Open(model);
                fence.AddItems(SpecUi.Files(2));
                Settle();
                int saves = 0;
                fence.Changed += (_, __) => saves++;
                Assert.False(fence.TabStrip.IsVisible, "TAB-001 no tabs, no tab strip");

                using (var a = new Answers(Answers.Type("  Games ")))
                {
                    SpecUi.Click(fence.MiAddTab);
                    // TAB-002 the prompt is filled in with “Tab 2”
                    Assert.Equal(("Add Tab", "Tab 2"), a.Seen.Single());
                }
                // TAB-002 the trimmed name is the new last tab, after Main (TAB-003)
                Assert.Equal(new[] { "Main", "Games" }, model.Tabs.Select(t => t.Name));
                // TAB-002 the new tab is shown
                Assert.Equal(1, model.ActiveTab);
                Assert.True(saves >= 1, "TAB-002 saved");
                Assert.True(fence.TabStrip.IsVisible, "TAB-001 two tabs: the tab strip shows");
                Assert.True(fence.ItemsSource.Count == 0, "TAB-003 the existing items stayed on Main");

                var plus = fence.TabStrip.Children.OfType<Button>().Single();
                foreach (var answer in new[] { Answers.Type("   "), Answers.Cancel })
                {
                    using var a = new Answers(answer);
                    plus.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent, plus));
                    // TAB-002 the + button asks too, filled in with “Tab 3”
                    Assert.Equal(("Add Tab", "Tab 3"), a.Seen.Single());
                }
                // TAB-002 an empty name or Cancel adds nothing
                Assert.Equal(2, model.Tabs.Count);
            });
        }

        [Fact]
        public void Portals_have_no_tabs_and_no_Add_tab()
        {
            Ui.Run(() =>
            {
                FenceWindow.Options = new AppOptions();
                var dir = Ui.TempFolder();
                var model = SpecUi.Fence("Folder", 100, 100, 360, 260);
                model.IsPortal = true;
                model.FolderPath = dir;
                model.Tabs.Add(new FenceTab { Name = "Main" });
                model.Tabs.Add(new FenceTab { Name = "Two" });
                var portal = Open(model);
                var normal = Open(SpecUi.Fence("Work", 500, 100, 360, 260));
                Settle();

                // TAB-004 a portal's tabs don't show
                Assert.Equal(0, portal.TabCount);
                Assert.False(portal.TabStrip.IsVisible, "TAB-004 no tab strip on a portal");
                SpecUi.RefreshMenu(portal);
                SpecUi.RefreshMenu(normal);
                Assert.True(portal.MiAddTab.Visibility == Visibility.Collapsed, "TAB-004 no Add tab… for a portal");
                Assert.True(normal.MiAddTab.Visibility == Visibility.Visible, "TAB-004 a fence has Add tab…");

                using var a = new Answers(Answers.Type("Games"));
                SpecUi.Click(portal.MiAddTab);
                Ui.Pump(200);
                Assert.True(a.Seen.Count == 0, "TAB-004 Add tab does nothing on a portal");
                // TAB-004 nothing added
                Assert.Equal(new[] { "Main", "Two" }, model.Tabs.Select(t => t.Name));
            });
        }

        [Fact]
        public void Only_the_shown_tabs_items_appear_and_new_items_land_there()
        {
            Ui.Run(() =>
            {
                FenceWindow.Options = new AppOptions();
                var (fence, model, items) = Tabbed();
                // TAB-011 the first tab shows what no other tab lists
                Assert.Equal(new[] { items[0] }, Shown(fence));

                int saves = 0;
                fence.Changed += (_, __) => saves++;
                Header(fence, 1).RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, 0, MouseButton.Left) { RoutedEvent = UIElement.MouseLeftButtonUpEvent });
                // TAB-020 clicking a tab shows it
                Assert.Equal(1, model.ActiveTab);
                Assert.True(saves >= 1, "TAB-020 the shown tab is saved");
                // TAB-011 only that tab's items
                Assert.Equal(new[] { items[1] }, Shown(fence));
                // TAB-020 the shown tab's name is semi-bold
                Assert.Equal(FontWeights.SemiBold, ((TextBlock)Header(fence, 1).Child).FontWeight);
                // TAB-020 the others' aren't
                Assert.Equal(FontWeights.Normal, ((TextBlock)Header(fence, 0).Child).FontWeight);

                var extra = SpecUi.Files(1, "Extra")[0];
                fence.AddItems(new[] { extra });
                // TAB-012 a new item lands on the shown tab
                Assert.Equal(1, FenceTabs.TabOf(model, extra));
                // TAB-012 and shows there
                Assert.Contains(extra, Shown(fence));
            });
        }

        [Fact]
        public void Tabs_are_tidied_when_a_fence_opens()
        {
            Ui.Run(() =>
            {
                FenceWindow.Options = new AppOptions();
                var items = SpecUi.Files(2);
                var model = SpecUi.Fence("Work", 100, 100, 360, 260);
                model.ItemPaths.AddRange(items);
                model.Tabs.Add(new FenceTab { Name = "Main" });
                model.Tabs.Add(new FenceTab { Name = "Two", ItemPaths = { items[0], @"C:\gone.txt", items[0] } });
                model.ActiveTab = 7;
                Open(model);
                Settle();
                // TAB-013 unknown and second listings dropped
                Assert.Equal(new[] { items[0] }, model.Tabs[1].ItemPaths);
                // TAB-013 ActiveTab in range
                Assert.Equal(1, model.ActiveTab);
            });
        }

        [Fact]
        public void A_renamed_item_keeps_its_tab_and_a_removed_one_leaves_it()
        {
            Ui.Run(() =>
            {
                FenceWindow.Options = new AppOptions();
                var (fence, model, items) = Tabbed();
                var renamed = items[1] + ".renamed";
                Assert.True(fence.ReplaceItemPath(items[1], renamed));
                // TAB-014 the renamed item stays on its tab
                Assert.Equal(1, FenceTabs.TabOf(model, renamed));
                Assert.True(fence.RemoveItemPath(renamed));
                // TAB-014 a removed item leaves its tab
                Assert.Empty(model.Tabs[1].ItemPaths);
            });
        }

        [Fact]
        public void Ctrl_Tab_steps_through_the_tabs_and_wraps_around()
        {
            Ui.Run(() =>
            {
                FenceWindow.Options = new AppOptions();
                var (fence, model, _) = Tabbed();
                using (SpecUi.Hold(SpecUi.VK_CONTROL))
                {
                    SpecUi.Key(fence, Key.Tab);
                    // TAB-021 Ctrl+Tab: the next tab
                    Assert.Equal(1, model.ActiveTab);
                    SpecUi.Key(fence, Key.Tab);
                    SpecUi.Key(fence, Key.Tab);
                    // TAB-021 past the last, back to the first
                    Assert.Equal(0, model.ActiveTab);
                }
                using (SpecUi.Hold(SpecUi.VK_CONTROL, SpecUi.VK_SHIFT))
                {
                    SpecUi.Key(fence, Key.Tab);
                    // TAB-021 Ctrl+Shift+Tab from the first: the last tab
                    Assert.Equal(2, model.ActiveTab);
                    SpecUi.Key(fence, Key.Tab);
                    // TAB-021 Ctrl+Shift+Tab: the previous tab
                    Assert.Equal(1, model.ActiveTab);
                }
            });
        }

        [Fact]
        public void The_tab_strip_hides_while_rolled_up()
        {
            Ui.Run(() =>
            {
                FenceWindow.Options = new AppOptions();
                var (fence, _, _) = Tabbed();
                Assert.True(fence.TabStrip.IsVisible, "TAB-022 the tab strip shows");
                fence.ToggleCollapsed();
                Settle();
                Assert.False(fence.TabStrip.IsVisible, "TAB-022 hidden while rolled up");
                fence.ToggleCollapsed();
                Settle();
                Assert.True(fence.TabStrip.IsVisible, "TAB-022 back once open");
            });
        }

        private static void DropOnTab(FenceWindow target, int tab, FenceWindow source, params string[] paths)
        {
            var dragSource = typeof(FenceWindow).GetField("_dragSource", BindingFlags.NonPublic | BindingFlags.Static)!;
            dragSource.SetValue(null, source);
            try
            {
                var header = Header(target, tab);
                var data = new DataObject("Pickets.ItemPaths", paths);
                var ctor = typeof(DragEventArgs).GetConstructors(BindingFlags.NonPublic | BindingFlags.Instance)
                    .Single(c => c.GetParameters().Length == 5);
                var args = (DragEventArgs)ctor.Invoke(new object[] { data, DragDropKeyStates.None, DragDropEffects.Move, header, new Point(2, 2) });
                args.RoutedEvent = DragDrop.DropEvent;
                header.RaiseEvent(args);
            }
            finally { dragSource.SetValue(null, null); }
        }

        [Fact]
        public void Tiles_dropped_on_a_tab_move_to_it()
        {
            Ui.Run(() =>
            {
                FenceWindow.Options = new AppOptions();
                var steps = new List<string>();
                FenceWindow.RequestUndoable = (description, action) => { steps.Add(description); action(); };
                try
                {
                    var (fence, model, items) = Tabbed();
                    DropOnTab(fence, 2, fence, items[0]);
                    // TAB-030 the tile moved to that tab
                    Assert.Equal(2, FenceTabs.TabOf(model, items[0]));
                    // TAB-030 the undo step's name
                    Assert.Equal("Move 1 item to “Three”", steps.Last());

                    var other = Open(SpecUi.Fence("Other", 500, 100, 360, 260));
                    var theirs = SpecUi.Files(2, "Theirs");
                    other.AddItems(theirs);
                    Settle();
                    DropOnTab(fence, 1, other, theirs.ToArray());
                    Assert.True(theirs.All(fence.OwnsPath), "TAB-030 tiles from another fence move into this fence");
                    Assert.True(theirs.All(p => FenceTabs.TabOf(model, p) == 1), "TAB-030 onto that tab");
                    // TAB-030 several items
                    Assert.Equal("Move 2 items to “Two”", steps.Last());
                }
                finally { FenceWindow.RequestUndoable = null; }
            });
        }

        [Fact]
        public void Move_to_fence_onto_a_tab()
        {
            Ui.Run(() =>
            {
                FenceWindow.Options = new AppOptions();
                var steps = new List<string>();
                FenceWindow.RequestUndoable = (description, action) => { steps.Add(description); action(); };
                try
                {
                    var (fence, model, _) = Tabbed();
                    var moving = SpecUi.Files(1, "Moving");
                    fence.TakeItems(moving, 2);
                    Assert.True(fence.OwnsPath(moving[0]), "TAB-031 moved into the fence");
                    // TAB-031 onto that tab
                    Assert.Equal(2, FenceTabs.TabOf(model, moving[0]));
                    // TAB-031 named after the tab
                    Assert.Equal("Move 1 item to “Three”", steps.Last());
                }
                finally { FenceWindow.RequestUndoable = null; }
            });
        }

        [Fact]
        public void A_tab_can_be_renamed_and_every_tab_but_the_first_deleted()
        {
            Ui.Run(() =>
            {
                FenceWindow.Options = new AppOptions();
                var (fence, model, _) = Tabbed();
                string[] Menu(int i) => Header(fence, i).ContextMenu!.Items.OfType<MenuItem>().Select(m => (string)m.Header).ToArray();
                // TAB-041 the first tab can only be renamed
                Assert.Equal(new[] { "Rename tab…" }, Menu(0));
                // TAB-040 / TAB-041 the other tabs can be renamed and deleted
                Assert.Equal(new[] { "Rename tab…", "Delete tab (items move to the first tab)" }, Menu(1));

                MenuItem Entry(int i, int n) => Header(fence, i).ContextMenu!.Items.OfType<MenuItem>().ElementAt(n);
                using (var a = new Answers(Answers.Type(" Fun ")))
                {
                    SpecUi.Click(Entry(1, 0));
                    // TAB-040 filled in with the tab's name
                    Assert.Equal(("Rename Tab", "Two"), a.Seen.Single());
                }
                // TAB-040 the trimmed name
                Assert.Equal("Fun", model.Tabs[1].Name);
                foreach (var answer in new[] { Answers.Type("  "), Answers.Cancel })
                {
                    using var a = new Answers(answer);
                    SpecUi.Click(Entry(1, 0));
                }
                // TAB-040 an empty name or Cancel changes nothing
                Assert.Equal("Fun", model.Tabs[1].Name);
            });
        }
    }
}
