using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using System.Threading;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Threading;
using Pickets.Services;
using Xunit;

namespace Pickets.UiTests.Specs
{
    /// <summary>docs/specs/organize.md: the rules dialog (in this process), and the app itself in a
    /// sandbox (Services/Sandbox) for routing new desktop items, re-sorting the Desktop fence,
    /// Auto-Import and the Recent files fence.</summary>
    public class OrganizeSpecUiTests
    {
        // ================= The rules dialog, in this process =================

        private static List<FenceRule> SampleRules() => new()
        {
            new() { Kind = RuleKind.Extensions, Extensions = { ".png", ".jpg" }, TargetFence = "Pictures" },
            new() { Kind = RuleKind.NamePattern, Pattern = "invoice*", TargetFence = "Paperwork" },
            new() { Kind = RuleKind.OlderThan, Amount = 1.5, TargetFence = "Archive" },
            new() { Kind = RuleKind.Folder, Pattern = "leftover", TargetFence = "Folders" },
            new() { Kind = RuleKind.Any, TargetFence = "Documents" },
        };

        private static ObservableCollection<RulesDialog.RuleRow> Rows(RulesDialog d) =>
            (ObservableCollection<RulesDialog.RuleRow>)d.RuleList.ItemsSource;

        /// <summary>Shows the dialog; <paramref name="script"/> runs once it's on screen and must close it.</summary>
        private static bool? Run(RulesDialog dlg, Action<RulesDialog> script)
        {
            OrgPortalUi.WhenShown(script, dlg);
            var result = dlg.ShowDialog();
            OrgPortalUi.ThrowPending();
            return result;
        }

        private static Button RowButton(RulesDialog d, int row, string tooltip)
        {
            Ui.WaitUntil(() => d.RuleList.ItemContainerGenerator.ContainerFromIndex(row) != null);
            var container = (DependencyObject)d.RuleList.ItemContainerGenerator.ContainerFromIndex(row);
            return OrgPortalUi.Descendants<Button>(container).First(b => Equals(b.ToolTip, tooltip));
        }

        private static Button DialogButton(Window d, string content) =>
            OrgPortalUi.Descendants<Button>(d).First(b => Equals(b.Content, content));

        [Fact]
        public void The_dialog_shows_the_saved_rules_numbered_with_their_values()
        {
            Ui.Run(() =>
            {
                var dlg = new RulesDialog(SampleRules(), autoOrganize: true, new[] { "Work" });
                Run(dlg, d =>
                {
                    var rows = Rows(d);
                    Assert.True(d.Title == "Auto-organize rules", "ORG-020 the dialog's title");
                    Assert.True(d.ChkAutoOrganize.IsChecked == true && (string)d.ChkAutoOrganize.Content ==
                                "Auto-organize new desktop items using these rules", "ORG-020 the box shows auto-organize is on");
                    Assert.True(rows.Select(r => r.Number).SequenceEqual(new[] { 1, 2, 3, 4, 5 }), "ORG-020 numbered from 1 in order");
                    Assert.True(rows.Select(r => r.Target).SequenceEqual(new[] { "Pictures", "Paperwork", "Archive", "Folders", "Documents" }),
                                "ORG-020 the saved order");
                    Assert.True(rows[0].ValueText == ".png .jpg", "ORG-023 file types separated by spaces: " + rows[0].ValueText);
                    Assert.True(rows[1].ValueText == "invoice*", "ORG-023 patterns as saved");
                    Assert.True(rows[2].ValueText == 1.5.ToString(CultureInfo.CurrentCulture), "ORG-023 the number as the region writes it: " + rows[2].ValueText);
                    Assert.True(rows[3].ValueText == "" && rows[4].ValueText == "", "ORG-023 other kinds have no value");
                    d.DialogResult = false;
                });

                var off = new RulesDialog(SampleRules(), autoOrganize: false, new string[0]);
                Run(off, d =>
                {
                    Assert.True(d.ChkAutoOrganize.IsChecked == false, "ORG-020 unchecked when auto-organize is off");
                    d.DialogResult = false;
                });
            });
        }

        [Fact]
        public void The_kind_menu_lists_all_seven_kinds_in_order()
        {
            Ui.Run(() =>
            {
                var dlg = new RulesDialog(SampleRules(), true, new string[0]);
                Run(dlg, d =>
                {
                    OrgPortalUi.Click(RowButton(d, 1, "What this rule matches"));
                    var items = OrgPortalUi.WaitForMenu("Apps and app shortcuts");
                    Assert.True(items.Select(i => (string)i.Header).SequenceEqual(new[]
                    {
                        "Apps and app shortcuts", "Folders", "Files of type…", "Names like…",
                        "Not changed in (days)…", "Larger than (MB)…", "Anything else"
                    }), "ORG-021 the seven kinds, in order: " + string.Join(", ", items.Select(i => i.Header)));
                    Assert.True(items.Where(i => i.IsChecked).Select(i => (string)i.Header).SequenceEqual(new[] { "Names like…" }),
                                "ORG-021 the rule's own kind is checked");
                    OrgPortalUi.Click(items.First(i => (string)i.Header == "Folders"));
                    OrgPortalUi.CloseMenus();
                    Assert.True(Rows(d)[1].Kind == RuleKind.Folder && Rows(d)[1].KindLabel == "Folders", "ORG-021 picking a kind changes the rule");
                    d.DialogResult = false;
                });
            });
        }

        [Fact]
        public void Auto_import_labels_preserve_rule_targets_and_literal_input()
        {
            Ui.Run(() =>
            {
                var previous = Loc.LanguageTag;
                try
                {
                    Loc.Initialize("zh-Hans");
                    var rules = SampleRules();
                    rules[0].TargetFence = "aPpS";
                    var dlg = new RulesDialog(rules, true, new[] { "Apps", "Documents", "Work" },
                        labelFor: name => string.Equals(name, "Apps", StringComparison.OrdinalIgnoreCase) ? "应用" : null);
                    Run(dlg, d =>
                    {
                        var inputs = OrgPortalUi.Descendants<TextBox>(d)
                            .Where(t => Equals(t.ToolTip, "选择接收匹配项目的分区")).ToList();
                        // ORG-029 a mixed-case stored name resolves to the marked fence's label
                        Assert.Equal("应用", inputs[0].Text);
                        OrgPortalUi.Click(RowButton(d, 1, "选择现有分区"));
                        var menu = OrgPortalUi.WaitForMenu("应用");
                        Assert.Contains(menu, i => Equals(i.Header, "Documents"));
                        OrgPortalUi.Click(menu.Single(i => Equals(i.Header, "应用")));
                        OrgPortalUi.CloseMenus();
                        inputs[2].Text = " 应用 ";
                        OrgPortalUi.Click(DialogButton(d, "保存"));
                    });
                    Assert.Equal(new[] { "aPpS", "Apps", "应用" }, dlg.Rules.Take(3).Select(r => r.TargetFence));
                }
                finally { Loc.Initialize(previous); }
            });
        }

