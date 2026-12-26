using System;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Interop;
using Pickets.Services;
using Xunit;

using K = Pickets.UiTests.Specs.CfgUiKit;

namespace Pickets.UiTests.Specs
{
    public class LayoutSpecUiTests
    {
        // ----- Every monitor setup: real fence windows in this process -----

        [DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);
        private const int WM_EXITSIZEMOVE = 0x0232;

        private static FenceWindow Open(FenceModel model)
        {
            var w = new FenceWindow(model);
            w.Show();
            return w;
        }

        [Fact]
        public void A_fence_goes_to_its_place_for_this_monitor_setup_and_remembers_a_move()
        {
            Ui.Run(() =>
            {
                FenceWindow.Options = new AppOptions();
                var key = ScreenLayout.CurrentKey();
                var wa = SystemParameters.WorkArea;

                var remembered = new FenceModel { Name = "Remembered", Left = wa.Left + 40, Top = wa.Top + 40, Width = 300, Height = 200 };
                remembered.Layouts[key] = new FenceRect { Left = wa.Left + 400, Top = wa.Top + 300, Width = 320, Height = 220 };
                remembered.Layouts["0,0,640,480"] = new FenceRect { Left = wa.Left + 10, Top = wa.Top + 10, Width = 100, Height = 100 };
                Open(remembered);
                // LAYOUT-032 the place remembered for the current monitor setup
                Assert.Equal((wa.Left + 400, wa.Top + 300, 320.0, 220.0), (remembered.Left, remembered.Top, remembered.Width, remembered.Height));

                var otherSetup = new FenceModel { Name = "Other setup", Left = wa.Left + 60, Top = wa.Top + 70, Width = 300, Height = 200 };
                otherSetup.Layouts["0,0,640,480"] = new FenceRect { Left = wa.Left + 10, Top = wa.Top + 10, Width = 100, Height = 100 };
                Open(otherSetup);
                // LAYOUT-032 nothing remembered for this setup: it stays at its saved position
                Assert.Equal((wa.Left + 60, wa.Top + 70), (otherSetup.Left, otherSetup.Top));

                var lost = new FenceModel { Name = "Lost", Left = wa.Left - 30000, Top = wa.Top + 50, Width = 300, Height = 200 };
                Open(lost);
                var areas = ScreenLayout.WorkAreas();
                Assert.True(areas.Any(a => a.Contains(new Point(lost.Left + 1, lost.Top + 1))), "LAYOUT-032 and is then kept on screen");

                var moved = new FenceModel { Name = "Moved", Left = wa.Left + 100, Top = wa.Top + 100, Width = 300, Height = 200 };
                var w = Open(moved);
                Ui.Pump(500);
                w.Left = wa.Left + 250; // a move Windows (or anything but the user) makes
                Ui.Pump(300);
                Assert.False(moved.Layouts.ContainsKey(key), "LAYOUT-031 only the user's moves are remembered");
                SendMessage(new WindowInteropHelper(w).Handle, WM_EXITSIZEMOVE, IntPtr.Zero, IntPtr.Zero); // the user lets go
                Assert.True(moved.Layouts.TryGetValue(key, out var place), "LAYOUT-031 a move by the user is remembered for this monitor setup");
                Assert.Equal((moved.Left, moved.Top, moved.Width, moved.Height), (place!.Left, place.Top, place.Width, place.Height)); // LAYOUT-031
                Assert.Equal(wa.Left + 250, place.Left, 0); // LAYOUT-031
            });
        }

        // ----- Saved layouts in a sandboxed Pickets.exe -----

        private static void WriteLayout(string folder, string file, object layout) =>
            File.WriteAllText(Path.Combine(folder, file), JsonSerializer.Serialize(layout));

        private static (string Name, bool Automatic)[] Layouts(string folder) =>
            Directory.GetFiles(folder, "*.json").Select(f =>
            {
                try
                {
                    using var doc = JsonDocument.Parse(File.ReadAllText(f));
                    return (doc.RootElement.GetProperty("Name").GetString()!, doc.RootElement.TryGetProperty("Automatic", out var a) && a.GetBoolean());
                }
                catch (JsonException) { return ("(unreadable)", false); }
            }).ToArray();

        private static string? LayoutFile(string folder, string name) =>
            Directory.GetFiles(folder, "*.json").FirstOrDefault(f =>
            {
                try { using var d = JsonDocument.Parse(File.ReadAllText(f)); return d.RootElement.GetProperty("Name").GetString() == name; }
                catch (JsonException) { return false; }
            });

