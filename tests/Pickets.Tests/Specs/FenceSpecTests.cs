using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Xml.Linq;
using Pickets;
using Pickets.Services;
using Xunit;

namespace Pickets.Tests.Specs.Fences
{
    /// <summary>The shipped XAML, read as data: menus, their tags and the window's chrome.</summary>
    internal static class ShippedXaml
    {
        public static readonly XNamespace Wpf = "http://schemas.microsoft.com/winfx/2006/xaml/presentation";
        public static readonly XNamespace X = "http://schemas.microsoft.com/winfx/2006/xaml";

        public static string RepoRoot()
        {
            var dir = new DirectoryInfo(AppContext.BaseDirectory);
            while (dir != null && !File.Exists(Path.Combine(dir.FullName, "Pickets.sln"))) dir = dir.Parent;
            return dir?.FullName ?? throw new FileNotFoundException("Couldn't find the repository root.");
        }

        public static XDocument Load(string relative)
        {
            var doc = XDocument.Load(Path.Combine(RepoRoot(), relative));
            // Inspect the shipped English captions, whether literal or supplied by Tr.
            const string prefix = "{controls:Tr ";
            foreach (var attr in doc.Descendants().Attributes())
                if (attr.Value.StartsWith(prefix, StringComparison.Ordinal) && attr.Value.EndsWith('}'))
                    attr.Value = Loc.Get(attr.Value[prefix.Length..^1], System.Globalization.CultureInfo.InvariantCulture);
            return doc;
        }

        public static XDocument FenceWindow() => Load(Path.Combine("Pickets", "FenceWindow.xaml"));

        /// <summary>The element called <paramref name="name"/> (x:Name).</summary>
        public static XElement Named(XDocument doc, string name) =>
            doc.Descendants().Single(e => (string?)e.Attribute(X + "Name") == name);

        /// <summary>The menu items directly under a menu: (Header, Tag, Click).</summary>
        public static List<(string Header, string? Tag, string? Click)> Items(XElement menu) =>
            menu.Elements(Wpf + "MenuItem")
                .Select(m => ((string)m.Attribute("Header")!, (string?)m.Attribute("Tag"), (string?)m.Attribute("Click")))
                .ToList();
    }

    public class FenceSpecTests
    {
        private static FenceSnapper.RECT R(int l, int t, int r, int b) => new() { Left = l, Top = t, Right = r, Bottom = b };

        [Fact]
        public void A_new_fence_starts_open_unlocked_and_empty()
        {
            var m = new FenceModel();
            // FENCE-001 named Fence
            Assert.Equal("Fence", m.Name);
            // FENCE-001 400 wide
            Assert.Equal(400, m.Width);
            // FENCE-001 240 high
            Assert.Equal(240, m.Height);
            Assert.False(m.Collapsed, "FENCE-001 a new fence is open");
            Assert.False(m.Closed, "FENCE-001 a new fence isn't closed");
            Assert.False(m.Locked, "FENCE-001 a new fence isn't locked");
            Assert.False(m.AutoHeight, "FENCE-001 Keep fitted to contents starts off");
            // FENCE-001 no items
            Assert.Empty(m.ItemPaths);
            // FENCE-001 no tabs
            Assert.Empty(m.Tabs);
        }

        [Fact]
        public void Snapping_and_stack_options_have_their_defaults()
        {
            var o = new AppOptions();
            Assert.True(o.SnapToEdges, "FENCE-040 snapping to edges is on by default");
            Assert.False(o.SnapToGrid, "FENCE-044 snapping to the grid is off by default");
            Assert.True(o.ExpandCollapsedOnHover, "FENCE-063 Open rolled-up fences on hover is on by default");
            Assert.True(o.MoveStacksTogether, "FENCE-091 Keep stacked fences together is on by default");
            Assert.False(o.DragStacksTogether, "FENCE-092 Drag the whole stack is off by default");
            Assert.False(o.StackOneOpen, "FENCE-093 One open fence per stack is off by default");
        }