        [Fact]
        public void Desktop_label_distinguishes_picked_and_typed_rule_targets()
        {
            Ui.Run(() =>
            {
                var previous = Loc.LanguageTag;
                try
                {
                    Loc.Initialize("zh-Hans");
                    var rules = SampleRules();
                    rules[0].TargetFence = "dEsKtOp";
                    var dlg = new RulesDialog(rules, true, new[] { "Desktop", "Work" });
                    Run(dlg, d =>
                    {
                        var inputs = OrgPortalUi.Descendants<TextBox>(d)
                            .Where(t => Equals(t.ToolTip, "选择接收匹配项目的分区")).ToList();
                        Assert.Equal("桌面", inputs[0].Text);
                        OrgPortalUi.Click(RowButton(d, 1, "选择现有分区"));
                        var menu = OrgPortalUi.WaitForMenu("桌面");
                        OrgPortalUi.Click(menu.Single(i => Equals(i.Header, "桌面")));
                        OrgPortalUi.CloseMenus();
                        Assert.Equal("桌面", inputs[1].Text);
                        inputs[2].Text = " 桌面 ";
                        OrgPortalUi.Click(DialogButton(d, "保存"));
                    });
                    // ORG-029 a selection keeps the fence name, free text stays literal
                    Assert.Equal(new[] { "dEsKtOp", "Desktop", "桌面" }, dlg.Rules.Take(3).Select(r => r.TargetFence));

                    var conflict = new RulesDialog(dlg.Rules, true, new[] { "Desktop", "桌面" });
                    Run(conflict, d =>
                    {
                        Assert.NotNull(DialogButton(d, "保存并立即整理Desktop分区"));
                        OrgPortalUi.Click(RowButton(d, 0, "选择现有分区"));
                        var menu = OrgPortalUi.WaitForMenu("Desktop");
                        Assert.Contains(menu, item => Equals(item.Header, "桌面"));
                        OrgPortalUi.CloseMenus();
                        d.DialogResult = false;
                    });
                }
                finally { Loc.Initialize(previous); }
            });
        }

        [Fact]
        public void The_fence_menu_lists_each_fence_once_in_order()
        {
            Ui.Run(() =>
            {
                var dlg = new RulesDialog(SampleRules(), true, new[] { "work", "Apps", "Work", "Desktop" });
                Run(dlg, d =>
                {
                    OrgPortalUi.Click(RowButton(d, 0, "Choose an existing fence"));
                    var items = OrgPortalUi.WaitForMenu("Apps");
                    Assert.True(items.Select(i => (string)i.Header).SequenceEqual(new[] { "Apps", "Desktop", "work" }),
                                "ORG-024 each name once, ignoring case, in order: " + string.Join(", ", items.Select(i => i.Header)));
                    OrgPortalUi.Click(items[0]);
                    OrgPortalUi.CloseMenus();
                    Assert.True(Rows(d)[0].Target == "Apps", "ORG-024 picking a fence puts its name in the rule");
                    d.DialogResult = false;
                });

                var none = new RulesDialog(SampleRules(), true, new string[0]);
                Run(none, d =>
                {
                    OrgPortalUi.Click(RowButton(d, 0, "Choose an existing fence"));
                    var items = OrgPortalUi.WaitForMenu("(no fences yet — type a name)");
                    Assert.True(items.Count == 1 && !items[0].IsEnabled, "ORG-024 without fences: one grayed-out entry");
                    OrgPortalUi.CloseMenus();
                    d.DialogResult = false;
                });
            });
        }

        [Fact]
        public void Add_move_delete_and_reset_change_the_list()
        {
            Ui.Run(() =>
            {
                var rules = new List<FenceRule>
                {
                    new() { Kind = RuleKind.Folder, TargetFence = "F" },
                    new() { Kind = RuleKind.Any, TargetFence = "A1" },
                    new() { Kind = RuleKind.Any, TargetFence = "A2" },
                };
                var dlg = new RulesDialog(rules, true, new string[0]);
                Run(dlg, d =>
                {
                    var rows = Rows(d);
                    OrgPortalUi.Click(DialogButton(d, "＋  Add rule"));
                    var added = rows[1];
                    Assert.True(rows.Count == 4 && added.Kind == RuleKind.Extensions && added.ValueText == "" && added.Target == "",
                                "ORG-025 a new empty Files of type… rule above the trailing Anything else rules");
                    Assert.True(rows.Select(r => r.Number).SequenceEqual(new[] { 1, 2, 3, 4 }), "ORG-026 numbers follow");

                    OrgPortalUi.Click(RowButton(d, 0, "Move up"));
                    Assert.True(rows[0].Target == "F", "ORG-026 the first rule can't go up");
                    OrgPortalUi.Click(RowButton(d, 0, "Move down"));
                    Assert.True(rows[1].Target == "F" && rows[1].Number == 2, "ORG-026 ↓ moves a rule one place down");
                    Ui.Pump(100);
                    OrgPortalUi.Click(RowButton(d, 3, "Move down"));
                    Assert.True(rows[3].Target == "A2", "ORG-026 the last rule can't go down");
                    OrgPortalUi.Click(RowButton(d, 3, "Move up"));
                    Assert.True(rows[2].Target == "A2" && rows[3].Target == "A1", "ORG-026 ↑ moves a rule one place up");
                    Ui.Pump(100);
                    OrgPortalUi.Click(RowButton(d, 0, "Delete rule"));
                    Assert.True(rows.Count == 3 && rows[0].Target == "F" && rows.Select(r => r.Number).SequenceEqual(new[] { 1, 2, 3 }),
                                "ORG-026 ✕ deletes a rule and the numbers follow");

                    OrgPortalUi.Click(DialogButton(d, "Reset to defaults"));
                    Assert.True(rows.Count == 2 && rows[0].Kind == RuleKind.Executable && rows[0].Target == "Apps" &&
                                rows[1].Kind == RuleKind.Any && rows[1].Target == "Documents", "ORG-027 the default rules are back");
                    d.DialogResult = false;
                });
                Assert.True(dlg.Rules.Count == 0, "ORG-027 nothing was saved");

                var noCatchAll = new RulesDialog(new List<FenceRule> { new() { Kind = RuleKind.Folder, TargetFence = "F" } }, true, new string[0]);
                Run(noCatchAll, d =>
                {
                    OrgPortalUi.Click(DialogButton(d, "＋  Add rule"));
                    Assert.True(Rows(d).Count == 2 && Rows(d)[1].Kind == RuleKind.Extensions, "ORG-025 without Anything else at the end, at the end");
                    d.DialogResult = false;
                });
            });
        }

