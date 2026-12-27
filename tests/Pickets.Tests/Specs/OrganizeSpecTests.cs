using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text.Json;
using System.Windows;
using Pickets;
using Pickets.Services;
using Xunit;

namespace Pickets.Tests.Specs
{
    /// <summary>docs/specs/organize.md: what each auto-organize rule matches, the defaults and the
    /// rules dialog's own logic that needs no window.</summary>
    public class OrganizeSpecTests : IDisposable
    {
        private readonly string _dir = Directory.CreateTempSubdirectory("PicketsOrgSpec").FullName;

        public void Dispose()
        {
            try { Directory.Delete(_dir, recursive: true); } catch { /* the OS cleans temp */ }
        }

        private string NewFile(string name, int bytes = 0)
        {
            var p = Path.Combine(_dir, name);
            File.WriteAllBytes(p, new byte[bytes]);
            return p;
        }

        private string NewFolder(string name) => Directory.CreateDirectory(Path.Combine(_dir, name)).FullName;

        [Fact]
        public void Auto_import_ids_survive_layout_and_profile_copies_without_marking_older_fences()
        {
            var fences = JsonSerializer.Deserialize<List<FenceModel>>(
                """[{"Name":"Apps","AutoImportId":"Apps"},{"Name":"Documents"}]""")!;
            var copy = JsonSerializer.SerializeToElement(LayoutSnapshots.Clone(fences));
            // ORG-068 an explicit ID survives copying, an old name is not evidence of one
            Assert.Equal("Apps", copy[0].GetProperty("AutoImportId").GetString());
            Assert.False(copy[1].TryGetProperty("AutoImportId", out _));
        }

        [Fact]
        public void Auto_import_labels_require_a_known_id_on_its_original_ordinary_fence()
        {
            var apps = new FenceModel { Name = "Apps", AutoImportId = "Apps" };
            // ORG-069 a name alone, another group's ID or a different fence kind never opts in
            Assert.Equal(Loc.Get("Import_Apps"), DesktopRules.ImportLabel(apps));
            Assert.Null(DesktopRules.ImportLabel(new FenceModel { Name = "Apps" }));
            Assert.Null(DesktopRules.ImportLabel(new FenceModel { Name = "Apps", AutoImportId = "System" }));
            Assert.Null(DesktopRules.ImportLabel(new FenceModel { Name = "Work", AutoImportId = "Work" }));
            apps.IsPortal = true;
            Assert.Null(DesktopRules.ImportLabel(apps));
            apps.IsPortal = false;
            apps.IsMonitor = true;
            Assert.Null(DesktopRules.ImportLabel(apps));
        }

        [Fact]
        public void Auto_import_puts_apps_in_Apps_and_every_folder_in_Documents()
        {
            // ORG-060 a folder named like a program is a folder: Documents
            Assert.Equal("Documents", DesktopRules.AutoImportFence(NewFolder("Tools.exe"), isSpecial: false));
            // ORG-060 a folder named like a web link too
            Assert.Equal("Documents", DesktopRules.AutoImportFence(NewFolder("Links.url"), isSpecial: false));
            // ORG-060 and any other folder
            Assert.Equal("Documents", DesktopRules.AutoImportFence(NewFolder("Projects"), isSpecial: false));
            // ORG-060 programs and web links are apps
            Assert.Equal("Apps", DesktopRules.AutoImportFence(NewFile("Setup.exe"), isSpecial: false));
            Assert.Equal("Apps", DesktopRules.AutoImportFence(NewFile("Site.url"), isSpecial: false));
            // ORG-060 everything else is a document
            Assert.Equal("Documents", DesktopRules.AutoImportFence(NewFile("Notes.txt"), isSpecial: false));
            // ORG-061 Windows' own items go to System
            Assert.Equal("System", DesktopRules.AutoImportFence("shell:::{20D04FE0-3AEA-1069-A2D8-08002B30309D}", isSpecial: true));
        }

        private static List<FenceRule> One(RuleKind kind, string target = "Target", double amount = 0,
                                           string pattern = "", params string[] extensions) =>
            new() { new FenceRule { Kind = kind, Amount = amount, Pattern = pattern, Extensions = new(extensions), TargetFence = target } };

