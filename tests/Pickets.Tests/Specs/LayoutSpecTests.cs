using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using System.Threading;
using System.Windows;
using Pickets.Services;
using Xunit;

using WinForms = System.Windows.Forms;

namespace Pickets.Tests.Specs
{
    public class LayoutSpecTests : IDisposable
    {
        private readonly string _dir = CfgSpecKit.TempDir();
        public void Dispose() => CfgSpecKit.Delete(_dir);


        // ----- Saved layouts (saving and listing touch the settings folder: see tests/Pickets.UiTests/Specs) -----

        [Theory]
        [InlineData(1, "1 fence")]
        [InlineData(2, "2 fences")]
        [InlineData(0, "0 fences")]
        public void The_layout_details_count_fences_in_plain_english(int n, string expected) =>
            // LAYOUT-004 "1 fence" or "<n> fences"
            Assert.Equal(expected, LayoutSnapshots.FenceCount(n));

        [Fact]
        public void A_saved_layout_is_a_full_copy_that_shares_nothing()
        {
            var fence = new FenceModel
            {
                Name = "Docs",
                Left = 10,
                Top = 20,
                Width = 300,
                Height = 200,
                ItemPaths = { @"C:\a.txt" },
                Tabs = { new FenceTab { Name = "Work", ItemPaths = { @"C:\a.txt" } } },
                AccentColor = "#112233",
                Glass = true,
                IsPortal = false,
                PortalMaxAgeDays = 7,
                Layouts = { ["0,0,1920,1080"] = new FenceRect { Left = 1, Top = 2, Width = 3, Height = 4 } },
            };
            var copy = Assert.Single(LayoutSnapshots.Clone(new[] { fence }));

            // LAYOUT-002 position, size, items, tabs, styling, portal settings and per-monitor places
            Assert.Equal((10.0, 20.0, 300.0, 200.0), (copy.Left, copy.Top, copy.Width, copy.Height));
            Assert.Equal(new[] { @"C:\a.txt" }, copy.ItemPaths); // LAYOUT-002
            Assert.Equal("Work", copy.Tabs.Single().Name); // LAYOUT-002
            Assert.True(copy.Glass && copy.AccentColor == "#112233" && copy.PortalMaxAgeDays == 7, "LAYOUT-002 styling and portal settings are copied");
            Assert.Equal(4, copy.Layouts["0,0,1920,1080"].Height); // LAYOUT-002

            fence.Tabs[0].ItemPaths.Add(@"C:\b.txt");
            fence.Layouts["0,0,1920,1080"].Height = 99;
            Assert.True(copy.Tabs[0].ItemPaths.Count == 1 && copy.Layouts["0,0,1920,1080"].Height == 4,
                        "LAYOUT-002 later changes to the fences on screen don't alter the copy");
        }

        // ----- Export and import -----

        [Fact]
        public void An_exported_file_holds_the_fences_rules_and_this_PCs_folders()
        {
            var file = Path.Combine(_dir, "Pickets layout 2026-12-03.json");
            LayoutSnapshots.Export(file,
                new[] { new FenceModel { Name = "Apps", ItemPaths = { @"C:\x.exe" } } },
                new[] { new FenceRule { Kind = RuleKind.Executable, TargetFence = "Apps" } });

            var text = File.ReadAllText(file);
            using var doc = JsonDocument.Parse(text);
            var root = doc.RootElement;
            Assert.Equal("Pickets layout 2026-12-03", root.GetProperty("Name").GetString()); // LAYOUT-021 the name is the file name without .json
            Assert.Equal("Apps", root.GetProperty("Fences")[0].GetProperty("Name").GetString()); // LAYOUT-021 the fences
            Assert.Equal("Executable", root.GetProperty("Rules")[0].GetProperty("Kind").GetString()); // LAYOUT-021 the rules, enums as names
            Assert.Equal(Sandbox.UserDesktop, root.GetProperty("DesktopFolder").GetString()); // LAYOUT-021 this PC's desktop folder
            // LAYOUT-021 this user's profile folder
            Assert.Equal(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), root.GetProperty("ProfileFolder").GetString());
            Assert.True(text.Contains("\n  \"Name\""), "LAYOUT-021 the file is indented JSON");
        }

