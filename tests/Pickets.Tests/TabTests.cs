using System.Collections.Generic;
using System.Linq;
using Pickets;
using Pickets.Services;
using Xunit;

namespace Pickets.Tests
{
    public class TabTests
    {
        private static FenceModel Fence(params string[] items) => new() { Name = "Work", ItemPaths = items.ToList() };

        [Fact]
        public void Without_tabs_everything_is_on_tab_zero()
        {
            var m = Fence("a", "b");
            Assert.False(FenceTabs.HasTabs(m), "TAB-001 no tabs");
            // TAB-010 without tabs everything is on the first
            Assert.Equal(0, FenceTabs.TabOf(m, "a"));
        }

        [Fact]
        public void Adding_a_tab_turns_tabs_on_and_keeps_existing_items_on_the_first()
        {
            var m = Fence("a", "b");
            int tab = FenceTabs.Add(m, "Games");

            // TAB-002 the new tab comes last
            Assert.Equal(1, tab);
            Assert.True(FenceTabs.HasTabs(m), "TAB-001 two tabs: tabs on");
            // TAB-003 a Main tab first
            Assert.Equal(new[] { "Main", "Games" }, m.Tabs.Select(t => t.Name));
            // TAB-003 existing items stay on Main
            Assert.Equal(0, FenceTabs.TabOf(m, "a"));
        }

        [Fact]
        public void Moving_items_between_tabs()
        {
            var m = Fence("a", "b", "c");
            FenceTabs.Add(m, "Two");
            FenceTabs.Add(m, "Three");

            FenceTabs.MoveTo(m, new[] { "a", "b" }, 2);
            // TAB-032 onto the third tab
            Assert.Equal(2, FenceTabs.TabOf(m, "a"));

            FenceTabs.MoveTo(m, new[] { "a" }, 1);
            // TAB-032 moved on, off the other tab
            Assert.Equal(1, FenceTabs.TabOf(m, "a"));
            // TAB-032 the others stay
            Assert.Equal(2, FenceTabs.TabOf(m, "b"));

            FenceTabs.MoveTo(m, new[] { "b" }, 0);
            // TAB-032 back to the first tab
            Assert.Equal(0, FenceTabs.TabOf(m, "b"));
        }

        [Fact]
        public void Deleting_a_tab_drops_its_items_back_to_the_first_and_turns_tabs_off_at_one()
        {
            var m = Fence("a", "b");
            FenceTabs.Add(m, "Two");
            FenceTabs.MoveTo(m, new[] { "a" }, 1);
            m.ActiveTab = 1;

            FenceTabs.Remove(m, 1);

            Assert.False(FenceTabs.HasTabs(m), "TAB-042 one tab left: tabs off");
            // TAB-042 tabs switch off
            Assert.Empty(m.Tabs);
            // TAB-042 the shown tab moves down
            Assert.Equal(0, m.ActiveTab);
            // TAB-042 nothing lost
            Assert.Equal(new[] { "a", "b" }, m.ItemPaths); // nothing lost
        }

        [Fact]
        public void The_first_tab_cannot_be_deleted()
        {
            var m = Fence("a");
            FenceTabs.Add(m, "Two");
            FenceTabs.Remove(m, 0);
            // TAB-041 the first tab can't be deleted
            Assert.Equal(2, m.Tabs.Count);
        }

        [Fact]
        public void Normalize_drops_items_the_fence_no_longer_owns_and_duplicates()
        {
            var m = Fence("a", "b");
            FenceTabs.Add(m, "Two");
            FenceTabs.Add(m, "Three");
            m.Tabs[1].ItemPaths.AddRange(new[] { "a", "gone" });
            m.Tabs[2].ItemPaths.Add("a"); // listed twice: first tab wins
            m.ActiveTab = 9;

            Assert.True(FenceTabs.Normalize(m), "TAB-013 tidying changed something");
            // TAB-013 unknown items dropped
            Assert.Equal(new[] { "a" }, m.Tabs[1].ItemPaths);
            // TAB-013 second listings dropped
            Assert.Empty(m.Tabs[2].ItemPaths);
            // TAB-013 ActiveTab in range
            Assert.Equal(2, m.ActiveTab);
        }

        [Fact]
        public void Portals_never_have_tabs()
        {
            var m = new FenceModel { IsPortal = true, Tabs = new List<FenceTab> { new(), new() } };
            FenceTabs.Normalize(m);
            // TAB-004 tidying drops a portal's tabs
            Assert.Empty(m.Tabs);
        }
    }
}