        [Fact]
        public void Cancel_saves_nothing()
        {
            Ui.Run(() =>
            {
                var dlg = new RulesDialog(SampleRules(), true, new string[0]);
                var result = Run(dlg, d => { Rows(d)[0].Target = "Changed"; d.DialogResult = false; });
                Assert.True(result == false && dlg.Rules.Count == 0, "ORG-028 Cancel hands back no rules");
            });
        }

        private static string SaveExpectingProblem(RulesDialog d)
        {
            string text = "";
            OrgPortalUi.WhenShown<MessageDialog>(m =>
            {
                text = m.Title + "|" + m.MessageText.Text;
                m.Close();
            });
            OrgPortalUi.Click(DialogButton(d, "Save"));
            Ui.Pump(200);
            OrgPortalUi.ThrowPending();
            return text;
        }

        [Fact]
        public void Save_stops_at_the_first_problem_and_says_which_rule()
        {
            Ui.Run(() =>
            {
                var rules = new List<FenceRule>
                {
                    new() { Kind = RuleKind.Folder, TargetFence = "Folders" },
                    new() { Kind = RuleKind.Extensions, Extensions = { ".png" }, TargetFence = "Pictures" },
                };
                var dlg = new RulesDialog(rules, true, new string[0]);
                var result = Run(dlg, d =>
                {
                    var rows = Rows(d);
                    rows[1].Target = "   ";
                    rows[0].Target = " ";
                    Assert.True(SaveExpectingProblem(d) == "Auto-organize rules|Rule 1 needs a fence to put items in.",
                                "ORG-030 the first problem, by number");
                    Assert.True(d.IsVisible && d.Rules.Count == 0, "ORG-030 the dialog stays open, nothing saved");
                    rows[0].Target = "Folders";
                    Assert.True(SaveExpectingProblem(d) == "Auto-organize rules|Rule 2 needs a fence to put items in.",
                                "ORG-030 a blank fence after trimming");
                    rows[1].Target = "Pictures";

                    rows[1].ValueText = " *. , ;";
                    Assert.True(SaveExpectingProblem(d) == "Auto-organize rules|Rule 2 needs at least one file type, like .png or .pdf.",
                                "ORG-031 no file type left");

                    rows[1].Kind = RuleKind.NamePattern;
                    rows[1].ValueText = " ;, ";
                    Assert.True(SaveExpectingProblem(d) == "Auto-organize rules|Rule 2 needs at least one name, like invoice* or screenshot*.",
                                "ORG-032 no pattern");

                    rows[1].Kind = RuleKind.OlderThan;
                    foreach (var bad in new[] { "0", "-3", "abc", "" })
                    {
                        rows[1].ValueText = bad;
                        Assert.True(SaveExpectingProblem(d) == "Auto-organize rules|Rule 2 needs a number of days, like 30.",
                                    $"ORG-033 days “{bad}” isn't a number above 0");
                    }
                    rows[1].Kind = RuleKind.LargerThan;
                    rows[1].ValueText = "0";
                    Assert.True(SaveExpectingProblem(d) == "Auto-organize rules|Rule 2 needs a size in MB, like 100.",
                                "ORG-033 MB must be above 0");
                    Assert.True(d.IsVisible && d.Rules.Count == 0, "ORG-030 still open, still nothing saved");
                    d.DialogResult = false;
                });
                Assert.False(result == true, "ORG-030 never saved");
            });
        }

        [Fact]
        public void Saved_rules_keep_their_order_and_only_what_their_kind_uses()
        {
            Ui.Run(() =>
            {
                var dlg = new RulesDialog(new List<FenceRule>(), autoOrganize: false, new string[0]);
                var result = Run(dlg, d =>
                {
                    var rows = Rows(d);
                    rows.Add(new RulesDialog.RuleRow { Kind = RuleKind.Extensions, ValueText = "PNG, *.Jpg", Target = "  Pictures " });
                    rows.Add(new RulesDialog.RuleRow { Kind = RuleKind.NamePattern, ValueText = "  invoice* ", Target = "Paperwork" });
                    rows.Add(new RulesDialog.RuleRow { Kind = RuleKind.OlderThan, ValueText = " " + 2.5.ToString(CultureInfo.CurrentCulture) + " ", Target = "Archive" });
                    rows.Add(new RulesDialog.RuleRow { Kind = RuleKind.LargerThan, ValueText = "100", Target = "Big" });
                    rows.Add(new RulesDialog.RuleRow { Kind = RuleKind.Folder, ValueText = "junk", Target = "Folders" });
                    d.ChkAutoOrganize.IsChecked = true;
                    OrgPortalUi.Click(DialogButton(d, "Save"));
                });
                OrgPortalUi.ThrowPending();
                Assert.True(result == true, "ORG-034 a valid list saves");
                var r = dlg.Rules;
                Assert.True(r.Select(x => x.TargetFence).SequenceEqual(new[] { "Pictures", "Paperwork", "Archive", "Big", "Folders" }),
                            "ORG-034 the dialog's order, fence names trimmed");
                Assert.True(r[0].Extensions.SequenceEqual(new[] { ".png", ".jpg" }) && r[0].Pattern == "" && r[0].Amount == 0,
                            "ORG-031 ORG-034 a file-type rule keeps its normalized types only");
                Assert.True(r[1].Pattern == "invoice*" && r[1].Extensions.Count == 0 && r[1].Amount == 0, "ORG-032 ORG-034 the trimmed pattern only");
                Assert.True(r[2].Amount == 2.5 && r[2].Pattern == "" && r[2].Extensions.Count == 0, "ORG-033 ORG-034 part days as the region writes them");
                Assert.True(r[3].Amount == 100, "ORG-034 the MB");
                Assert.True(r[4].Pattern == "" && r[4].Extensions.Count == 0 && r[4].Amount == 0 && r[4].Kind == RuleKind.Folder,
                            "ORG-034 a folder rule stores no value");
                Assert.True(dlg.AutoOrganize && !dlg.ApplyNow, "ORG-035 Save hands back the box; it doesn't sort");

                var apply = new RulesDialog(new List<FenceRule> { new() { Kind = RuleKind.Any, TargetFence = "X" } }, false, new string[0]);
                var applied = Run(apply, d => OrgPortalUi.Click(DialogButton(d, "Save & sort Desktop fence now")));
                Assert.True(applied == true && apply.ApplyNow && apply.Rules.Count == 1 && !apply.AutoOrganize,
                            "ORG-036 Save & sort saves the same way and asks for the sort");
            });
        }

