using System.Collections.Generic;
using System.Linq;
using Pickets;
using Pickets.Services;
using Xunit;

namespace Pickets.Tests.Specs.Fences
{
    public class TabSpecTests
    {
        private static FenceModel Fence(params string[] items) => new() { Name = "Work", ItemPaths = items.ToList() };

        [Fact]
        public void One_tab_is_no_tabs()
        {
            var m = Fence("a");
            m.Tabs.Add(new FenceTab { Name = "Only" });
            Assert.False(FenceTabs.HasTabs(m), "TAB-001 a single tab doesn't turn tabs on");
            m.Tabs.Add(new FenceTab { Name = "Second" });
            Assert.True(FenceTabs.HasTabs(m), "TAB-001 two tabs do");
        }

        [Fact]
        public void The_first_added_tab_brings_a_Main_tab_with_every_item()
        {
            var m = Fence("a", "b");
            int added = FenceTabs.Add(m, "Games");
            // TAB-003 the first tab is called Main, the new one comes after it
            Assert.Equal(new[] { "Main", "Games" }, m.Tabs.Select(t => t.Name));
            // TAB-002 the new tab is the last one
            Assert.Equal(1, added);
            Assert.True(m.ItemPaths.All(p => FenceTabs.TabOf(m, p) == 0), "TAB-003 Main keeps every existing item");

            // TAB-002 more tabs go at the end
            Assert.Equal(2, FenceTabs.Add(m, "Music"));
            // TAB-002 without another Main
            Assert.Equal(new[] { "Main", "Games", "Music" }, m.Tabs.Select(t => t.Name));
        }

        [Fact]
        public void An_item_shows_on_the_first_later_tab_that_lists_it_ignoring_case()
        {
            var m = Fence(@"C:\D\a.txt", @"C:\D\b.txt");
            FenceTabs.Add(m, "Two");
            FenceTabs.Add(m, "Three");
            m.Tabs[1].ItemPaths.Add(@"c:\d\A.TXT");
            m.Tabs[2].ItemPaths.Add(@"C:\D\a.txt");
            m.Tabs[0].ItemPaths.Add(@"C:\D\b.txt"); // the first tab's own list means nothing
            // TAB-010 listed on tabs 2 and 3 (other case on 2): it shows on tab 2
            Assert.Equal(1, FenceTabs.TabOf(m, @"C:\D\a.txt"));
            // TAB-010 not listed after the first tab: it shows on the first
            Assert.Equal(0, FenceTabs.TabOf(m, @"C:\D\b.txt"));
        }

        [Fact]
        public void Moving_to_a_tab_takes_items_off_every_other_tab()
        {
            var m = Fence("a", "b");
            FenceTabs.Add(m, "Two");
            FenceTabs.Add(m, "Three");
            FenceTabs.MoveTo(m, new[] { "a" }, 1);
            FenceTabs.MoveTo(m, new[] { "A" }, 2);
            // TAB-032 off tab 2 (ignoring case)
            Assert.Empty(m.Tabs[1].ItemPaths);
            // TAB-032 onto tab 3
            Assert.Equal(2, FenceTabs.TabOf(m, "a"));

            FenceTabs.MoveTo(m, new[] { "a" }, 0);
            Assert.True(m.Tabs.All(t => t.ItemPaths.Count == 0), "TAB-032 moving to the first tab only takes items off the others");
            // TAB-032 back on the first tab
            Assert.Equal(0, FenceTabs.TabOf(m, "a"));
        }

        [Fact]
        public void Tidying_keeps_the_shown_tab_in_range_and_turns_tabs_off_below_two()
        {
            var m = Fence("a");
            FenceTabs.Add(m, "Two");
            m.ActiveTab = -3;
            Assert.True(FenceTabs.Normalize(m), "TAB-013 a negative ActiveTab is a change");
            // TAB-013 ActiveTab back in range
            Assert.Equal(0, m.ActiveTab);
            Assert.False(FenceTabs.Normalize(m), "TAB-013 tidy tabs stay as they are");

            m.Tabs.RemoveAt(1);
            m.ActiveTab = 1;
            Assert.True(FenceTabs.Normalize(m), "TAB-013 one tab is tidied away");
            // TAB-013 tabs switch off below two
            Assert.Empty(m.Tabs);
            // TAB-013 ActiveTab back to 0
            Assert.Equal(0, m.ActiveTab);
        }

        [Fact]
        public void Deleting_a_tab_keeps_its_items_and_moves_the_shown_tab_down()
        {
            var m = Fence("a", "b", "c");
            FenceTabs.Add(m, "Two");
            FenceTabs.Add(m, "Three");
            FenceTabs.MoveTo(m, new[] { "b" }, 1);
            FenceTabs.MoveTo(m, new[] { "c" }, 2);

            m.ActiveTab = 2; // showing the tab after the deleted one
            FenceTabs.Remove(m, 1);
            // TAB-042 the shown tab moves down one
            Assert.Equal(1, m.ActiveTab);
            // TAB-042 just that tab goes
            Assert.Equal(new[] { "Main", "Three" }, m.Tabs.Select(t => t.Name));
            // TAB-042 its item is back on the first tab
            Assert.Equal(0, FenceTabs.TabOf(m, "b"));
            // TAB-042 nothing left the fence
            Assert.Equal(new[] { "a", "b", "c" }, m.ItemPaths);
            // TAB-042 the other tab keeps its items
            Assert.Equal(1, FenceTabs.TabOf(m, "c"));

            FenceTabs.Add(m, "Four");
            m.ActiveTab = 1; // showing a tab before the deleted one
            FenceTabs.Remove(m, 2);
            // TAB-042 a tab before the deleted one keeps showing
            Assert.Equal(1, m.ActiveTab);
        }

        [Fact]
        public void Deleting_the_shown_tab_shows_the_one_before_it()
        {
            var m = Fence("a", "b", "c");
            FenceTabs.Add(m, "Two");
            FenceTabs.Add(m, "Three");
            m.ActiveTab = 1;
            FenceTabs.Remove(m, 1);
            // TAB-042 the deleted tab was showing: the one before it shows
            Assert.Equal(0, m.ActiveTab);
        }

        [Fact]
        public void The_first_tab_and_tabs_that_do_not_exist_cannot_be_deleted()
        {
            var m = Fence("a");
            FenceTabs.Add(m, "Two");
            FenceTabs.Remove(m, 0);
            FenceTabs.Remove(m, 5);
            FenceTabs.Remove(m, -1);
            // TAB-041 the first tab can't be deleted
            Assert.Equal(2, m.Tabs.Count);
        }

        [Fact]
        public void Tidying_drops_a_portals_tabs()
        {
            var m = new FenceModel { IsPortal = true, Tabs = new List<FenceTab> { new(), new() }, ActiveTab = 1 };
            Assert.False(FenceTabs.HasTabs(m), "TAB-004 a portal never has tabs");
            FenceTabs.Normalize(m);
            // TAB-004 tidying drops a portal's tabs
            Assert.Empty(m.Tabs);
        }

        [Fact]
        public void Moving_items_to_a_tab_names_the_undo_step()
        {
            // TAB-030 one item
            Assert.Equal("Move 1 item to “Games”", FenceWindow.MoveDescription(1, "“Games”"));
            // TAB-030 several
            Assert.Equal("Move 3 items to “Games”", FenceWindow.MoveDescription(3, "“Games”"));
        }
    }
}
