using System;
using System.Linq;
using Pickets;
using Pickets.Services;
using Xunit;

namespace Pickets.Tests.Specs
{
    /// <summary>docs/specs/portals.md: the filter rules (PortalFilter), the reconnect interval and tabs.</summary>
    public class PortalSpecTests
    {
        private static readonly DateTime Now = new(2026, 6, 1, 12, 0, 0, DateTimeKind.Utc);

        [Fact]
        public void Patterns_are_split_at_semicolons_commas_and_spaces()
        {
            // PORTAL-050 .ext means *.ext, a word means *word*, wildcards are kept as typed
            Assert.Equal(new[] { "*.pdf", "scan?.png", "*invoice*", "*.tar.gz", "a*b" },
                         PortalFilter.ParsePatterns(".pdf;scan?.png,invoice  .tar.gz a*b"));
        }

        [Fact]
        public void Repeats_are_dropped_ignoring_case_and_blank_text_gives_nothing()
        {
            // PORTAL-051 the first spelling stays
            Assert.Equal(new[] { "*.PDF", "*invoice*" }, PortalFilter.ParsePatterns(".PDF *.pdf invoice INVOICE"));
            Assert.True(PortalFilter.ParsePatterns(" ;, ").Count == 0, "PORTAL-051 separators only: no patterns");
        }

        [Fact]
        public void Patterns_match_file_names_ignoring_case_and_hide_folders()
        {
            var patterns = PortalFilter.ParsePatterns("*.pdf screenshot*");
            Assert.True(PortalFilter.Matches("Taxes.PDF", false, Now, patterns, null, Now), "PORTAL-052 a matching file shows");
            Assert.True(PortalFilter.Matches("SCREENSHOT 1.png", false, Now, patterns, null, Now), "PORTAL-052 any pattern will do");
            Assert.False(PortalFilter.Matches("notes.txt", false, Now, patterns, null, Now), "PORTAL-052 other files are hidden");
            Assert.False(PortalFilter.Matches("screenshots", true, Now, patterns, null, Now), "PORTAL-052 folders are hidden, even matching ones");
        }

        [Fact]
        public void The_age_limit_hides_files_and_folders_changed_before_it()
        {
            var none = PortalFilter.ParsePatterns(null);
            Assert.True(PortalFilter.Matches("f.txt", false, Now.AddDays(-30), none, 30, Now), "PORTAL-053 exactly 30 days ago still shows");
            Assert.False(PortalFilter.Matches("f.txt", false, Now.AddDays(-30).AddSeconds(-1), none, 30, Now), "PORTAL-053 older than 30 days is hidden");
            Assert.False(PortalFilter.Matches("Old", true, Now.AddDays(-31), none, 30, Now), "PORTAL-053 folders too");
            Assert.False(PortalFilter.Matches("old.pdf", false, Now.AddDays(-31), PortalFilter.ParsePatterns(".pdf"), 30, Now),
                         "PORTAL-053 a matching name doesn't beat the age limit");
            Assert.True(PortalFilter.Matches("old.txt", false, Now.AddYears(-5), none, 0, Now), "PORTAL-055 an age of 0 is no limit");
        }

        [Fact]
        public void A_filter_is_set_by_a_pattern_or_an_age_above_zero()
        {
            Assert.True(PortalFilter.IsActive(".pdf", null), "PORTAL-055 a pattern sets a filter");
            Assert.True(PortalFilter.IsActive(null, 1), "PORTAL-055 an age of 1 day sets a filter");
            Assert.False(PortalFilter.IsActive(" ; ", 0), "PORTAL-055 no pattern and age 0: no filter");
            Assert.False(PortalFilter.IsActive("", -3), "PORTAL-055 a negative age is no filter");
            Assert.True(PortalFilter.Matches("anything", true, DateTime.MinValue, PortalFilter.ParsePatterns(""), null, Now),
                        "PORTAL-055 without a filter everything shows");
        }

        [Fact]
        public void The_description_joins_patterns_and_age()
        {
            // PORTAL-056 patterns with ", ", then " · " and the age
            Assert.Equal("*.pdf, *.docx · Last 7 days", PortalFilter.Describe(".pdf, .docx", 7));
            // PORTAL-056 patterns only
            Assert.Equal("*invoice*", PortalFilter.Describe("invoice", null));
            // PORTAL-056 age only
            Assert.Equal("Last year", PortalFilter.Describe("", 365));
            // PORTAL-056 nothing set: nothing to show
            Assert.Equal("", PortalFilter.Describe(null, 0));
        }

        [Fact]
        public void Changed_within_offers_six_choices()
        {
            // PORTAL-061 the choices, in order
            Assert.Equal(new int?[] { null, 1, 7, 30, 90, 365 }, PortalFilter.AgeChoices.Select(c => c.Days).ToArray());
            // PORTAL-061 their labels
            Assert.Equal(new[] { "Any time", "Last 24 hours", "Last 7 days", "Last 30 days", "Last 90 days", "Last year" },
                         PortalFilter.AgeChoices.Select(c => c.Label).ToArray());
            // PORTAL-061 other numbers of days
            Assert.Equal("Last 14 days", PortalFilter.AgeLabel(14));
            // PORTAL-061 no limit
            Assert.Equal("Any time", PortalFilter.AgeLabel(null));
        }

