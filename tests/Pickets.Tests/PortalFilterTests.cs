using System;
using Pickets.Services;
using Xunit;

namespace Pickets.Tests
{
    public class PortalFilterTests
    {
        private static readonly DateTime Now = new(2026, 10, 4, 12, 0, 0, DateTimeKind.Utc);

        [Fact]
        public void Patterns_accept_extensions_wildcards_and_plain_words()
        {
            // PORTAL-050 extensions, wildcards and plain words
            Assert.Equal(new[] { "*.pdf", "*.docx", "screenshot*", "*invoice*" },
                         PortalFilter.ParsePatterns(" *.pdf; .docx, screenshot*  invoice ;;"));
            // PORTAL-051 blank text gives no patterns
            Assert.Empty(PortalFilter.ParsePatterns("  "));
            // PORTAL-051 nor does none
            Assert.Empty(PortalFilter.ParsePatterns(null));
        }

        [Fact]
        public void Duplicate_patterns_are_dropped_ignoring_case()
        {
            // PORTAL-051 repeats dropped ignoring case
            Assert.Equal(new[] { "*.pdf" }, PortalFilter.ParsePatterns(".pdf *.PDF"));
        }

        [Theory]
        [InlineData("Report.PDF", true)]
        [InlineData("notes.docx", true)]
        [InlineData("Screenshot 2026-10-04.png", true)]
        [InlineData("Invoice-001.xlsx", true)]
        [InlineData("photo.jpg", false)]
        public void Files_match_any_pattern_ignoring_case(string name, bool expected)
        {
            var patterns = PortalFilter.ParsePatterns(".pdf .docx screenshot* invoice");
            // PORTAL-052 files match any pattern, ignoring case
            Assert.Equal(expected, PortalFilter.Matches(name, isFolder: false, Now, patterns, null, Now));
        }

        [Fact]
        public void Name_patterns_hide_folders()
        {
            var patterns = PortalFilter.ParsePatterns(".pdf");
            // PORTAL-052 patterns hide folders
            Assert.False(PortalFilter.Matches("Scans.pdf", isFolder: true, Now, patterns, null, Now));
        }

        [Fact]
        public void Age_limit_applies_to_files_and_folders()
        {
            var none = PortalFilter.ParsePatterns(null);
            // PORTAL-053 changed within the limit: shown
            Assert.True(PortalFilter.Matches("new.txt", false, Now.AddDays(-6), none, 7, Now));
            // PORTAL-053 older: hidden
            Assert.False(PortalFilter.Matches("old.txt", false, Now.AddDays(-8), none, 7, Now));
            // PORTAL-053 folders by age too
            Assert.True(PortalFilter.Matches("New folder", true, Now.AddHours(-2), none, 1, Now));
            // PORTAL-053 an old folder is hidden
            Assert.False(PortalFilter.Matches("Old folder", true, Now.AddDays(-2), none, 1, Now));
        }

        [Fact]
        public void No_filter_shows_everything()
        {
            var none = PortalFilter.ParsePatterns(null);
            // PORTAL-055 no patterns and no age: no filter
            Assert.False(PortalFilter.IsActive(null, null));
            // PORTAL-055 without a filter everything shows
            Assert.True(PortalFilter.Matches("anything", true, DateTime.MinValue, none, null, Now));
        }

        [Fact]
        public void Description_lists_patterns_and_age()
        {
            // PORTAL-056 patterns, then the age
            Assert.Equal("*.pdf, *.docx · Last 7 days", PortalFilter.Describe(".pdf .docx", 7));
            // PORTAL-056 the age alone
            Assert.Equal("Last 24 hours", PortalFilter.Describe(null, 1));
            // PORTAL-056 nothing set
            Assert.Equal("", PortalFilter.Describe("", null));
        }
    }
}