        [Theory]
        [InlineData("""{ "Name": "x" }""")]
        [InlineData("""{ "Name": "x", "Fences": [] }""")]
        [InlineData("""{ "Name": "x", "Fences": [ null, null ] }""")]
        [InlineData("null")]
        public void A_file_without_fences_is_not_a_layout(string json)
        {
            var file = Path.Combine(_dir, "bad.json");
            File.WriteAllText(file, json);
            var e = Assert.Throws<InvalidDataException>(() => LayoutSnapshots.Import(file));
            Assert.Equal("This file doesn't contain a Pickets layout.", e.Message); // LAYOUT-022
        }

        [Fact]
        public void A_file_that_is_not_json_fails_and_a_nameless_layout_takes_the_file_name()
        {
            var junk = Path.Combine(_dir, "junk.json");
            File.WriteAllText(junk, "PK\u0003\u0004 not a layout");
            Assert.ThrowsAny<JsonException>(() => LayoutSnapshots.Import(junk)); // LAYOUT-022 a file that isn't JSON fails

            var nameless = Path.Combine(_dir, "From the office.json");
            File.WriteAllText(nameless, """{ "Name": "  ", "Fences": [ { "Name": "A" } ] }""");
            Assert.Equal("From the office", LayoutSnapshots.Import(nameless).Name); // LAYOUT-022 a nameless layout takes the file name
        }

        [Fact]
        public void Import_moves_the_desktop_first_then_the_profile_folder()
        {
            var file = Path.Combine(_dir, "other-pc.json");
            File.WriteAllText(file, JsonSerializer.Serialize(new
            {
                Name = "Other PC",
                DesktopFolder = @"C:\Users\zed\OneDrive\Desktop",
                ProfileFolder = @"C:\Users\zed",
                Fences = new object[]
                {
                    new
                    {
                        Name = "Mixed",
                        ItemPaths = new[] { @"c:\users\ZED\onedrive\desktop\a.txt", @"C:\Users\zed\Documents\b.txt", @"E:\Elsewhere\c.txt" },
                        Tabs = new[] { new { Name = "T", ItemPaths = new[] { @"C:\Users\zed\OneDrive\Desktop\a.txt" } } },
                        BackgroundMedia = @"C:\Users\zed\Pictures\bg.jpg",
                    },
                    new { Name = "Downloads", IsPortal = true, FolderPath = @"C:\Users\zed\Downloads" },
                },
            }));

            var snap = LayoutSnapshots.Import(file);
            var me = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            var mixed = snap.Fences[0];
            // LAYOUT-023 the redirected desktop maps onto this PC's desktop (before the profile, ignoring case)
            Assert.Equal(Path.Combine(Sandbox.UserDesktop, "a.txt"), mixed.ItemPaths[0]);
            Assert.Equal(Path.Combine(Sandbox.UserDesktop, "a.txt"), mixed.Tabs[0].ItemPaths[0]); // LAYOUT-023 tab items too
            Assert.Equal(Path.Combine(me, "Documents", "b.txt"), mixed.ItemPaths[1]); // LAYOUT-023 then the profile folder
            Assert.Equal(@"E:\Elsewhere\c.txt", mixed.ItemPaths[2]); // LAYOUT-024 other paths are left alone
            Assert.Equal(Path.Combine(me, "Pictures", "bg.jpg"), mixed.BackgroundMedia); // LAYOUT-023 backgrounds
            Assert.Equal(Path.Combine(me, "Downloads"), snap.Fences[1].FolderPath); // LAYOUT-023 portal folders
        }

