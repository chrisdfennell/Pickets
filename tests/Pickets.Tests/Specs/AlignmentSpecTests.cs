using System;
using System.Linq;
using System.Reflection;
using System.Runtime.ExceptionServices;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using Pickets;
using Xunit;

namespace Pickets.Tests.Specs.Fences
{
    /// <summary>Alignment of the tiles, checked on a fence that is laid out but never shown: no window, no desktop.</summary>
    public class AlignmentSpecTests
    {
        private static readonly JsonSerializerOptions Json = new() { Converters = { new JsonStringEnumConverter() } };

        private static void OnUiThread(Action test)
        {
            ExceptionDispatchInfo? failed = null;
            var t = new Thread(() =>
            {
                try { test(); }
                catch (Exception ex) { failed = ExceptionDispatchInfo.Capture(ex); }
                finally { FenceWindow.AllFences.Clear(); }
            });
            t.SetApartmentState(ApartmentState.STA);
            t.Start();
            Assert.True(t.Join(TimeSpan.FromSeconds(60)), "The layout didn't finish.");
            failed?.Throw();
        }

        private static FenceWindow Fence(int tiles, FenceModel? model = null)
        {
            var fence = new FenceWindow(model ?? new FenceModel { Name = "Work", Alignment = FenceAlignment.Centered });
            for (int i = 0; i < tiles; i++) fence.ItemsSource.Add(new FenceItem { Path = @"Z:\none\" + i, DisplayName = "Item " + i });
            return fence;
        }

        private static void LayOut(FenceWindow fence, double width, double height = 400)
        {
            var root = (FrameworkElement)fence.Content;
            root.Measure(new Size(width, height));
            root.Arrange(new Rect(0, 0, width, height));
            root.UpdateLayout();
        }

        private static Rect[] Tiles(FenceWindow fence, ItemsControl? from = null) =>
            Enumerable.Range(0, (from ?? fence.Items).Items.Count)
                .Select(i => (FrameworkElement)(from ?? fence.Items).ItemContainerGenerator.ContainerFromIndex(i))
                .Select(c => new Rect(c.TranslatePoint(new Point(0, 0), fence.Scroller), new Size(c.ActualWidth, c.ActualHeight)))
                .ToArray();

        private static void Click(FenceWindow fence, string tag) =>
            fence.AlignmentMenu.Items.OfType<MenuItem>().Single(m => (string)m.Tag == tag)
                .RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));

        private static bool EqualRoom(FenceWindow fence, Rect[] tiles) =>
            Math.Abs(tiles.Min(r => r.Left) - (fence.Scroller.ViewportWidth - tiles.Max(r => r.Right))) < 2; // half of it on each side

        [Fact]
        public void Alignment_is_saved_per_fence_and_old_settings_stay_left()
        {
            Assert.True(JsonSerializer.Deserialize<FenceModel>("{\"Name\":\"Old\",\"IconSize\":\"Large\"}", Json)!.Alignment == FenceAlignment.Left,
                        "STYLE-063 a fence saved before the option existed is Left");
            var saved = JsonSerializer.Serialize(new FenceModel { Alignment = FenceAlignment.Centered }, Json);
            Assert.True(saved.Contains("\"Alignment\":\"Centered\""), "STYLE-063 saved as Alignment");
            Assert.True(JsonSerializer.Deserialize<FenceModel>(saved, Json)!.Alignment == FenceAlignment.Centered, "STYLE-063 read back");
        }

        [Fact]
        public void The_menu_moves_the_tiles_saves_and_ticks_the_choice() => OnUiThread(() =>
        {
            var model = new FenceModel { Name = "Work" };
            var fence = Fence(6, model);
            int saves = 0;
            fence.Changed += (_, _) => saves++;
            LayOut(fence, 860);
            var left = Tiles(fence);
            Assert.True(Math.Abs(left[0].Left) < 0.01, "STYLE-063 Left starts at the left edge");

            Click(fence, "Centered");
            LayOut(fence, 860);
            Assert.True(model.Alignment == FenceAlignment.Centered && saves == 1, "STYLE-063 Centered is saved");
            Assert.True(Tiles(fence)[0].Left > 100 && EqualRoom(fence, Tiles(fence)), "STYLE-064 the choice moves the tiles at once");
            fence.RefreshMenuChecks();
            // STYLE-063 only the choice is ticked
            Assert.Equal(new[] { "Centered" }, fence.AlignmentMenu.Items.OfType<MenuItem>().Where(m => m.IsChecked).Select(m => (string)m.Tag));

            Click(fence, "Left");
            LayOut(fence, 860);
            // STYLE-063 back to where they were
            Assert.Equal(left, Tiles(fence));
        });