        // ================= The app, in a sandbox =================

        private static object Fence(string name, params string[] items) =>
            new { Name = name, ItemPaths = items, Left = 120, Top = 120, Width = 400, Height = 240 };

        [Fact]
        public void With_auto_organize_on_new_desktop_items_go_where_the_rules_say()
        {
            var (sandbox, desktop, data) = OrgPortalUi.NewSandbox();
            var notes = Path.Combine(desktop, "Notes.txt");
            File.WriteAllText(notes, "x");
            var pictures = Ui.TempFolder();
            OrgPortalUi.WriteConfig(data, new
            {
                Fences = new object[]
                {
                    Fence("Work", notes),
                    new { Name = "Pictures", IsPortal = true, FolderPath = pictures, Left = 600, Top = 120, Width = 300, Height = 200 },
                },
                Options = new { CheckForUpdates = false, DesktopTakenOver = true, AutoOrganize = true },
                Rules = new object[]
                {
                    new { Kind = "Extensions", Extensions = new[] { ".png" }, TargetFence = "Pictures" },
                    new { Kind = "NamePattern", Pattern = "invoice", TargetFence = "WORK" },
                },
            });

            using var app = OrgPortalUi.Start(sandbox);
            try
            {
                var work = OrgPortalUi.WaitForWindow(app.Id, "Work fence");
                OrgPortalUi.WaitForWindow(app.Id, "Pictures folder portal");
                File.WriteAllText(Path.Combine(desktop, "Photo.PNG"), "x");
                File.WriteAllText(Path.Combine(desktop, "Invoice 7.txt"), "x");
                File.WriteAllText(Path.Combine(desktop, "Plan.md"), "x");
                File.WriteAllText(Path.Combine(desktop, "download.tmp"), "x"); // never shown, so in no fence
                Thread.Sleep(1000);
                File.Move(Path.Combine(desktop, "download.tmp"), Path.Combine(desktop, "Saved.png"));

                var made = OrgPortalUi.WaitForWindow(app.Id, "Pictures fence");
                Assert.True(OrgPortalUi.WaitForTiles(made, "Pictures", n => n.Contains("Photo.PNG")),
                            "ORG-040 PORTAL-072 the .png goes to a new Pictures fence, not the Pictures portal");
                Assert.True(OrgPortalUi.WaitForTiles(made, "Pictures", n => n.SequenceEqual(new[] { "Photo.PNG", "Saved.png" })),
                            "ORG-040 a file renamed into place from outside any fence is routed too");
                Assert.True(OrgPortalUi.WaitForTiles(work, "Work", n => n.Contains("Invoice 7.txt")),
                            "ORG-040 ORG-042 the invoice goes to Work (the rule says WORK: case is ignored)");
                var desk = OrgPortalUi.WaitForWindow(app.Id, "Desktop fence");
                Assert.True(OrgPortalUi.WaitForTiles(desk, "Desktop", n => n.Contains("Plan.md")),
                            "ORG-040 what no rule matches goes to the Desktop fence");

                var saved = OrgPortalUi.QuitAndReadConfig(app, data);
                var fences = saved.GetProperty("Fences").EnumerateArray().ToList();
                var made2 = fences.Single(f => f.GetProperty("Name").GetString() == "Pictures" && !f.GetProperty("IsPortal").GetBoolean());
                Assert.False(made2.TryGetProperty("AutoImportId", out _));
                Assert.True(OrgPortalUi.Near(made2, 80, 80, 420, 260), "ORG-042 a missing fence is made at 80, 80, 420 × 260: " + made2);
                Assert.True(made2.GetProperty("ItemPaths").EnumerateArray().Any(p => p.GetString()!.EndsWith("Photo.PNG")), "ORG-042 and saved");
                Assert.True(fences.Count(f => string.Equals(f.GetProperty("Name").GetString(), "work", StringComparison.OrdinalIgnoreCase)) == 1,
                            "ORG-042 no second Work fence");
            }
            finally { OrgPortalUi.Kill(app); }
        }

        [Fact]
        public void With_auto_organize_off_new_desktop_items_go_to_the_Desktop_fence()
        {
            var (sandbox, desktop, data) = OrgPortalUi.NewSandbox();
            var notes = Path.Combine(desktop, "Notes.txt");
            File.WriteAllText(notes, "x");
            OrgPortalUi.WriteConfig(data, new
            {
                Fences = new[] { Fence("Work", notes) },
                Options = new { CheckForUpdates = false, DesktopTakenOver = true, AutoOrganize = false },
                Rules = new object[] { new { Kind = "Any", TargetFence = "Pictures" } },
            });

            using var app = OrgPortalUi.Start(sandbox);
            try
            {
                OrgPortalUi.WaitForWindow(app.Id, "Work fence");
                File.WriteAllText(Path.Combine(desktop, "Photo.png"), "x");
                var desk = OrgPortalUi.WaitForWindow(app.Id, "Desktop fence");
                Assert.True(OrgPortalUi.WaitForTiles(desk, "Desktop", n => n.Contains("Photo.png")), "ORG-041 into the Desktop fence");
                Assert.True(OrgPortalUi.FindWindow(app.Id, "Pictures fence") == null, "ORG-041 the rules aren't used");
            }
            finally { OrgPortalUi.Kill(app); }
        }

        [Fact]
        public void Before_the_takeover_new_items_go_nowhere()
        {
            var (sandbox, desktop, data) = OrgPortalUi.NewSandbox();
            OrgPortalUi.WriteConfig(data, new
            {
                Fences = new object[0],
                Options = new { CheckForUpdates = false, DesktopTakenOver = false, AutoOrganize = true },
                Rules = new object[] { new { Kind = "Any", TargetFence = "Documents" } },
            });

            using var app = OrgPortalUi.Start(sandbox);
            try
            {
                OrgPortalUi.WaitForWindow(app.Id, "Pickets");
                File.WriteAllText(Path.Combine(desktop, "Plan.md"), "x");
                Thread.Sleep(3000);
                Assert.True(OrgPortalUi.FindWindow(app.Id, "Documents fence") == null && OrgPortalUi.FindWindow(app.Id, "Desktop fence") == null,
                            "ORG-043 no fence takes the new item before the takeover");
            }
            finally { OrgPortalUi.Kill(app); }
        }