        private static string? Resolve(string path, List<FenceRule> rules, DateTime? now = null) =>
            DesktopRules.ResolveTargetFence(path, rules, now);

        [Fact]
        public void Rules_are_checked_in_order_and_the_first_match_wins()
        {
            var rules = new List<FenceRule>
            {
                new() { Kind = RuleKind.Extensions, Extensions = { ".txt" }, TargetFence = "Text" },
                new() { Kind = RuleKind.Folder, TargetFence = "Folders" },
                new() { Kind = RuleKind.Any, TargetFence = "Rest" },
            };
            // ORG-001 a later rule only gets what earlier ones didn't match
            Assert.Equal("Text", Resolve(NewFile("a.txt"), rules));
            // ORG-001 the folder rule comes before "Anything else"
            Assert.Equal("Folders", Resolve(NewFolder("Stuff"), rules));
            // ORG-001 what nothing earlier matches falls to the last rule
            Assert.Equal("Rest", Resolve(NewFile("b.doc"), rules));
            Assert.True(Resolve(NewFile("c.doc"), new List<FenceRule>()) == null, "ORG-001 no rules: no fence");
        }

        [Theory]
        [InlineData("tool.exe")]
        [InlineData("Run.BAT")]
        [InlineData("go.cmd")]
        [InlineData("script.ps1")]
        [InlineData("setup.MSI")]
        [InlineData("click.appref-ms")]
        [InlineData("Site.url")]
        public void Program_files_and_web_links_are_apps(string name)
        {
            Assert.True(Resolve(NewFile(name), One(RuleKind.Executable)) == "Target", $"ORG-002 {name} is an app");
        }

        [Theory]
        [InlineData("notes.txt")]
        [InlineData("tool.exe.txt")]
        [InlineData("archive.zip")]
        public void Other_files_are_not_apps(string name)
        {
            Assert.True(Resolve(NewFile(name), One(RuleKind.Executable)) == null, $"ORG-002 {name} isn't an app");
        }

        [Fact]
        public void Shortcuts_are_apps_when_they_point_at_a_program()
        {
            var exe = NewFile("real.exe");
            var doc = NewFile("real.txt");
            var url = NewFile("real.url");
            var toExe = Path.Combine(_dir, "App.lnk");
            var toDoc = Path.Combine(_dir, "Doc.lnk");
            var toUrl = Path.Combine(_dir, "Web.lnk");
            ShellLink.CreateShortcut(toExe, exe);
            ShellLink.CreateShortcut(toDoc, doc);
            ShellLink.CreateShortcut(toUrl, url);
            var broken = NewFile("Broken.lnk", 10); // not a shortcut at all

            Assert.True(Resolve(toExe, One(RuleKind.Executable)) == "Target", "ORG-002 a shortcut to a program is an app");
            Assert.True(Resolve(toDoc, One(RuleKind.Executable)) == null, "ORG-002 a shortcut to a document isn't an app");
            Assert.True(Resolve(toUrl, One(RuleKind.Executable)) == null, "ORG-002 a shortcut to a .url isn't an app");
            Assert.True(Resolve(broken, One(RuleKind.Executable)) == null, "ORG-002 an unreadable shortcut isn't an app");
        }

        [Fact]
        public void A_folder_is_never_an_app()
        {
            Assert.True(Resolve(NewFolder("Tools.exe"), One(RuleKind.Executable)) == null,
                        "ORG-002 a folder named like a program isn't an app");
        }

        [Fact]
        public void The_folder_rule_matches_only_folders()
        {
            Assert.True(Resolve(NewFolder("Projects"), One(RuleKind.Folder)) == "Target", "ORG-003 a folder matches");
            Assert.True(Resolve(NewFile("Projects.txt"), One(RuleKind.Folder)) == null, "ORG-003 a file doesn't");
        }

        [Fact]
        public void File_types_match_files_ignoring_case_but_never_folders()
        {
            var rules = One(RuleKind.Extensions, extensions: new[] { ".PNG", ".jpg" });
            Assert.True(Resolve(NewFile("shot.png"), rules) == "Target", "ORG-004 .png matches .PNG");
            Assert.True(Resolve(NewFile("photo.JPG"), rules) == "Target", "ORG-004 .JPG matches .jpg");
            Assert.True(Resolve(NewFile("notes.txt"), rules) == null, "ORG-004 another type doesn't match");
            Assert.True(Resolve(NewFolder("Pictures.png"), rules) == null, "ORG-004 a folder never matches");
        }