        [Fact]
        public void Of_several_lines_within_reach_the_closest_wins()
        {
            var r = R(104, 0, 304, 100); // left edge 4 px from 100 and from 108, 1 px from 105
            Assert.True(FenceSnapper.SnapToLines(ref r, 0, new List<int> { 100, 105, 108 }, new List<int>(), 10, 0));
            // FENCE-047 the closest line (105) wins
            Assert.Equal(105, r.Left);

            r = R(200, 0, 400, 100); // nothing within 10 px
            Assert.False(FenceSnapper.SnapToLines(ref r, 0, new List<int> { 189, 411 }, new List<int>(), 10, 0),
                         "FENCE-040 lines more than 10 px away don't pull");
            r = R(200, 0, 400, 100);
            Assert.True(FenceSnapper.SnapToLines(ref r, 0, new List<int> { 190 }, new List<int>(), 10, 0),
                        "FENCE-040 a line exactly 10 px away pulls");
        }

        [Fact]
        public void A_move_takes_the_smaller_shift_and_the_left_or_top_edge_wins_a_tie()
        {
            // Left edge 6 px from 0, right edge 3 px from 509: the right edge's smaller shift wins.
            var r = R(6, 0, 506, 100);
            Assert.True(FenceSnapper.SnapToLines(ref r, 0, new List<int> { 0, 509 }, new List<int>(), 10, 0));
            // FENCE-042 shifted by +3 (the right edge's shift), size kept
            Assert.Equal(R(9, 0, 509, 100), r);

            // A tie: 4 px each way. The left edge wins.
            r = R(4, 0, 504, 100);
            Assert.True(FenceSnapper.SnapToLines(ref r, 0, new List<int> { 0, 508 }, new List<int>(), 10, 0));
            // FENCE-042 on a tie the left edge wins
            Assert.Equal(R(0, 0, 500, 100), r);

            // Vertically the same: the top edge wins a tie.
            r = R(0, 104, 100, 204);
            Assert.True(FenceSnapper.SnapToLines(ref r, 0, new List<int>(), new List<int> { 100, 208 }, 10, 0));
            // FENCE-042 on a tie the top edge wins
            Assert.Equal(R(0, 100, 100, 200), r);
        }

        [Theory]
        [InlineData(1, true, false, false, false)]  // left
        [InlineData(2, false, true, false, false)]  // right
        [InlineData(3, false, false, true, false)]  // top
        [InlineData(4, true, false, true, false)]   // top-left
        [InlineData(5, false, true, true, false)]   // top-right
        [InlineData(6, false, false, false, true)]  // bottom
        [InlineData(7, true, false, false, true)]   // bottom-left
        [InlineData(8, false, true, false, true)]   // bottom-right
        public void A_resize_moves_only_the_dragged_edges(int edge, bool left, bool right, bool top, bool bottom)
        {
            // Every edge is 5 px from a line; only the dragged ones may move onto it.
            var r = R(105, 105, 395, 395);
            FenceSnapper.SnapToLines(ref r, edge, new List<int> { 100, 400 }, new List<int> { 100, 400 }, 10, 0);
            // FENCE-043 left edge
            Assert.Equal(left ? 100 : 105, r.Left);
            // FENCE-043 right edge
            Assert.Equal(right ? 400 : 395, r.Right);
            // FENCE-043 top edge
            Assert.Equal(top ? 100 : 105, r.Top);
            // FENCE-043 bottom edge
            Assert.Equal(bottom ? 400 : 395, r.Bottom);
        }

        [Fact]
        public void The_grid_only_wins_when_it_is_closer_than_every_line_and_within_reach()
        {
            // Left edge at 43: the 40 grid line is 3 px away, a snap line at 44 is 1 px away. The line wins.
            var r = R(43, 0, 243, 100);
            FenceSnapper.SnapToLines(ref r, 1, new List<int> { 44 }, new List<int>(), 10, 20);
            // FENCE-044 a closer snap line beats the grid
            Assert.Equal(44, r.Left);

            // With the line 5 px away instead, the grid (3 px) wins.
            r = R(43, 0, 243, 100);
            FenceSnapper.SnapToLines(ref r, 1, new List<int> { 48 }, new List<int>(), 10, 20);
            // FENCE-044 the grid wins when it's closer
            Assert.Equal(40, r.Left);

            // Edge at 57: the nearest grid line (60) is 3 px away; with a 0 px reach it doesn't pull.
            r = R(57, 0, 257, 100);
            Assert.False(FenceSnapper.SnapToLines(ref r, 1, new List<int>(), new List<int>(), 0, 20),
                         "FENCE-044 the grid only pulls within reach");
            r = R(57, 0, 257, 100);
            Assert.False(FenceSnapper.SnapToLines(ref r, 1, new List<int>(), new List<int>(), 10, 0),
                         "FENCE-044 no grid when it's off");
        }