        [Fact]
        public void Save_and_sort_moves_Desktop_fence_items_where_the_rules_say()
        {
            var (sandbox, desktop, data) = OrgPortalUi.NewSandbox();
            string Item(string name) { var p = Path.Combine(desktop, name); File.WriteAllText(p, "x"); return p; }
            const string thisPc = "shell:::{20D04FE0-3AEA-1069-A2D8-08002B30309D}";
            OrgPortalUi.WriteConfig(data, new
            {
                Fences = new[] { Fence("Desktop", Item("a.png"), Item("b.txt"), Item("c.doc"), thisPc) },
                Options = new { CheckForUpdates = false, DesktopTakenOver = true, AutoOrganize = false },
                Rules = new object[]
                {
                    new { Kind = "Extensions", Extensions = new[] { ".png" }, TargetFence = "Pictures" },
                    new { Kind = "NamePattern", Pattern = "b.txt", TargetFence = "desktop" },
                    new { Kind = "Any", TargetFence = "Rest" },
                },
            });

            using var app = OrgPortalUi.Start(sandbox);
            try
            {
                var main = OrgPortalUi.WaitForWindow(app.Id, "Pickets");
                var desk = OrgPortalUi.WaitForWindow(app.Id, "Desktop fence");
                OrgPortalUi.OpenSettings(main);

                OrgPortalUi.Click(main, "Edit rules…");
                var rules = OrgPortalUi.Retry(() => OrgPortalUi.FindWindow(app.Id, "Auto-organize rules"), 15000);
                Assert.True(rules.Current.Name == "Auto-organize rules", "ORG-020 Settings → Edit rules… opens the rules dialog");
                var box = OrgPortalUi.Retry(() => rules.FindFirst(TreeScope.Descendants, new PropertyCondition(AutomationElement.NameProperty,
                    "Auto-organize new desktop items using these rules")));
                ((TogglePattern)box.GetCurrentPattern(TogglePattern.Pattern)).Toggle();
                OrgPortalUi.Click(rules, "Save & sort Desktop fence now");
                Assert.True(OrgPortalUi.MessageAndOk(app.Id, "Moved") == "Moved 2 item(s) out of the Desktop fence into 2 fence(s).",
                            "ORG-051 says how many moved where");

                var pictures = OrgPortalUi.WaitForWindow(app.Id, "Pictures fence");
                var rest = OrgPortalUi.WaitForWindow(app.Id, "Rest fence");
                Assert.True(OrgPortalUi.TileNames(pictures, "Pictures").SequenceEqual(new[] { "a.png" }), "ORG-050 a.png to Pictures");
                Assert.True(OrgPortalUi.TileNames(rest, "Rest").SequenceEqual(new[] { "c.doc" }), "ORG-050 c.doc to Rest");
                Assert.True(OrgPortalUi.WaitForTiles(desk, "Desktop", n => n.Length == 2 && n.Contains("b.txt") && n.Contains("This PC")),
                            "ORG-050 an item whose rule names the Desktop fence (any case) and This PC stay");

                OrgPortalUi.Click(main, "Edit rules…");
                rules = OrgPortalUi.Retry(() => OrgPortalUi.FindWindow(app.Id, "Auto-organize rules"), 15000);
                OrgPortalUi.Click(rules, "Save & sort Desktop fence now");
                Assert.True(OrgPortalUi.MessageAndOk(app.Id, "Nothing") == "Nothing in the Desktop fence matched a rule.",
                            "ORG-051 nothing left to move");

                var saved = OrgPortalUi.QuitAndReadConfig(app, data);
                Assert.True(saved.GetProperty("Options").GetProperty("AutoOrganize").GetBoolean(), "ORG-035 the box is saved");
                var first = saved.GetProperty("Rules")[0];
                Assert.True(first.GetProperty("Kind").GetString() == "Extensions" && first.GetProperty("Extensions")[0].GetString() == ".png" &&
                            first.GetProperty("TargetFence").GetString() == "Pictures", "ORG-012 ORG-035 rules saved with their kind by name: " + first);
                Assert.True(saved.GetProperty("Rules")[1].GetProperty("Pattern").GetString() == "b.txt" &&
                            saved.GetProperty("Rules")[1].GetProperty("Kind").GetString() == "NamePattern" &&
                            saved.GetProperty("Rules")[2].GetProperty("Kind").GetString() == "Any", "ORG-012 every kind by name, with its pattern");
                Assert.True(saved.GetProperty("Rules")[0].TryGetProperty("Amount", out _), "ORG-012 the number is stored as Amount");
                Assert.True(OrgPortalUi.LayoutNames(data).Contains("Before sorting the Desktop fence"), "ORG-036 the layout is saved first");
            }
            finally { OrgPortalUi.Kill(app); }
        }

        [Fact]
        public void Without_a_Desktop_fence_sorting_does_nothing()
        {
            var (sandbox, _, data) = OrgPortalUi.NewSandbox();
            OrgPortalUi.WriteConfig(data, new
            {
                Fences = new object[]
                {
                    new { Name = "Work", ItemPaths = new string[0], Left = 120, Top = 120, Width = 300, Height = 200 },
                    new { Name = "Box", IsPortal = true, FolderPath = Ui.TempFolder(), Left = 500, Top = 120, Width = 300, Height = 200 },
                    new { Name = "PC", IsMonitor = true, Left = 120, Top = 400, Width = 300, Height = 200 },
                },
                Options = new { CheckForUpdates = false, DesktopTakenOver = false },
                Rules = new object[] { new { Kind = "Any", TargetFence = "Rest" } },
            });
            using var app = OrgPortalUi.Start(sandbox);
            try
            {
                var main = OrgPortalUi.WaitForWindow(app.Id, "Pickets");
                OrgPortalUi.WaitForWindow(app.Id, "Box folder portal");
                OrgPortalUi.OpenSettings(main);
                OrgPortalUi.Click(main, "Edit rules…");
                var rules = OrgPortalUi.Retry(() => OrgPortalUi.FindWindow(app.Id, "Auto-organize rules"), 15000);
                OrgPortalUi.Click(rules, "▾");
                var offered = OrgPortalUi.Retry(() =>
                {
                    var items = AutomationElement.RootElement.FindAll(TreeScope.Children, new PropertyCondition(AutomationElement.ProcessIdProperty, app.Id))
                        .Cast<AutomationElement>().SelectMany(w => w.FindAll(TreeScope.Descendants,
                            new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.MenuItem)).Cast<AutomationElement>())
                        .ToList();
                    return items.Count > 0 ? items : null;
                });
                var names = offered.Select(m => m.Current.Name).ToArray();
                Assert.True(names.SequenceEqual(new[] { "Work" }), "ORG-024 only fences that hold desktop items: " + string.Join(", ", names));
                ((InvokePattern)offered[0].GetCurrentPattern(InvokePattern.Pattern)).Invoke(); // picks it, closing the menu
                OrgPortalUi.Click(rules, "Save & sort Desktop fence now");
                Thread.Sleep(2500);
                Assert.True(OrgPortalUi.FindMessage(app.Id) == null, "ORG-052 no message");
                Assert.True(OrgPortalUi.FindWindow(app.Id, "Rest fence") == null && OrgPortalUi.FindWindow(app.Id, "Desktop fence") == null,
                            "ORG-052 no fence is made");
            }
            finally { OrgPortalUi.Kill(app); }
        }

