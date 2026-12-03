using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Input;
using Pickets.Controls;
using Xunit;
using Button = System.Windows.Controls.Button;
using KeyEventArgs = System.Windows.Input.KeyEventArgs;

namespace Pickets.UiTests.Specs
{
    /// <summary>Real fence windows as a screen reader sees them: names, positions, selection,
    /// F6 and the spoken announcements (docs/specs/access.md).</summary>
    public class AccessSpecUiTests
    {
        private static FenceWindow Open(FenceModel model)
        {
            var w = new FenceWindow(model);
            w.Show();
            return w;
        }

        private static FenceModel Fence(string name, double left, double top, params string[] items) =>
            new() { Name = name, Left = left, Top = top, Width = 320, Height = 220, ItemPaths = items.ToList() };

        private static string[] Files(params string[] names)
        {
            var dir = Ui.TempFolder();
            return names.Select(n => { var p = Path.Combine(dir, n); File.WriteAllText(p, "x"); return p; }).ToArray();
        }

        [Fact]
        public void Fences_portals_and_monitors_are_named_for_screen_readers()
        {
            Ui.Run(() =>
            {
                FenceWindow.Options = new AppOptions();
                var fence = Open(Fence("Work", 100, 100));
                var portal = Open(new FenceModel { Name = "Share", IsPortal = true, FolderPath = Ui.TempFolder(), Left = 450, Top = 100, Width = 300, Height = 200 });
                var monitor = Open(new FenceModel
                {
                    Name = "PC",
                    IsMonitor = true,
                    Left = 100,
                    Top = 400,
                    Width = 360,
                    Height = 240,
                    Tiles = new() { new MonitorTileConfig { Kind = MonitorMetrics.Clock }, new MonitorTileConfig { Kind = MonitorMetrics.Clock } }
                });
                Ui.Pump(700);

                // A11Y-001 a fence
                Assert.Equal("Work fence", fence.Title);
                // A11Y-001 a folder portal
                Assert.Equal("Share folder portal", portal.Title);
                // A11Y-001 a system monitor
                Assert.Equal("PC system monitor", monitor.Title);

                var list = UIElementAutomationPeer.CreatePeerForElement(monitor.MonitorItems);
                // A11Y-006 the monitor's tiles are a list named after it
                Assert.Equal((AutomationControlType.List, "PC"), (list.GetAutomationControlType(), list.GetName()));
                Assert.True(Ui.WaitUntil(() => list.GetChildren()?.Count == 2 && list.GetChildren().All(t => t.GetName().Length > 0)), "A11Y-006 two tiles with a reading");
                var tiles = list.GetChildren();
                for (int i = 0; i < 2; i++)
                {
                    var view = (MonitorTileView)monitor.MonitorItems.ItemContainerGenerator.ContainerFromIndex(i);
                    // A11Y-006 each tile is a list item read by its current reading
                    Assert.Equal((AutomationControlType.ListItem, view.Tile!.Spoken), (tiles[i].GetAutomationControlType(), tiles[i].GetName()));
                    // A11Y-006 with what Enter does
                    Assert.Equal("Press Enter to open more details", tiles[i].GetHelpText());
                    // A11Y-006 its position and the count
                    Assert.Equal((i + 1, 2), (tiles[i].GetPositionInSet(), tiles[i].GetSizeOfSet()));
                }
            });
        }

