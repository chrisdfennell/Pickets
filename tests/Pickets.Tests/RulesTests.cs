using System;
using System.Collections.Generic;
using System.IO;
using Pickets;
using Pickets.Services;
using Xunit;

namespace Pickets.Tests
{
    public class RulesTests : IDisposable
    {
        private readonly string _dir = Directory.CreateTempSubdirectory("PicketsTests").FullName;

        public void Dispose() => Directory.Delete(_dir, recursive: true);

        private string File(string name)
        {
            var p = Path.Combine(_dir, name);
            System.IO.File.WriteAllText(p, "");
            return p;
        }

        private string Folder(string name) => Directory.CreateDirectory(Path.Combine(_dir, name)).FullName;

        private static readonly List<FenceRule> Rules = new()
        {
            new FenceRule { Kind = RuleKind.Extensions, Extensions = { ".png", ".jpg" }, TargetFence = "Pictures" },
            new FenceRule { Kind = RuleKind.Folder, TargetFence = "Folders" },
            new FenceRule { Kind = RuleKind.Executable, TargetFence = "Apps" },
            new FenceRule { Kind = RuleKind.Any, TargetFence = "Documents" },
        };

        [Fact]
        public void File_types_match_case_insensitively() =>
            // ORG-004 a file type matches ignoring case
            Assert.Equal("Pictures", DesktopRules.ResolveTargetFence(File("Photo.PNG"), Rules));

        [Fact]
        public void Folders_match_the_folder_rule() =>
            // ORG-003 a folder matches the folder rule
            Assert.Equal("Folders", DesktopRules.ResolveTargetFence(Folder("Projects"), Rules));

        [Fact]
        public void Programs_match_the_apps_rule() =>
            // ORG-002 a program matches the apps rule
            Assert.Equal("Apps", DesktopRules.ResolveTargetFence(File("setup.exe"), Rules));

        [Fact]
        public void Anything_else_falls_through_to_the_catch_all_rule() =>
            // ORG-001 ORG-009 what no earlier rule matches falls to Anything else
            Assert.Equal("Documents", DesktopRules.ResolveTargetFence(File("notes.txt"), Rules));

        [Fact]
        public void First_matching_rule_wins()
        {
            var rules = new List<FenceRule>
            {
                new() { Kind = RuleKind.Any, TargetFence = "First" },
                new() { Kind = RuleKind.Extensions, Extensions = { ".png" }, TargetFence = "Second" },
            };
            // ORG-001 the first matching rule wins
            Assert.Equal("First", DesktopRules.ResolveTargetFence(File("a.png"), rules));
        }

        [Fact]
        public void No_matching_rule_returns_null() =>
            // ORG-001 no matching rule: no fence
            Assert.Null(DesktopRules.ResolveTargetFence(File("a.txt"), new List<FenceRule>
            {
                new() { Kind = RuleKind.Extensions, Extensions = { ".png" }, TargetFence = "Pictures" }
            }));

        [Fact]
        public void Name_patterns_match_files_and_folders()
        {
            var rules = new List<FenceRule>
            {
                new() { Kind = RuleKind.NamePattern, Pattern = "invoice* screenshot*", TargetFence = "Paperwork" },
            };
            // ORG-005 a name pattern matches a file, ignoring case
            Assert.Equal("Paperwork", DesktopRules.ResolveTargetFence(File("Invoice-001.pdf"), rules));
            // ORG-005 and a folder
            Assert.Equal("Paperwork", DesktopRules.ResolveTargetFence(Folder("Screenshots 2026"), rules));
            // ORG-005 other names don't match
            Assert.Null(DesktopRules.ResolveTargetFence(File("notes.txt"), rules));
        }

        [Fact]
        public void Older_than_uses_the_last_change()
        {
            var rules = new List<FenceRule> { new() { Kind = RuleKind.OlderThan, Amount = 30, TargetFence = "Archive" } };
            var old = File("old.txt");
            System.IO.File.SetLastWriteTime(old, DateTime.Now.AddDays(-45));
            var recent = File("recent.txt");
            System.IO.File.SetLastWriteTime(recent, DateTime.Now.AddDays(-5));

            // ORG-006 last changed 45 days ago is older than 30 days
            Assert.Equal("Archive", DesktopRules.ResolveTargetFence(old, rules));
            // ORG-006 5 days ago isn't
            Assert.Null(DesktopRules.ResolveTargetFence(recent, rules));
        }

        [Theory]
        [InlineData(3_000_000.0)]                 // further back than the year 1
        [InlineData(double.PositiveInfinity)]
        [InlineData(double.MaxValue)]
        public void A_huge_number_of_days_matches_nothing_and_the_next_rule_still_runs(double days)
        {
            var rules = new List<FenceRule>
            {
                new() { Kind = RuleKind.OlderThan, Amount = days, TargetFence = "Ancient" },
                new() { Kind = RuleKind.Any, TargetFence = "Everything" },
            };
            var old = File("old.txt");
            System.IO.File.SetLastWriteTime(old, DateTime.Now.AddDays(-45));
            // ORG-006 a number reaching back before the year 1 matches nothing, without stopping the next rule
            Assert.Equal("Everything", DesktopRules.ResolveTargetFence(old, rules));
        }

        [Fact]
        public void An_item_that_is_gone_is_never_old()
        {
            var rules = new List<FenceRule> { new() { Kind = RuleKind.OlderThan, Amount = 30, TargetFence = "Archive" } };
            // ORG-006 an item that no longer exists never matches (Windows reports 1601 for it)
            Assert.Null(DesktopRules.ResolveTargetFence(Path.Combine(_dir, "vanished.txt"), rules));
        }

        [Fact]
        public void Larger_than_counts_megabytes_and_skips_folders()
        {
            var rules = new List<FenceRule> { new() { Kind = RuleKind.LargerThan, Amount = 1, TargetFence = "Big" } };
            var big = Path.Combine(_dir, "big.bin");
            System.IO.File.WriteAllBytes(big, new byte[1024 * 1024 + 1]);
            var small = Path.Combine(_dir, "small.bin");
            System.IO.File.WriteAllBytes(small, new byte[1024 * 1024]);

            // ORG-007 one byte over 1 MB matches
            Assert.Equal("Big", DesktopRules.ResolveTargetFence(big, rules));
            // ORG-007 exactly 1 MB doesn't
            Assert.Null(DesktopRules.ResolveTargetFence(small, rules));
            // ORG-007 a folder never matches
            Assert.Null(DesktopRules.ResolveTargetFence(Folder("Huge folder"), rules));
        }

        [Theory]
        [InlineData("png, .JPG;gif", new[] { ".png", ".jpg", ".gif" })]
        [InlineData("*.pdf  *.PDF", new[] { ".pdf" })]
        [InlineData("  ", new string[0])]
        public void Typed_file_types_are_normalized(string typed, string[] expected) =>
            // ORG-031 typed file types are normalized
            Assert.Equal(expected, RulesDialog.ParseExtensions(typed));
    }
}