        [Fact]
        public void Auto_import_sorts_the_desktop_into_Apps_and_Documents()
        {
            var (sandbox, desktop, data) = OrgPortalUi.NewSandbox();
            var notes = Path.Combine(desktop, "Notes.txt");
            File.WriteAllText(notes, "x");
            File.WriteAllText(Path.Combine(desktop, "Setup.exe"), "x");
            File.WriteAllText(Path.Combine(desktop, "Site.url"), "[InternetShortcut]\r\nURL=https://example.invalid/\r\n");
            Directory.CreateDirectory(Path.Combine(desktop, "Projects"));
            Directory.CreateDirectory(Path.Combine(desktop, "Tools.exe"));
            OrgPortalUi.WriteConfig(data, new
            {
                Fences = new object[]
                {
                    Fence("Work", notes),
                    new { Name = "APPS", ItemPaths = new string[0], Left = 300, Top = 300, Width = 400, Height = 240, Closed = true },
                },
                Options = new { CheckForUpdates = false, DesktopTakenOver = true },
                Rules = new object[] { new { Kind = "Any", TargetFence = "Elsewhere" } },
            });

            using var app = OrgPortalUi.Start(sandbox);
            try
            {
                var main = OrgPortalUi.WaitForWindow(app.Id, "Pickets");
                OrgPortalUi.WaitForWindow(app.Id, "Work fence");
                OrgPortalUi.ClickTile(main, "Auto-import desktop");
                var text = OrgPortalUi.MessageAndOk(app.Id, "Auto-import");
                Assert.True(text == "Auto-import complete.\n\nApps: 2\nDocuments: 3\nSystem: 0", "ORG-060 ORG-064 the counts: " + text);
                var apps = OrgPortalUi.WaitForWindow(app.Id, "APPS fence");
                Assert.True(OrgPortalUi.WaitForTiles(apps, "APPS", n => n.Length == 2), "ORG-062 the closed APPS fence opens again with the apps");

                var saved = OrgPortalUi.QuitAndReadConfig(app, data);
                var fences = saved.GetProperty("Fences").EnumerateArray().ToDictionary(f => f.GetProperty("Name").GetString()!, f => f);
                // ORG-068 only the fence Auto-Import actually created gets an ID
                Assert.Equal("Documents", fences["Documents"].GetProperty("AutoImportId").GetString());
                Assert.False(fences["APPS"].TryGetProperty("AutoImportId", out _));
                string[] Items(string fence) => fences[fence].GetProperty("ItemPaths").EnumerateArray().Select(p => Path.GetFileName(p.GetString()!)).OrderBy(n => n).ToArray();
                Assert.True(Items("APPS").SequenceEqual(new[] { "Setup.exe", "Site.url" }),
                            "ORG-060 programs and web links are apps, a folder named like a program isn't: " + string.Join(", ", Items("APPS")));
                Assert.True(Items("Documents").SequenceEqual(new[] { "Notes.txt", "Projects", "Tools.exe" }), "ORG-060 everything else, every folder too");
                Assert.True(Items("Work").Length == 0, "ORG-063 Notes.txt left Work");
                Assert.True(OrgPortalUi.Near(fences["APPS"], 300, 300, 400, 240) && !fences["APPS"].GetProperty("Closed").GetBoolean(),
                            "ORG-062 an existing fence (any case) stays where it is and is open");
                Assert.True(OrgPortalUi.Near(fences["Documents"], 520, 80, 420, 260), "ORG-062 Documents is made at 520, 80: " + fences["Documents"]);
                Assert.True(!fences.ContainsKey("System") && !fences.ContainsKey("Apps") && !fences.ContainsKey("Elsewhere"),
                            "ORG-060 ORG-062 no rules, no second Apps, no empty System fence");
                Assert.True(OrgPortalUi.LayoutNames(data).Contains("Before Auto-Import"), "ORG-064 the layout is saved first");
            }
            finally { OrgPortalUi.Kill(app); }
        }

        [Fact]
        public void Auto_import_with_an_empty_desktop_says_so_and_changes_nothing()
        {
            var (sandbox, _, data) = OrgPortalUi.NewSandbox();
            OrgPortalUi.WriteConfig(data, new { Fences = new object[0], Options = new { CheckForUpdates = false } });
            using var app = OrgPortalUi.Start(sandbox);
            try
            {
                var main = OrgPortalUi.WaitForWindow(app.Id, "Pickets");
                OrgPortalUi.ClickTile(main, "Auto-import desktop");
                Assert.True(OrgPortalUi.MessageAndOk(app.Id, "No desktop") == "No desktop items were found to organize.", "ORG-065 the message");
                var saved = OrgPortalUi.QuitAndReadConfig(app, data);
                Assert.True(saved.GetProperty("Fences").GetArrayLength() == 0 && OrgPortalUi.LayoutNames(data).Count == 0,
                            "ORG-065 no fence, no layout saved");
            }
            finally { OrgPortalUi.Kill(app); }
        }