        [Fact]
        public void Tiles_tell_their_details_position_selection_and_take_focus()
        {
            Ui.Run(() =>
            {
                FenceWindow.Options = new AppOptions();
                var fence = Open(Fence("Work", 100, 100, Files("A.txt", "B.txt", "C.txt")));
                Ui.Pump(700);

                var list = UIElementAutomationPeer.CreatePeerForElement(fence.Items);
                var tiles = list.GetChildren();
                // A11Y-002 one list item per tile
                Assert.Equal(new[] { "A.txt", "B.txt", "C.txt" }, tiles.Select(t => t.GetName()));
                for (int i = 0; i < 3; i++)
                {
                    // A11Y-002 the tile's details as help text
                    Assert.Equal(fence.ItemsSource[i].Details, tiles[i].GetHelpText());
                    Assert.False(string.IsNullOrEmpty(tiles[i].GetHelpText()), "A11Y-002 details are given");
                    Assert.True(tiles[i].GetChildren() == null, "A11Y-002 nothing further inside a tile");
                    // A11Y-003 position and count
                    Assert.Equal((i + 1, 3), (tiles[i].GetPositionInSet(), tiles[i].GetSizeOfSet()));
                    Assert.True(tiles[i].IsKeyboardFocusable(), "A11Y-005 a tile takes keyboard focus");
                    var container = (FenceTile)fence.Items.ItemContainerGenerator.ContainerFromIndex(i);
                    Assert.True(container.Focusable && !container.IsTabStop, "A11Y-005 focusable, but not a Tab stop");
                }

                var sel = tiles.Select(t => (ISelectionItemProvider)t.GetPattern(PatternInterface.SelectionItem)).ToList();
                sel[0].Select();
                sel[2].AddToSelection();
                Assert.True(sel[0].IsSelected && !sel[1].IsSelected && sel[2].IsSelected, "A11Y-004 adding to the selection adds just that tile");
                sel[0].RemoveFromSelection();
                Assert.True(!sel[0].IsSelected && sel[2].IsSelected, "A11Y-004 removing from the selection removes just that tile");
                Assert.True(!fence.ItemsSource[0].IsSelected && fence.ItemsSource[2].IsSelected, "A11Y-004 the fence's selection follows");
                sel[1].Select();
                Assert.True(!sel[0].IsSelected && sel[1].IsSelected && !sel[2].IsSelected, "A11Y-004 selecting selects only that tile");
            });
        }

        [Fact]
        public void F6_moves_left_to_right_then_top_down_and_wraps()
        {
            Ui.Run(() =>
            {
                FenceWindow.Options = new AppOptions();
                var f = Files("1.txt", "2.txt", "3.txt");
                var a = Open(Fence("A", 100, 100, f[0]));
                var b = Open(Fence("B", 700, 100, f[1]));
                var c = Open(Fence("C", 100, 450, f[2]));   // same left as A, lower: after A
                Ui.Pump(700);

                Press(a, Key.F6);
                Assert.True(FocusedTileIn(c), "A11Y-010 F6 goes from A to C (same column, lower)");
                Assert.True(FocusedTileIn(c, out var tile) && ReferenceEquals(tile!.Item, c.ItemsSource[0]), "A11Y-010 on its current tile");
                FocusNext(c, 1);
                Assert.True(FocusedTileIn(b), "A11Y-010 then B, further right");
                ClearFocus(a, b, c);
                FocusNext(b, 1);
                Assert.True(FocusedTileIn(a), "A11Y-010 and round again to A");
                ClearFocus(a, b, c);
                FocusNext(a, -1);
                Assert.True(FocusedTileIn(b), "A11Y-010 Shift+F6 goes back, wrapping to the last");
            });
        }

        [Fact]
        public void F6_with_one_fence_shown_does_nothing()
        {
            Ui.Run(() =>
            {
                FenceWindow.Options = new AppOptions();
                var f = Files("1.txt", "2.txt");
                var a = Open(Fence("A", 100, 100, f[0]));
                var hidden = Open(Fence("B", 700, 100, f[1]));
                Ui.Pump(500);
                hidden.Hide();
                ClearFocus(a, hidden);

                FocusNext(a, 1);
                Assert.False(FocusedTileIn(a) || FocusedTileIn(hidden), "A11Y-011 nothing moves with one fence shown");
            });
        }