        [Fact]
        public void With_both_kinds_of_snapping_off_nothing_snaps()
        {
            var r = R(1, 1, 201, 201);
            var before = r;
            Assert.False(FenceSnapper.Snap(ref r, 0, Array.Empty<IntPtr>(), toEdges: false, toGrid: false),
                         "FENCE-045 both off: nothing snaps");
            // FENCE-045 the rect is unchanged
            Assert.Equal(before, r);
        }

        [Theory]
        [InlineData(297.5, false)] // 2 px overlap is fine, more isn't
        [InlineData(298, true)]
        [InlineData(310, true)]    // the 8 px gap plus 2 px
        [InlineData(310.5, false)]
        public void A_stack_allows_two_px_of_overlap_up_to_the_gap_plus_two(double lowerTop, bool stacked)
        {
            var upper = new Rect(100, 100, 300, 200); // bottom at 300
            var lower = new Rect(100, lowerTop, 300, 100);
            Assert.True(FenceStacks.Touches(upper, lower, 8) == stacked,
                        $"FENCE-090 a fence at {lowerTop} under one ending at 300 is {(stacked ? "" : "not ")}stacked");
        }

        [Fact]
        public void Fences_in_a_stack_must_overlap_sideways()
        {
            var upper = new Rect(100, 100, 300, 200); // 100 … 400
            Assert.False(FenceStacks.Touches(upper, new Rect(400, 300, 300, 100), 8), "FENCE-090 starting where the other ends isn't a stack");
            Assert.True(FenceStacks.Touches(upper, new Rect(399, 300, 300, 100), 8), "FENCE-090 one pixel of overlap sideways is a stack");
            Assert.False(FenceStacks.Touches(upper, new Rect(-200, 300, 300, 100), 8), "FENCE-090 ending where the other starts isn't a stack");
        }

        [Fact]
        public void The_fence_menu_holds_the_fence_entries()
        {
            var doc = ShippedXaml.FenceWindow();
            var menu = ShippedXaml.Named(doc, "FenceMenu");
            var headers = menu.Elements(ShippedXaml.Wpf + "MenuItem").Select(m => (string)m.Attribute("Header")!).ToList();
            foreach (var entry in new[] { "Rename…", "Add tab…", "Lock position and size", "Fit to contents", "Keep fitted to contents",
                                          "View", "Icon size", "Alignment", "Color", "Title size", "Background", "Transparency",
                                          "Delete Fence…", "Close Fence" })
                Assert.True(headers.Contains(entry), $"FENCE-020 the fence menu has “{entry}”");
            // FENCE-020 it's the title bar's right-click menu
            Assert.Equal("Grid.ContextMenu", menu.Parent!.Name.LocalName);
            Assert.True(menu.Parent!.Parent!.Attribute("MouseLeftButtonDown")?.Value == "TitleBar_MouseLeftButtonDown",
                        "FENCE-020 the menu belongs to the title bar");
            var edit = doc.Descendants(ShippedXaml.Wpf + "Button").Single(b => (string?)b.Attribute("Content") == "✎");
            Assert.True((string?)edit.Attribute("Click") == "Edit_Click", "FENCE-020 the ✎ button opens the fence menu");
        }

        [Fact]
        public void Fences_have_six_px_resize_grips_and_no_taskbar_button()
        {
            var doc = ShippedXaml.FenceWindow();
            var chrome = doc.Descendants().Single(e => e.Name.LocalName == "WindowChrome");
            // FENCE-031 6 px resize grips
            Assert.Equal("6", (string?)chrome.Attribute("ResizeBorderThickness"));
            Assert.True((string?)doc.Root!.Attribute("ShowInTaskbar") == "False", "FENCE-035 fences have no taskbar button");
        }
    }
}