        [Fact]
        public void Recent_files_adds_a_portal_of_the_Recent_folder()
        {
            var recent = Environment.GetFolderPath(Environment.SpecialFolder.Recent);
            Assert.True(Directory.Exists(recent), "Windows' Recent folder is missing on this PC");
            var (sandbox, _, data) = OrgPortalUi.NewSandbox();
            OrgPortalUi.WriteConfig(data, new { Fences = new object[0], Options = new { CheckForUpdates = false } });
            using var app = OrgPortalUi.Start(sandbox);
            try
            {
                var main = OrgPortalUi.WaitForWindow(app.Id, "Pickets");
                OrgPortalUi.ClickTile(main, "Recent files");
                OrgPortalUi.WaitForWindow(app.Id, "Recent files folder portal");
                OrgPortalUi.ClickTile(main, "Recent files");
                OrgPortalUi.WaitForWindow(app.Id, "Recent files (2) folder portal");
                Thread.Sleep(1000);

                var saved = OrgPortalUi.QuitAndReadConfig(app, data);
                var fences = saved.GetProperty("Fences").EnumerateArray().ToList();
                Assert.True(fences.Select(f => f.GetProperty("Name").GetString()).SequenceEqual(new[] { "Recent files", "Recent files (2)" }),
                            "ORG-070 PORTAL-002 named Recent files, then Recent files (2)");
                foreach (var f in fences)
                {
                    Assert.True(f.GetProperty("IsPortal").GetBoolean() &&
                                string.Equals(f.GetProperty("FolderPath").GetString(), recent, StringComparison.OrdinalIgnoreCase),
                                "ORG-070 PORTAL-003 a portal of the Recent folder, saved as such: " + f);
                    Assert.True(f.GetProperty("Sort").GetString() == "DateModified" && f.GetProperty("View").GetString() == "List",
                                "ORG-070 newest first, as a list");
                    Assert.True(f.GetProperty("PortalFilter").GetString() == "*.lnk" && f.GetProperty("PortalMaxItems").GetInt32() == 30,
                                "ORG-071 shortcuts only, at most 30");
                    Assert.True(Math.Abs(f.GetProperty("Width").GetDouble() - 440) < 2 && Math.Abs(f.GetProperty("Height").GetDouble() - 320) < 2,
                                "PORTAL-003 440 × 320: " + f);
                }
            }
            finally { OrgPortalUi.Kill(app); }
        }
    }

    /// <summary>Helpers for the ORG and PORTAL spec UI tests: popups and dialogs in this process,
    /// and the sandboxed app through UI Automation.</summary>
    internal static class OrgPortalUi
    {
        // ---------- in this process ----------

        public static IEnumerable<T> Descendants<T>(DependencyObject root) where T : DependencyObject
        {
            var stack = new Stack<DependencyObject>();
            stack.Push(root);
            while (stack.Count > 0)
            {
                var d = stack.Pop();
                if (d is T t) yield return t;
                if (d is Visual or System.Windows.Media.Media3D.Visual3D)
                    for (int i = VisualTreeHelper.GetChildrenCount(d) - 1; i >= 0; i--) stack.Push(VisualTreeHelper.GetChild(d, i));
            }
        }

        public static IEnumerable<Visual> Roots() =>
            PresentationSource.CurrentSources.OfType<PresentationSource>()
                .Where(s => s.CheckAccess() && !s.IsDisposed && s.RootVisual != null)
                .Select(s => s.RootVisual).ToList();

        public static void Click(ButtonBase b) { b.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent, b)); Ui.Pump(50); }

        public static void Click(MenuItem m) { m.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent, m)); Ui.Pump(50); }

        /// <summary>The items of the open popup menu that has an item called <paramref name="header"/>.</summary>
        public static List<MenuItem> WaitForMenu(string header)
        {
            List<MenuItem>? items = null;
            Ui.WaitUntil(() =>
            {
                foreach (var root in Roots().Where(r => r is not Window))
                {
                    var found = Descendants<MenuItem>(root).ToList();
                    if (found.Any(m => Equals(m.Header, header))) { items = found; return true; }
                }
                return false;
            });
            return items ?? throw new Exception($"No menu with “{header}” opened.");
        }

        public static void CloseMenus()
        {
            foreach (var root in Roots().Where(r => r is not Window))
                foreach (var menu in Descendants<ContextMenu>(root)) menu.IsOpen = false;
            Ui.Pump(100);
        }

        private static Exception? _pending;

        /// <summary>Runs <paramref name="script"/> once a window of type T (or <paramref name="which"/>)
        /// is on screen; call before the code that shows it (and blocks), then <see cref="ThrowPending"/>.</summary>
        public static void WhenShown<T>(Action<T> script, T? which = null) where T : Window
        {
            Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.Background, new Action(() =>
            {
                T? w = null;
                if (!Ui.WaitUntil(() => (w = which ?? Roots().OfType<T>().FirstOrDefault()) is { IsLoaded: true, IsVisible: true }, 10000))
                {
                    _pending ??= new TimeoutException(typeof(T).Name + " didn't show.");
                    return;
                }
                Ui.Pump(100);
                try { script(w!); }
                catch (Exception e)
                {
                    _pending ??= e;
                    try { w!.Close(); } catch { /* already closing */ }
                }
            }));
        }

        public static void ThrowPending()
        {
            var e = _pending;
            _pending = null;
            if (e != null) System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(e).Throw();
        }

        // ---------- the app in a sandbox ----------

        public static (string Sandbox, string Desktop, string Data) NewSandbox()
        {
            var sandbox = Ui.TempFolder();
            var desktop = Directory.CreateDirectory(Path.Combine(sandbox, "Desktop")).FullName;
            var data = Directory.CreateDirectory(Path.Combine(sandbox, "AppData")).FullName;
            return (sandbox, desktop, data);
        }

        public static void WriteConfig(string data, object config) =>
            File.WriteAllText(Path.Combine(data, "config.json"), JsonSerializer.Serialize(config));

        public static Process Start(string sandbox)
        {
            var start = new ProcessStartInfo(PicketsExe()) { UseShellExecute = false };
            start.Environment["PICKETS_SANDBOX"] = sandbox;
            return Process.Start(start)!;
        }

        public static void Kill(Process app)
        {
            try { if (!app.HasExited) app.Kill(); } catch { /* gone */ }
            Ui.DeleteTempFolders();
        }

        /// <summary>Close the Pickets window (which quits), then read what it saved.</summary>
        public static JsonElement QuitAndReadConfig(Process app, string data)
        {
            var main = WaitForWindow(app.Id, "Pickets");
            ((WindowPattern)main.GetCurrentPattern(WindowPattern.Pattern)).Close();
            Assert.True(app.WaitForExit(20000), "Pickets didn't quit after its window was closed.");
            using var doc = JsonDocument.Parse(File.ReadAllText(Path.Combine(data, "config.json")));
            return doc.RootElement.Clone();
        }

        public static List<string> LayoutNames(string data)
        {
            var dir = Path.Combine(data, "layouts");
            if (!Directory.Exists(dir)) return new List<string>();
            return Directory.EnumerateFiles(dir, "*.json")
                .Select(f => { using var d = JsonDocument.Parse(File.ReadAllText(f)); return d.RootElement.GetProperty("Name").GetString() ?? ""; })
                .ToList();
        }

        public static bool Near(JsonElement fence, double left, double top, double width, double height) =>
            Math.Abs(fence.GetProperty("Left").GetDouble() - left) < 2 && Math.Abs(fence.GetProperty("Top").GetDouble() - top) < 2 &&
            Math.Abs(fence.GetProperty("Width").GetDouble() - width) < 2 && Math.Abs(fence.GetProperty("Height").GetDouble() - height) < 2;

        public static void OpenSettings(AutomationElement main)
        {
            var settings = Retry(() => main.FindFirst(TreeScope.Descendants, new AndCondition(
                new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.RadioButton),
                new PropertyCondition(AutomationElement.NameProperty, "Settings"))));
            ((SelectionItemPattern)settings.GetCurrentPattern(SelectionItemPattern.Pattern)).Select();
        }

        /// <summary>A window of the app by name, top-level or owned by another of its windows.</summary>
        public static AutomationElement? FindWindow(int processId, string name, Func<AutomationElement, bool>? where = null)
        {
            var named = new AndCondition(
                new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Window),
                new PropertyCondition(AutomationElement.NameProperty, name));
            var tops = AutomationElement.RootElement.FindAll(TreeScope.Children,
                new PropertyCondition(AutomationElement.ProcessIdProperty, processId)).Cast<AutomationElement>().ToList();
            return tops.Where(t => t.Current.Name == name)
                       .Concat(tops.SelectMany(t => t.FindAll(TreeScope.Descendants, named).Cast<AutomationElement>()))
                       .FirstOrDefault(w => where == null || where(w));
        }

        /// <summary>An open message box of the app (title any), or null.</summary>
        public static AutomationElement? FindMessage(int processId, string? startsWith = null)
        {
            var windows = AutomationElement.RootElement.FindAll(TreeScope.Children,
                new PropertyCondition(AutomationElement.ProcessIdProperty, processId)).Cast<AutomationElement>().ToList();
            var all = windows.Concat(windows.SelectMany(t => t.FindAll(TreeScope.Descendants,
                new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Window)).Cast<AutomationElement>()));
            foreach (var w in all)
            {
                string help;
                try { help = w.Current.HelpText; } catch (ElementNotAvailableException) { continue; }
                if (!string.IsNullOrEmpty(help) && (startsWith == null || help.StartsWith(startsWith, StringComparison.Ordinal))) return w;
            }
            return null;
        }

        /// <summary>Waits for a message box whose text starts with <paramref name="startsWith"/>,
        /// clicks OK and returns its text (line breaks as \n).</summary>
        public static string MessageAndOk(int processId, string startsWith)
        {
            var box = Retry(() => FindMessage(processId, startsWith), 20000);
            var text = box.Current.HelpText.Replace("\r\n", "\n");
            Click(box, "OK");
            return text;
        }

        public static void Click(AutomationElement window, string button)
        {
            var found = Retry(() => window.FindFirst(TreeScope.Descendants, new AndCondition(
                new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Button),
                new PropertyCondition(AutomationElement.NameProperty, button))));
            ((InvokePattern)found.GetCurrentPattern(InvokePattern.Pattern)).Invoke();
        }

        /// <summary>A Home page tile: its name is its title followed by its description.</summary>
        public static void ClickTile(AutomationElement main, string title)
        {
            var found = Retry(() => main.FindAll(TreeScope.Descendants,
                    new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Button)).Cast<AutomationElement>()
                .FirstOrDefault(b => b.Current.Name.StartsWith(title + " ", StringComparison.Ordinal)));
            ((InvokePattern)found.GetCurrentPattern(InvokePattern.Pattern)).Invoke();
        }

        public static string[] TileNames(AutomationElement fenceWindow, string listName)
        {
            var list = Retry(() => fenceWindow.FindFirst(TreeScope.Descendants, new AndCondition(
                new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.List),
                new PropertyCondition(AutomationElement.NameProperty, listName))));
            return Retry(() =>
            {
                var names = list.FindAll(TreeScope.Children,
                    new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.ListItem))
                    .Cast<AutomationElement>().Select(e => e.Current.Name).ToArray();
                return names.Length > 0 ? names : null;
            });
        }

        public static bool WaitForTiles(AutomationElement fenceWindow, string listName, Func<string[], bool> ok)
        {
            var until = DateTime.UtcNow.AddSeconds(15);
            while (DateTime.UtcNow < until)
            {
                try { if (ok(TileNames(fenceWindow, listName))) return true; }
                catch (TimeoutException) { /* still empty */ }
                catch (ElementNotAvailableException) { /* changed under us */ }
                Thread.Sleep(250);
            }
            return false;
        }

        public static AutomationElement WaitForWindow(int processId, string name) =>
            Retry(() => FindWindow(processId, name), timeoutMs: 30000)
            ?? throw new Exception($"No window called “{name}” appeared.");

        public static T Retry<T>(Func<T?> attempt, int timeoutMs = 10000) where T : class
        {
            var until = DateTime.UtcNow.AddMilliseconds(timeoutMs);
            while (true)
            {
                try { if (attempt() is T found) return found; }
                catch (ElementNotAvailableException) { /* the UI changed under us; look again */ }
                if (DateTime.UtcNow > until) throw new TimeoutException("Gave up waiting for the UI.");
                Thread.Sleep(200);
            }
        }

        // The app as built next to these tests (same configuration).
        private static string PicketsExe()
        {
            var here = AppContext.BaseDirectory;
            var dir = new DirectoryInfo(here);
            while (dir != null && !File.Exists(Path.Combine(dir.FullName, "Pickets.sln"))) dir = dir.Parent;
            if (dir == null) throw new FileNotFoundException("Couldn't find the repository root from " + here);
            var config = new DirectoryInfo(here.TrimEnd('\\')).Parent!.Name;
            var exe = Path.Combine(dir.FullName, "Pickets", "bin", config, "net8.0-windows", "Pickets.exe");
            if (!File.Exists(exe)) throw new FileNotFoundException("Build Pickets first.", exe);
            return exe;
        }
    }
}