        [Theory]
        [InlineData(FenceIconSize.Small)]
        [InlineData(FenceIconSize.Medium)]
        [InlineData(FenceIconSize.Large)]
        public void Centered_only_moves_tiles_sideways_at_every_width(FenceIconSize size) => OnUiThread(() =>
        {
            var model = new FenceModel { Name = "Work", IconSize = size };
            var fence = Fence(7, model);
            var across = typeof(FenceWindow).GetProperty("TilesAcross", BindingFlags.NonPublic | BindingFlags.Instance)!;
            for (double width = 200; width < 900; width += 7.3) // resizing, whole pixels or not
            {
                Click(fence, "Left");
                LayOut(fence, width);
                var left = Tiles(fence);
                Click(fence, "Centered");
                LayOut(fence, width);
                var centered = Tiles(fence);
                Assert.True(EqualRoom(fence, centered), $"STYLE-064 {size}, {width} wide: equal room left and right");
                double shift = centered[0].Left - left[0].Left;
                for (int i = 0; i < left.Length; i++)
                {
                    Assert.True(Math.Abs(centered[i].Left - left[i].Left - shift) < 0.01, $"STYLE-065 {size}, {width} wide: tile {i} keeps its column");
                    Assert.True(Math.Abs(centered[i].Top - left[i].Top) < 0.01, $"STYLE-065 {size}, {width} wide: tile {i} keeps its height");
                }
                // STYLE-065 the arrow keys count the same number of tiles in a row
                Assert.Equal(Math.Min(7, (int)across.GetValue(fence)!), centered.Count(r => r.Top == centered[0].Top));
            }
        });

        [Fact]
        public void Centered_leaves_out_the_scrollbar() => OnUiThread(() =>
        {
            var fence = Fence(20);
            LayOut(fence, 500, 200);
            Assert.True(fence.Scroller.ComputedVerticalScrollBarVisibility == Visibility.Visible, "the fence scrolls");
            Assert.True(EqualRoom(fence, Tiles(fence)), "STYLE-064 centered in the room beside the scrollbar");
        });

        [Fact]
        public void A_monitors_tiles_are_centered_too() => OnUiThread(() =>
        {
            var fence = Fence(0);
            fence.MonitorItems.Visibility = Visibility.Visible;
            fence.MonitorItems.ItemsSource = new[] { "CPU", "Memory", "Clock" };
            LayOut(fence, 800);
            var tiles = Tiles(fence, fence.MonitorItems);
            Assert.True(tiles[0].Left > 100 && EqualRoom(fence, tiles), "STYLE-064 a monitor's tiles");
        });

        [Fact]
        public void A_list_ignores_the_alignment() => OnUiThread(() =>
        {
            var model = new FenceModel { Name = "Work", View = FenceView.List, Alignment = FenceAlignment.Centered };
            var fence = Fence(3, model);
            LayOut(fence, 600);
            Assert.True(Tiles(fence).All(r => Math.Abs(r.Left) < 0.01 && Math.Abs(r.Width - fence.Scroller.ViewportWidth) < 0.01),
                        "STYLE-066 rows span the fence");
            fence.RefreshMenuChecks();
            Assert.False(fence.AlignmentMenu.IsEnabled, "STYLE-066 grayed out in List view");
            model.View = FenceView.Icons;
            fence.RefreshMenuChecks();
            Assert.True(fence.AlignmentMenu.IsEnabled && model.Alignment == FenceAlignment.Centered, "STYLE-066 the choice is kept for Icons view");
        });

        [Fact]
        public void The_room_left_of_a_row_means_before_its_first_tile() => OnUiThread(() =>
        {
            var model = new FenceModel { Name = "Work", Alignment = FenceAlignment.Centered };
            var fence = Fence(7, model);
            LayOut(fence, 92 * 3 + 80); // three across: rows start at 0, 3 and 6
            var tiles = Tiles(fence);
            string? At(double x, double y) => fence.RowStartRightOf(new Point(x, y))?.DisplayName;
            foreach (int row in new[] { 0, 3, 6 })
                Assert.True(At(3, tiles[row].Top + 40) == "Item " + row, $"ITEM-024 left of the row that starts with tile {row}");
            Assert.True(At(tiles[2].Right + 3, tiles[2].Top + 40) == null, "ITEM-024 right of a row: the end");
            Assert.True(At(tiles[6].Right + 3, tiles[6].Top + 40) == null, "ITEM-024 after the last tile: the end");
            Assert.True(At(3, tiles[6].Bottom + 3) == null, "ITEM-024 below the tiles: the end");
            model.Alignment = FenceAlignment.Left;
            Assert.True(At(0, 40) == null, "ITEM-024 only in a centered fence");
        });
    }
}