        [Fact]
        public void Rolling_up_switching_tabs_and_announcing_go_through_a_hidden_live_region()
        {
            Ui.Run(() =>
            {
                FenceWindow.Options = new AppOptions();
                var f = Files("A.txt", "B.txt", "C.txt");
                var model = Fence("Work", 100, 100, f);
                model.Tabs = new() { new FenceTab { Name = "Main" }, new FenceTab { Name = "Docs", ItemPaths = { f[2] } } };
                var fence = Open(model);
                Ui.Pump(700);

                var live = fence.Announcer;
                Assert.True(AutomationProperties.GetLiveSetting(live) == AutomationLiveSetting.Polite, "A11Y-020 a polite live region");
                Assert.True(live.Opacity == 0 && !live.IsHitTestVisible, "A11Y-020 never seen and never clicked");
                fence.Announce("Hello");
                // A11Y-020 an announcement is put in the live region
                Assert.Equal("Hello", live.Text);

                typeof(FenceWindow).GetMethod("SwitchTab", BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(fence, new object[] { 1 });
                // A11Y-022 tab name, place, count of items
                Assert.Equal("Tab Docs, 2 of 2, 1 item", live.Text);
                typeof(FenceWindow).GetMethod("SwitchTab", BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(fence, new object[] { 0 });
                // A11Y-022 several items
                Assert.Equal("Tab Main, 1 of 2, 2 items", live.Text);

                fence.ToggleCollapsed();
                Ui.Pump(400);
                // A11Y-021 rolled up, with how many items it holds
                Assert.Equal("Rolled up, 3 items", live.Text);
                fence.ToggleCollapsed();
                Ui.Pump(400);
                // A11Y-021 opened again
                Assert.Equal("Opened", live.Text);
            });
        }

        [Fact]
        public void A_fences_title_bar_buttons_have_names()
        {
            Ui.Run(() =>
            {
                FenceWindow.Options = new AppOptions();
                var fence = Open(Fence("Work", 100, 100));
                var portal = Open(new FenceModel { Name = "Share", IsPortal = true, FolderPath = Ui.TempFolder(), Left = 500, Top = 100, Width = 300, Height = 200 });
                Ui.Pump(500);

                string NameOf(Window w, string glyph) =>
                    AutomationProperties.GetName(AppSpecUi.LogicalTree(w).OfType<Button>().First(b => b.Content as string == glyph));
                // A11Y-033 the fence menu
                Assert.Equal("Fence menu", NameOf(fence, "✎"));
                // A11Y-033 roll up
                Assert.Equal("Roll up or open", NameOf(fence, "–"));
                // A11Y-033 close
                Assert.Equal("Close fence", NameOf(fence, "✕"));
                // A11Y-033 a portal's back button
                Assert.Equal("Back", NameOf(portal, "‹"));
            });
        }

        // ---------- helpers ----------

        private static void Press(FenceWindow w, Key key) =>
            w.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice, PresentationSource.FromVisual(w), 0, key) { RoutedEvent = Keyboard.PreviewKeyDownEvent });

        private static void FocusNext(FenceWindow w, int direction) =>
            typeof(FenceWindow).GetMethod("FocusNextFence", BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(w, new object[] { direction });

        private static bool FocusedTileIn(FenceWindow w) => FocusedTileIn(w, out _);

        private static bool FocusedTileIn(FenceWindow w, out FenceTile? tile)
        {
            tile = FocusManager.GetFocusedElement(w) as FenceTile;
            return tile != null;
        }

        private static void ClearFocus(params FenceWindow[] windows)
        {
            foreach (var w in windows) FocusManager.SetFocusedElement(w, null);
        }
    }

    public class SettingSwitchSpecUiTests
    {
        [Fact]
        public void A_switch_toggled_by_a_screen_reader_acts_as_if_clicked()
        {
            Ui.Run(() =>
            {
                var sw = new SettingSwitch();
                int clicks = 0;
                sw.Click += (_, __) => clicks++;
                var window = new Window { Content = sw, Width = 200, Height = 100, ShowActivated = false };
                window.Show();
                try
                {
                    var peer = UIElementAutomationPeer.CreatePeerForElement(sw);
                    var toggle = (IToggleProvider)peer.GetPattern(PatternInterface.Toggle);
                    toggle.Toggle();
                    Assert.True(sw.IsChecked == true, "A11Y-035 toggling through UI Automation flips the switch");
                    Assert.True(clicks == 1, $"A11Y-035 and runs its click handler, as a click does ({clicks})");

                    sw.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, sw));
                    Assert.True(clicks == 2, "A11Y-035 a click still runs the handler once");

                    sw.IsEnabled = false;
                    Assert.Throws<ElementNotEnabledException>(() => toggle.Toggle()); // A11Y-035 a disabled switch can't be toggled
                    Assert.True(clicks == 2 && sw.IsChecked == true, "A11Y-035 nothing happened while disabled");
                }
                finally { window.Close(); }
            });
        }
    }
}
