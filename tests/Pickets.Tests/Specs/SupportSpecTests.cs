using System;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using Pickets.Services;
using Xunit;

using WinForms = System.Windows.Forms;

namespace Pickets.Tests.Specs
{
    public class SupportSpecTests : IDisposable
    {
        private readonly string _dir = CfgSpecKit.TempDir();
        public void Dispose() => CfgSpecKit.Delete(_dir);

        private static string[] Lines(string text) => text.Replace("\r\n", "\n").Split('\n');

        private static AppConfig SampleConfig() => new()
        {
            Fences =
            {
                new FenceModel { Name = "Secret plans", ItemPaths = { @"D:\Vault\budget-2027.xlsx", @"D:\Vault\b.txt" }, Glass = true, Locked = true,
                                 Tabs = { new FenceTab { Name = "One" }, new FenceTab { Name = "Two" } } },
                new FenceModel { Name = "Rolled", Collapsed = true, Closed = true, AutoHeight = true, BackgroundMedia = @"D:\Vault\holiday.jpg", ItemPaths = { @"D:\Vault\c.txt" } },
                new FenceModel { Name = "My portal", IsPortal = true, FolderPath = @"D:\Vault\Portal" },
                new FenceModel { Name = "Watch", IsMonitor = true },
            },
            Profiles = { new DeskProfile { Name = "Work" }, new DeskProfile { Name = "Home" } },
            Options = { AutoOrganize = true, SnapToGrid = true, CheckForUpdates = false, MonitorPublicIp = true },
        };

        [Fact]
        public void The_summary_starts_with_version_architecture_kind_windows_dotnet_and_theme()
        {
            var lines = Lines(Diagnostics.Build(SampleConfig(), Path.Combine(_dir, "missing.log")));
            // DIAG-002 the first line: version, architecture and install kind (the tests run as a portable copy)
            Assert.Equal($"Pickets {UpdateService.CurrentVersion.ToString(3)} ({RuntimeInformation.ProcessArchitecture}, portable)", lines[0]);
            Assert.StartsWith("Windows: ", lines[1]); // DIAG-002
            Assert.EndsWith($"({RuntimeInformation.OSArchitecture})", lines[1]); // DIAG-002 Windows with its architecture
            Assert.Equal(".NET: " + RuntimeInformation.FrameworkDescription, lines[2]); // DIAG-002
            Assert.Matches(@"^Theme: System \(showing (light|dark)\), high contrast: (on|off)$", lines[3]); // DIAG-002
        }

        [Fact]
        public void Every_monitor_is_listed()
        {
            var lines = Lines(Diagnostics.Build(new AppConfig(), ""));
            int at = Array.IndexOf(lines, "Monitors:");
            Assert.True(at > 0, "DIAG-003 a Monitors: section");
            var monitors = lines.Skip(at + 1).TakeWhile(l => l.Length > 0).ToList();
            Assert.Equal(WinForms.Screen.AllScreens.Length, monitors.Count); // DIAG-003 one line per monitor
            Assert.All(monitors, m => Assert.Matches(@"^  \d+x\d+ at -?\d+,-?\d+, \d+%(, primary)?$", m)); // DIAG-003
            Assert.Single(monitors, m => m.EndsWith(", primary")); // DIAG-003 the primary one is marked
            var p = WinForms.Screen.PrimaryScreen!.Bounds;
            Assert.Contains(monitors, m => m.StartsWith($"  {p.Width}x{p.Height} at {p.Left},{p.Top}, ")); // DIAG-003
        }

        [Fact]
        public void Fences_items_and_settings_are_counted_without_names()
        {
            var text = Diagnostics.Build(SampleConfig(), Path.Combine(_dir, "missing.log"));
            var lines = Lines(text);
            // DIAG-004 fences holding desktop items, portals, monitors, closed, rolled up, locked, fitted
            Assert.Contains("Fences: 2, portals: 1, monitors: 1, closed: 1, rolled up: 1, locked: 1, fitted: 1", lines);
            // DIAG-004 items, fences with two or more tabs, backgrounds, glass
            Assert.Contains("Items in fences: 3, fences with tabs: 1, with backgrounds: 1, glass: 1", lines);
            Assert.Contains("Profiles: 2, rules: 2, auto-organize: on", lines); // DIAG-004
            // DIAG-005 the settings line, on or off
            Assert.Contains("Settings: run at startup off, desktop taken over off, snap on, grid on, stacks on, drag whole stack off, " +
                            "one open per stack off, hover peek on, public IP lookup on, thumbnails on, hide extensions off, " +
                            "double-click peek off, double-click icons on, hotkeys on (Ctrl+Alt+H, Ctrl+Alt+F, Ctrl+Alt+Space, Ctrl+Alt+P), " +
                            "update checks off", lines);
            foreach (var secret in new[] { "Secret plans", "Rolled", "My portal", "Watch", "Work", "Home", "Vault", "budget", "holiday" })
                Assert.False(text.Contains(secret), "DIAG-007 fence names and item paths are never included: " + secret);
        }