        [Fact]
        public void Name_patterns_read_like_a_portal_filter()
        {
            var rules = One(RuleKind.NamePattern, pattern: "invoice .pdf scan?.txt");
            Assert.True(Resolve(NewFile("My Invoice 3.docx"), rules) == "Target", "ORG-005 a plain word matches anywhere, ignoring case");
            Assert.True(Resolve(NewFile("report.PDF"), rules) == "Target", "ORG-005 .pdf means *.pdf");
            Assert.True(Resolve(NewFile("scan1.txt"), rules) == "Target", "ORG-005 wildcards are kept");
            Assert.True(Resolve(NewFile("scan12.txt"), rules) == null, "ORG-005 ? is exactly one character");
            Assert.True(Resolve(NewFolder("Old invoices"), rules) == "Target", "ORG-005 folders match by name too");
            Assert.True(Resolve(NewFile("notes.txt"), rules) == null, "ORG-005 other names don't match");
        }

        [Fact]
        public void Not_changed_in_uses_the_last_change_and_counts_part_days()
        {
            var now = new DateTime(2026, 6, 1, 12, 0, 0, DateTimeKind.Local);
            var twoDays = NewFile("two.txt");
            File.SetLastWriteTime(twoDays, now.AddDays(-2));
            var folder = NewFolder("OldFolder");
            Directory.SetLastWriteTime(folder, now.AddDays(-10));

            Assert.True(Resolve(twoDays, One(RuleKind.OlderThan, amount: 1.5), now) == "Target", "ORG-006 two days old is older than 1.5 days");
            Assert.True(Resolve(twoDays, One(RuleKind.OlderThan, amount: 2), now) == null, "ORG-006 exactly two days old isn't older than 2 days");
            Assert.True(Resolve(twoDays, One(RuleKind.OlderThan, amount: 3), now) == null, "ORG-006 two days old isn't older than 3 days");
            Assert.True(Resolve(folder, One(RuleKind.OlderThan, amount: 9), now) == "Target", "ORG-006 folders count by their last change too");
        }

        [Fact]
        public void Larger_than_counts_binary_megabytes_and_part_megabytes()
        {
            var exact = NewFile("exact.bin", 1572864);      // 1.5 × 1,048,576
            var over = NewFile("over.bin", 1572864 + 1);
            Assert.True(Resolve(over, One(RuleKind.LargerThan, amount: 1.5)) == "Target", "ORG-007 one byte over 1.5 MB matches");
            Assert.True(Resolve(exact, One(RuleKind.LargerThan, amount: 1.5)) == null, "ORG-007 exactly 1.5 MB doesn't");
            Assert.True(Resolve(NewFolder("Big"), One(RuleKind.LargerThan, amount: 0.000001)) == null, "ORG-007 a folder never matches");
        }

        [Fact]
        public void Zero_or_negative_days_and_sizes_match_nothing()
        {
            var old = NewFile("ancient.bin", 10);
            File.SetLastWriteTime(old, DateTime.Now.AddYears(-20));
            foreach (var amount in new[] { 0.0, -1.0 })
            {
                Assert.True(Resolve(old, One(RuleKind.OlderThan, amount: amount)) == null, $"ORG-008 days {amount} match nothing");
                Assert.True(Resolve(old, One(RuleKind.LargerThan, amount: amount)) == null, $"ORG-008 MB {amount} match nothing");
            }
        }

        [Fact]
        public void Anything_else_matches_files_and_folders()
        {
            Assert.True(Resolve(NewFile("x.whatever"), One(RuleKind.Any)) == "Target", "ORG-009 any file");
            Assert.True(Resolve(NewFolder("Any folder"), One(RuleKind.Any)) == "Target", "ORG-009 any folder");
        }