        [Fact]
        public void An_unavailable_portal_checks_every_five_seconds()
        {
            // PORTAL-021 the README's "every few seconds" (UI tests shorten it, but not in this process)
            Assert.Equal(5000, FenceWindow.ReconnectIntervalMs);
        }

        [Fact]
        public void A_watcher_that_missed_changes_reloads_the_portal()
        {
            var dir = System.IO.Directory.CreateDirectory(System.IO.Path.Combine(System.IO.Path.GetTempPath(), "PicketsPortalWatch-" + Guid.NewGuid().ToString("N"))).FullName;
            try
            {
                using var watcher = FenceWindow.NewPortalWatcher(dir);
                // PORTAL-015 a 64 KB buffer, as the desktop watcher's
                Assert.Equal(64 * 1024, watcher.InternalBufferSize);
                Assert.False(watcher.IncludeSubdirectories, "PORTAL-015 only the folder itself is watched (PORTAL-010)");
            }
            finally { try { System.IO.Directory.Delete(dir, true); } catch { /* temp */ } }

            // PORTAL-015 missed changes with the folder still there: watch again and reload
            Assert.Equal(FenceWindow.PortalWatcherError.Reload, FenceWindow.AfterWatcherError(isPortal: true, unavailable: false, folderExists: true));
            // PORTAL-015 the folder is gone: unavailable (PORTAL-022)
            Assert.Equal(FenceWindow.PortalWatcherError.Unavailable, FenceWindow.AfterWatcherError(isPortal: true, unavailable: false, folderExists: false));
            // PORTAL-015 an unavailable portal leaves it to the reconnect check (PORTAL-021)
            Assert.Equal(FenceWindow.PortalWatcherError.Nothing, FenceWindow.AfterWatcherError(isPortal: true, unavailable: true, folderExists: true));
            // PORTAL-015 only portals watch a folder
            Assert.Equal(FenceWindow.PortalWatcherError.Nothing, FenceWindow.AfterWatcherError(isPortal: false, unavailable: false, folderExists: true));
        }

        [Fact]
        public void A_drop_that_would_put_files_back_where_they_are_does_nothing()
        {
            var shown = System.IO.Directory.CreateDirectory(System.IO.Path.Combine(System.IO.Path.GetTempPath(), "PicketsPortalDrop-" + Guid.NewGuid().ToString("N"))).FullName;
            var elsewhere = System.IO.Directory.CreateDirectory(shown + "-elsewhere").FullName;
            try
            {
                string Make(string folder, string name) { var p = System.IO.Path.Combine(folder, name); System.IO.File.WriteAllText(p, name); return p; }
                var own = Make(shown, "Video.mp4");
                var own2 = Make(shown, "Notes.txt");
                var other = Make(elsewhere, "Other.txt");
                var sub = System.IO.Directory.CreateDirectory(System.IO.Path.Combine(shown, "Sub")).FullName;
                bool IsDir(string p) => System.IO.Directory.Exists(p);

                Assert.True(FenceWindow.PortalDropDoesNothing(new[] { own, own2 }, shown, fromThisPortal: true, IsDir),
                            "PORTAL-045 tiles dragged inside their own portal and released there do nothing");
                Assert.True(FenceWindow.PortalDropDoesNothing(new[] { other }, shown, fromThisPortal: true, IsDir),
                            "PORTAL-045 a drag from the same portal does nothing, whatever it holds");
                Assert.True(FenceWindow.PortalDropDoesNothing(new[] { own, own2 }, shown + "\\", fromThisPortal: false, IsDir),
                            "PORTAL-045 files dropped from the folder the portal shows do nothing (no copy cursor)");
                Assert.False(FenceWindow.PortalDropDoesNothing(new[] { sub }, shown, fromThisPortal: false, IsDir),
                             "PORTAL-045 a single folder from the folder shown still opens the PORTAL-043 menu");
                Assert.False(FenceWindow.PortalDropDoesNothing(new[] { own, other }, shown, fromThisPortal: false, IsDir),
                             "PORTAL-045 a mixed drop is taken");

                Assert.Empty(FenceWindow.PortalFilesToCopy(new[] { own, own2 }, shown, IsDir)); // PORTAL-045 a file already in the folder is never copied onto it
                // PORTAL-045 in a mixed drop only the files from elsewhere are copied (folders are skipped, PORTAL-044)
                Assert.Equal(new[] { other }, FenceWindow.PortalFilesToCopy(new[] { own, other, sub }, shown.ToUpperInvariant(), IsDir));
            }
            finally
            {
                try { System.IO.Directory.Delete(shown, true); System.IO.Directory.Delete(elsewhere, true); } catch { /* temp */ }
            }
        }

        [Fact]
        public void A_portal_never_has_tabs()
        {
            var portal = new FenceModel { IsPortal = true, Tabs = { new FenceTab { Name = "A" }, new FenceTab { Name = "B" } }, ActiveTab = 1 };
            Assert.False(FenceTabs.HasTabs(portal), "PORTAL-070 tabs listed for a portal don't count");
            FenceTabs.Normalize(portal);
            Assert.True(portal.Tabs.Count == 0 && portal.ActiveTab == 0, "PORTAL-070 a portal's tabs are cleared");
        }
    }
}