        [Fact]
        public void A_trailing_backslash_on_the_old_folder_does_not_matter()
        {
            var fences = new List<FenceModel> { new() { ItemPaths = { @"C:\Users\alice\x.txt", @"C:\Users\alice" } } };
            LayoutSnapshots.RemapPaths(fences, @"C:\Users\alice\", @"D:\Home\bob");
            // LAYOUT-024 a trailing backslash on either folder doesn't matter; the folder itself moves too
            Assert.Equal(new[] { @"D:\Home\bob\x.txt", @"D:\Home\bob" }, fences[0].ItemPaths);
        }

        [Fact]
        public void Network_items_go_and_network_portals_are_listed_but_kept_until_the_user_says_no()
        {
            var snap = new LayoutSnapshots.Snapshot
            {
                Fences =
                {
                    new FenceModel { Name = "Tabs", Tabs = { new FenceTab { Name = "T", ItemPaths = { @"\\nas\s\a.txt", @"C:\b.txt" } } } },
                    new FenceModel { Name = "Nas", IsPortal = true, FolderPath = @"\\?\UNC\nas\photos" },
                },
            };
            LayoutSnapshots.DropNetworkPaths(snap);
            Assert.Equal(new[] { @"C:\b.txt" }, snap.Fences[0].Tabs[0].ItemPaths); // LAYOUT-025 network items in tabs go too
            Assert.Equal(new[] { @"\\?\UNC\nas\photos" }, snap.NetworkFolders); // LAYOUT-025 network portals are listed
            Assert.Equal(2, snap.Fences.Count); // LAYOUT-025 and kept until the user says no
            LayoutSnapshots.RemoveNetworkPortals(snap);
            Assert.Equal(new[] { "Tabs" }, snap.Fences.Select(f => f.Name)); // LAYOUT-025 said no: left out
        }

        [Fact]
        public void Damaged_layouts_get_safe_names_targets_and_numbers()
        {
            var snap = new LayoutSnapshots.Snapshot
            {
                Fences =
                {
                    new FenceModel { Name = null!, ItemPaths = { "", "  ", @"C:\ok.txt" }, Tabs = { null!, new FenceTab { Name = null!, ItemPaths = null! } }, PortalMaxAgeDays = -5 },
                },
                Rules = new List<FenceRule>
                {
                    new() { Kind = RuleKind.OlderThan, Amount = double.NaN, TargetFence = null!, Pattern = null!, Extensions = null! },
                    new() { Kind = RuleKind.LargerThan, Amount = -3 },
                    new() { Kind = RuleKind.OlderThan, Amount = double.PositiveInfinity },
                },
            };
            LayoutSnapshots.FillGaps(snap);
            var f = snap.Fences[0];
            Assert.Equal("", f.Name); // LAYOUT-028 a missing name becomes empty
            Assert.Equal(new[] { @"C:\ok.txt" }, f.ItemPaths); // LAYOUT-028 empty item paths are dropped
            var tab = Assert.Single(f.Tabs); // LAYOUT-028 null tabs are dropped
            Assert.Equal("Tab", tab.Name); // LAYOUT-028 a nameless tab is called Tab
            Assert.Empty(tab.ItemPaths); // LAYOUT-028 a missing list becomes empty
            Assert.Equal(0, f.PortalMaxAgeDays); // LAYOUT-028 day counts are kept between 0 and 36500
            var r = snap.Rules![0];
            Assert.Equal("Documents", r.TargetFence); // LAYOUT-028 a rule without a fence goes to Documents
            Assert.True(r.Pattern == "" && r.Extensions != null, "LAYOUT-028 missing rule fields become empty");
            Assert.Equal(new[] { 0.0, 0.0, 0.0 }, snap.Rules.Select(x => x.Amount)); // LAYOUT-028 NaN, negative and infinite amounts become 0
        }

        [Fact]
        public void Day_counts_stop_at_36500()
        {
            var snap = new LayoutSnapshots.Snapshot
            {
                Fences = { new FenceModel { PortalMaxAgeDays = 40000 } },
                Rules = new List<FenceRule> { new() { Kind = RuleKind.OlderThan, Amount = 36501 }, new() { Kind = RuleKind.OlderThan, Amount = 36500 } },
            };
            LayoutSnapshots.FillGaps(snap);
            Assert.Equal(36500, snap.Fences[0].PortalMaxAgeDays); // LAYOUT-028 at most 36500
            Assert.Equal(new[] { 36500.0, 36500.0 }, snap.Rules!.Select(x => x.Amount)); // LAYOUT-028
        }

        // ----- Every monitor setup -----

        [Fact]
        public void A_monitor_setup_is_named_after_every_monitors_bounds_left_to_right()
        {
            var key = ScreenLayout.CurrentKey();
            var expected = WinForms.Screen.AllScreens.Select(s => s.Bounds).OrderBy(b => b.X).ThenBy(b => b.Y)
                                  .Select(b => $"{b.X},{b.Y},{b.Width},{b.Height}");
            // LAYOUT-030 x,y,width,height per monitor, ordered by left then top, joined with |
            Assert.Equal(string.Join("|", expected), key);
            Assert.Matches(@"^-?\d+,-?\d+,\d+,\d+(\|-?\d+,-?\d+,\d+,\d+)*$", key); // LAYOUT-030
        }

        private static readonly List<Rect> TwoMonitors = new() { new Rect(0, 0, 1920, 1040), new Rect(1920, 0, 1920, 1040) };

        [Fact]
        public void A_title_bar_needs_80_units_across_and_20_down_on_a_work_area()
        {
            var just = new Rect(3760, 500, 400, 300); // 80 of the title bar on the right monitor
            Assert.Equal(just, ScreenLayout.FitOnScreen(just, TwoMonitors)); // LAYOUT-033 80 units across is enough
            var less = new Rect(3761, 500, 400, 300);
            Assert.NotEqual(less, ScreenLayout.FitOnScreen(less, TwoMonitors)); // LAYOUT-033 79 is not

            var low = new Rect(100, 1020, 400, 300); // 20 of the title bar's height on screen
            Assert.Equal(low, ScreenLayout.FitOnScreen(low, TwoMonitors)); // LAYOUT-033 20 down is enough
            var lower = new Rect(100, 1021, 400, 300);
            Assert.NotEqual(lower, ScreenLayout.FitOnScreen(lower, TwoMonitors)); // LAYOUT-033 19 is not

            var narrow = new Rect(1880, 500, 40, 100); // all 40 units of a narrow fence
            Assert.Equal(narrow, ScreenLayout.FitOnScreen(narrow, TwoMonitors)); // LAYOUT-033 or its whole width when narrower

            var split = new Rect(1880, 500, 120, 100); // 40 + 80 across the two monitors: 80 on the right one
            Assert.Equal(split, ScreenLayout.FitOnScreen(split, TwoMonitors)); // LAYOUT-033 one work area is enough
        }

        [Fact]
        public void An_off_screen_fence_moves_as_little_as_possible_onto_the_work_area_nearest_its_center()
        {
            var areas = new List<Rect> { new Rect(0, 0, 1000, 800), new Rect(3000, 0, 1000, 800) };
            // Centered at x = 2600: closer to the right monitor.
            var fit = ScreenLayout.FitOnScreen(new Rect(2500, 100, 200, 100), areas);
            Assert.Equal(new Rect(3000, 100, 200, 100), fit); // LAYOUT-034 nearest edge of the nearest work area, top kept
            // Centered at x = 1400: closer to the left monitor.
            fit = ScreenLayout.FitOnScreen(new Rect(1300, 900, 200, 100), areas);
            Assert.Equal(new Rect(800, 700, 200, 100), fit); // LAYOUT-034
        }

        [Fact]
        public void Coming_down_and_shrinking_keep_the_rest_of_the_place()
        {
            var fit = ScreenLayout.FitOnScreen(new Rect(300, -500, 400, 300), TwoMonitors);
            Assert.Equal(new Rect(300, 0, 400, 300), fit); // LAYOUT-035 only comes down, onto the top of the work area

            var huge = ScreenLayout.FitOnScreen(new Rect(-5000, 0, 3000, 2000), TwoMonitors);
            Assert.Equal(new Rect(0, 0, 1920, 1040), huge); // LAYOUT-036 shrunk to the work area's size
        }

        [Fact]
        public void Without_work_areas_a_fence_is_left_alone()
        {
            var r = new Rect(-9000, -9000, 100, 100);
            Assert.Equal(r, ScreenLayout.FitOnScreen(r, new List<Rect>())); // LAYOUT-033
        }
    }
}