        [Fact]
        public void A_new_configuration_has_the_apps_and_documents_rules_and_auto_organize_off()
        {
            var config = new AppConfig();
            Assert.True(config.Rules.Count == 2, "ORG-010 two default rules");
            Assert.True(config.Rules[0].Kind == RuleKind.Executable && config.Rules[0].TargetFence == "Apps",
                        "ORG-010 first: apps to Apps");
            Assert.True(config.Rules[1].Kind == RuleKind.Any && config.Rules[1].TargetFence == "Documents",
                        "ORG-010 then: anything else to Documents");
            Assert.False(config.Options.AutoOrganize, "ORG-011 auto-organize is off by default");
        }

        [Fact]
        public void Each_kind_has_its_label()
        {
            var labels = new Dictionary<RuleKind, string>
            {
                [RuleKind.Executable] = "Apps and app shortcuts",
                [RuleKind.Folder] = "Folders",
                [RuleKind.Extensions] = "Files of type…",
                [RuleKind.NamePattern] = "Names like…",
                [RuleKind.OlderThan] = "Not changed in (days)…",
                [RuleKind.LargerThan] = "Larger than (MB)…",
                [RuleKind.Any] = "Anything else",
            };
            foreach (var (kind, label) in labels)
                Assert.True(RulesDialog.LabelFor(kind) == label, $"ORG-021 {kind} reads “{label}”, not “{RulesDialog.LabelFor(kind)}”");
        }

        [Fact]
        public void The_value_box_and_its_hint_depend_on_the_kind()
        {
            var hints = new Dictionary<RuleKind, string>
            {
                [RuleKind.Extensions] = "File types, e.g. .png .jpg .gif",
                [RuleKind.NamePattern] = "Names, e.g. invoice* screenshot* (* = anything)",
                [RuleKind.OlderThan] = "Days, e.g. 30 (tip: use “Save & sort Desktop fence now” to apply it to what's already there)",
                [RuleKind.LargerThan] = "Size in MB, e.g. 100",
            };
            foreach (RuleKind kind in Enum.GetValues(typeof(RuleKind)))
            {
                var row = new RulesDialog.RuleRow { Kind = kind };
                bool shown = hints.ContainsKey(kind);
                Assert.True(row.ValueVisibility == (shown ? Visibility.Visible : Visibility.Hidden),
                            $"ORG-022 value box for {kind} is {row.ValueVisibility}");
                Assert.True(row.ValueHint == (shown ? hints[kind] : ""), $"ORG-022 hint for {kind}: {row.ValueHint}");
            }
        }

        [Theory]
        [InlineData("png, .JPG;gif", new[] { ".png", ".jpg", ".gif" })]
        [InlineData("*.pdf\t*.PDF", new[] { ".pdf" })]
        [InlineData(". , *", new string[0])]
        [InlineData("tar.gz", new[] { ".tar.gz" })]
        public void Typed_file_types_are_split_lowercased_and_dotted(string typed, string[] expected)
        {
            // ORG-031 split at spaces, commas, semicolons and tabs; lowercase, no *, one dot; lone dots and repeats dropped
            Assert.Equal(expected, RulesDialog.ParseExtensions(typed));
        }

        [Fact]
        public void A_rule_number_above_36500_or_endless_is_refused()
        {
            var us = CultureInfo.GetCultureInfo("en-US");
            foreach (var huge in new[] { "1e400", us.NumberFormat.PositiveInfinitySymbol, "36501" })
            {
                Assert.True(RulesDialog.AmountProblem(RuleKind.OlderThan, huge, us, out _) == "needs a number of days up to 36500",
                            $"ORG-037 days “{huge}” are refused with the limit");
                Assert.True(RulesDialog.AmountProblem(RuleKind.LargerThan, huge, us, out _) == "needs a size in MB up to 36500",
                            $"ORG-037 MB “{huge}” are refused with the limit");
            }
            Assert.True(RulesDialog.AmountProblem(RuleKind.OlderThan, " 36500 ", us, out var limit) == null && limit == 36500,
                        "ORG-037 36500 itself is allowed");
            Assert.True(RulesDialog.AmountProblem(RuleKind.LargerThan, "2.5", us, out var part) == null && part == 2.5,
                        "ORG-033 a part number as the region writes it");
            Assert.True(RulesDialog.AmountProblem(RuleKind.OlderThan, "NaN", us, out _) == "needs a number of days, like 30",
                        "ORG-033 NaN isn't a number above 0");
        }
    }
}