        [Fact]
        public void The_last_40_lines_of_the_error_log_end_the_summary()
        {
            var log = Path.Combine(_dir, "error.log");
            File.WriteAllLines(log, Enumerable.Range(1, 50).Select(i => "line " + i));
            var lines = Lines(Diagnostics.Build(new AppConfig(), log).TrimEnd());
            int at = Array.IndexOf(lines, "Error log (last 40 lines):");
            Assert.True(at > 0, "DIAG-006 the log heading");
            // DIAG-006 the last 40 lines, indented by two spaces
            Assert.Equal(Enumerable.Range(11, 40).Select(i => "  line " + i), lines.Skip(at + 1));

            var empty = Lines(Diagnostics.Build(new AppConfig(), Path.Combine(_dir, "none.log")).TrimEnd());
            Assert.Equal("  (empty)", empty.Last()); // DIAG-006 no log

            using (new FileStream(log, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
            {
                var locked = Lines(Diagnostics.Build(new AppConfig(), log).TrimEnd());
                Assert.Equal("  (couldn't read the log)", locked.Last()); // DIAG-006 a log that can't be read
            }
        }

        [Fact]
        public void This_PCs_names_are_replaced_in_the_summary_and_the_log()
        {
            var log = Path.Combine(_dir, "error.log");
            var profile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            File.WriteAllText(log, $"Failed: {profile.ToUpperInvariant()}\\Desktop\\x.txt by {Environment.UserName} on {Environment.MachineName.ToLowerInvariant()}\n");
            var text = Diagnostics.Build(new AppConfig(), log);
            Assert.Contains(@"  Failed: %USERPROFILE%\Desktop\x.txt by <user> on <pc>", text); // DIAG-008 in the log lines too, ignoring case
            Assert.DoesNotContain(Environment.MachineName, text, StringComparison.OrdinalIgnoreCase); // DIAG-008
        }

        [Fact]
        public void A_trailing_backslash_on_the_profile_folder_does_not_matter()
        {
            // DIAG-008
            Assert.Equal(@"%USERPROFILE%\x", Diagnostics.Redact(@"C:\Users\Kim\x", @"C:\Users\Kim\", null, null));
            // DIAG-008 the user and PC names everywhere, not only once
            Assert.Equal("<user>, <user>; <pc>/<pc>", Diagnostics.Redact("kim, KIM; Box/box", null, "Kim", "BOX"));
        }

        [Fact]
        public void Names_inside_longer_words_or_after_a_dot_are_left_alone()
        {
            // DIAG-009 not inside a longer word, not after a dot
            Assert.Equal("alan kal al_x .al <user>.x <user>", Diagnostics.Redact("alan kal al_x .al al.x al", null, "al", null));
            Assert.Equal(@"\<user>\ (<pc>)", Diagnostics.Redact(@"\al\ (pc1)", null, "al", "pc1")); // DIAG-009 next to punctuation it is replaced
        }

        // ----- Error log -----

        [Fact]
        public void Errors_are_added_with_a_time_where_and_a_line_of_dashes()
        {
            var app = CfgSpecKit.Uninitialized<App>();
            var log = Path.Combine(_dir, "sub", "error.log"); // the folder doesn't exist yet
            CfgSpecKit.Set(app, "_logPath", log);
            app.SafeLog("First", new InvalidOperationException("boom"));
            app.SafeLog("Second", null);

            var text = File.ReadAllText(log);
            // DIAG-021 "[yyyy-MM-dd HH:mm:ss] <where>: <error>" then 40 dashes; added, not replaced; the folder is created
            Assert.Matches(new Regex(@"^\[\d{4}-\d{2}-\d{2} \d{2}:\d{2}:\d{2}\] First: System.InvalidOperationException: boom\n-{40}\n" +
                                     @"\[\d{4}-\d{2}-\d{2} \d{2}:\d{2}:\d{2}\] Second: \n-{40}\n$"), text);
            Assert.Equal(log, app.LogPath); // the log the summary reads
        }

        [Fact]
        public void A_log_that_cannot_be_written_is_skipped()
        {
            var app = CfgSpecKit.Uninitialized<App>();
            var blocker = Path.Combine(_dir, "file");
            File.WriteAllText(blocker, "");
            CfgSpecKit.Set(app, "_logPath", Path.Combine(blocker, "error.log")); // a folder that is a file
            var error = Record.Exception(() => app.SafeLog("x", new Exception("y")));
            Assert.True(error == null, "DIAG-022 writing the log never throws: " + error);
        }
    }
}