        /// <summary>The row of the Layouts list whose title is <paramref name="title"/>.</summary>
        private static AutomationElement Row(AutomationElement main, string title)
        {
            var text = K.Find(main, ControlType.Text, title);
            var walker = TreeWalker.RawViewWalker;
            for (var e = walker.GetParent(text); e != null; e = walker.GetParent(e))
            {
                var restores = e.FindAll(TreeScope.Descendants, new AndCondition(
                    new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Button),
                    new PropertyCondition(AutomationElement.NameProperty, "Restore")));
                if (restores.Count == 1) return e;
                if (restores.Count > 1) break;
            }
            throw new InvalidOperationException("No row for " + title);
        }

        private static double TopOf(AutomationElement main, string text) => K.Find(main, ControlType.Text, text).Current.BoundingRectangle.Top;

        [Fact]
        public void Saving_listing_restoring_and_deleting_layouts()
        {
            var (sandbox, desktop, data) = K.NewSandbox();
            var notes = Path.Combine(desktop, "Notes.txt");
            var setup = Path.Combine(desktop, "Setup.exe");
            File.WriteAllText(notes, "x");
            File.WriteAllText(setup, "x");
            var layouts = Directory.CreateDirectory(Path.Combine(data, "layouts")).FullName;
            for (int i = 1; i <= 10; i++)
                WriteLayout(layouts, $"202001{i:00}-000000-000-auto.json", new
                {
                    Name = $"Old auto {i}",
                    Created = new DateTime(2020, 1, i),
                    Automatic = true,
                    Fences = new[] { new { Name = "Old" } },
                });
            WriteLayout(layouts, "exported.json", new
            {
                Name = "From my old PC",
                Created = new DateTime(2019, 6, 1),
                Fences = new object[]
                {
                    new { Name = "Imported", ItemPaths = new[] { notes, Path.Combine(desktop, "Gone.txt") }, Left = 150, Top = 150, Width = 400, Height = 240 },
                    new { Name = "Second", ItemPaths = new[] { notes }, Left = 600, Top = 150, Width = 400, Height = 240 },
                },
                Rules = new[] { new { Kind = "Any", TargetFence = "Imported" } },
            });
            File.WriteAllText(Path.Combine(layouts, "broken.json"), "{ not a layout");
            // No config.json: a first start, with the welcome.

            var app = K.Start(sandbox);
            try
            {
                K.Click(K.WaitForWindow(app.Id, "Welcome to Pickets"), "Organize my desktop for me");
                K.Click(K.WaitForMessage(app.Id, "Pickets", "Auto-import complete."), "OK");
                K.WaitForWindow(app.Id, "Apps fence");

                // LAYOUT-006 a layout was saved before Auto-Import
                var auto = LayoutFile(layouts, "Before Auto-Import");
                Assert.NotNull(auto);
                Assert.Matches(@"\\\d{8}-\d{6}-\d{3}-auto\.json$", auto); // LAYOUT-001 an automatic layout's file name
                var all = Layouts(layouts);
                Assert.Equal(10, all.Count(l => l.Automatic)); // LAYOUT-009 10 automatic layouts are kept
                Assert.DoesNotContain(all, l => l.Name == "Old auto 1"); // LAYOUT-009 the oldest one went
                Assert.Contains(all, l => l.Name == "From my old PC"); // LAYOUT-009 a layout that isn't automatic stays

                var main = K.Main(app);
                K.Select(main, "Settings");
                // LAYOUT-004 newest first
                Assert.True(TopOf(main, "Before Auto-Import") < TopOf(main, "Old auto 10") && TopOf(main, "Old auto 10") < TopOf(main, "From my old PC"),
                            "LAYOUT-004 the list is newest first");
                // LAYOUT-004 APP-121 the date follows regional settings, independently of the UI language
                K.Find(main, ControlType.Text, $"Saved automatically · {new DateTime(2020, 1, 10):MMM d, yyyy h:mm tt} · 1 fence");
                K.Find(main, ControlType.Text, $"{new DateTime(2019, 6, 1):MMM d, yyyy h:mm tt} · 2 fences");
                Assert.Null(K.TryFind(main, ControlType.Text, "(unreadable)"));
                var restoreButtons = main.FindAll(TreeScope.Descendants, new AndCondition(
                    new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Button),
                    new PropertyCondition(AutomationElement.NameProperty, "Restore")));
                Assert.Equal(11, restoreButtons.Count); // LAYOUT-005 the unreadable file is left out of the list

                // Save current layout…
                K.Click(main, "Save current layout…");
                Assert.Equal("Layout " + DateTime.Now.ToString("MMM d"), K.Answer(app.Id, "Save Layout", "   ")); // LAYOUT-003 the suggestion
                Assert.Null(LayoutFile(layouts, "   ")); // LAYOUT-003 an empty name saves nothing
                Assert.Equal(12, Directory.GetFiles(layouts, "*.json").Length); // LAYOUT-003
                K.Click(main, "Save current layout…");
                K.Answer(app.Id, "Save Layout", "Mine");
                var mine = K.Retry(() => LayoutFile(layouts, "Mine"));
                Assert.Matches(@"\\\d{8}-\d{6}-\d{3}\.json$", mine); // LAYOUT-001 LAYOUT-003 saved under the name given
                using (var doc = JsonDocument.Parse(File.ReadAllText(mine)))
                    Assert.Equal(new[] { "Apps", "Documents" }, doc.RootElement.GetProperty("Fences").EnumerateArray().Select(f => f.GetProperty("Name").GetString()).OrderBy(n => n)); // LAYOUT-002 every fence

                // Delete it again.
                var delete = K.Retry(() => Row(main, "Mine").FindFirst(TreeScope.Descendants, new PropertyCondition(AutomationElement.HelpTextProperty, "Delete this layout")));
                K.Invoke(delete);
                K.Click(K.WaitForMessage(app.Id, "Layouts", "Delete the saved layout “Mine”?"), "OK");
                Assert.True(K.WaitFor(() => !File.Exists(mine)), "LAYOUT-012 OK deletes the layout's file");

                // Restore the exported one: Cancel first, then OK.
                K.Invoke(Row(main, "From my old PC").FindFirst(TreeScope.Descendants, new PropertyCondition(AutomationElement.NameProperty, "Restore")));
                var ask = K.WaitForMessage(app.Id, "Restore Layout", "Restore the layout “From my old PC”?");
                Assert.Contains("and your auto-organize rules by its rules", ask.Current.HelpText); // LAYOUT-029 the question says so
                Assert.Contains("Nothing on your desktop is deleted, and the current layout is saved first", ask.Current.HelpText); // LAYOUT-010
                K.Click(ask, "Cancel");
                Assert.Null(LayoutFile(layouts, "Before restoring “From my old PC”")); // LAYOUT-010 Cancel changes nothing
                Assert.NotNull(K.FindWindow(app.Id, "Apps fence")); // LAYOUT-010

                K.Invoke(Row(main, "From my old PC").FindFirst(TreeScope.Descendants, new PropertyCondition(AutomationElement.NameProperty, "Restore")));
                K.Click(K.WaitForMessage(app.Id, "Restore Layout", "Restore the layout “From my old PC”?"), "OK");
                // LAYOUT-010 OK replaces the fences; LAYOUT-011 an item that no longer exists is dropped
                Assert.Equal(new[] { "Notes.txt" }, K.TileNames(K.WaitForWindow(app.Id, "Imported fence"), "Imported"));
                Assert.True(K.WaitFor(() => K.FindWindow(app.Id, "Apps fence") == null), "LAYOUT-010 instead of the fences that were on screen");
                // LAYOUT-011 desktop items the layout doesn't place go to the Desktop fence
                Assert.Equal(new[] { "Setup.exe" }, K.TileNames(K.WaitForWindow(app.Id, "Desktop fence"), "Desktop"));
                Assert.NotNull(K.Retry(() => LayoutFile(layouts, "Before restoring “From my old PC”"))); // LAYOUT-006

                // Edit rules… → Save & sort Desktop fence now.
                K.Click(main, "Edit rules…");
                K.Click(K.WaitForWindow(app.Id, "Auto-organize rules"), "Save & sort Desktop fence now");
                K.Click(K.WaitForMessage(app.Id, "Pickets", "Moved 1 item(s) out of the Desktop fence"), "OK");
                Assert.NotNull(K.Retry(() => LayoutFile(layouts, "Before sorting the Desktop fence"))); // LAYOUT-007

                // Start over.
                K.Click(main, "Delete all fences…");
                K.Click(K.WaitForMessage(app.Id, "Delete All Fences", "Delete all fences and portals?"), "OK");
                Assert.NotNull(K.Retry(() => LayoutFile(layouts, "Before deleting all fences"))); // LAYOUT-006

                K.CloseMain(app);
                var cfg = K.ReadConfig(data);
                // LAYOUT-029 the exported layout's rules replaced the rules
                Assert.Equal(new[] { ("Any", "Imported") },
                             cfg.GetProperty("Rules").EnumerateArray().Select(r => (r.GetProperty("Kind").GetString(), r.GetProperty("TargetFence").GetString())));
                using var before = JsonDocument.Parse(File.ReadAllText(LayoutFile(layouts, "Before deleting all fences")!));
                var kept = before.RootElement.GetProperty("Fences").EnumerateArray().ToDictionary(f => f.GetProperty("Name").GetString()!, f => f.GetProperty("ItemPaths").EnumerateArray().Select(p => p.GetString()).ToArray());
                Assert.Equal(new[] { notes, setup }, kept["Imported"].OrderBy(p => p)); // LAYOUT-011 the item claimed twice stays in the first fence
                Assert.Empty(kept["Second"]); // LAYOUT-011 and leaves the second
            }
            finally { K.Stop(app); Ui.DeleteTempFolders(); }
        }
    }
}
