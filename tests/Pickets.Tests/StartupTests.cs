using System;
using System.Text.Json;
using Xunit;

namespace Pickets.Tests
{
    public class StartupTests
    {
        private const string Installed = @"C:\Program Files\Pickets\Pickets.exe";
        private const string Portable = @"D:\My Tools\Pickets-portable.exe";

        [Fact]
        public void A_portable_copy_preserves_the_installed_startup_command()
        {
            bool Exists(string path) => path == Installed || path == Portable;
            foreach (var entry in new[] { Installed, $"\"{Installed}\"", $"\"{Installed}\" --startup",
                                          $"\"{Installed}\"\t--startup", Installed + " --startup" })
            {
                Assert.False(StartupHelper.ShouldRefreshAtStart(true, entry, Portable, Exists),
                             "CFG-043 the installed executable still exists: " + entry);
                Assert.True(StartupHelper.ShouldRefreshAtStart(true, entry, Installed, Exists),
                            "CFG-043 the installed copy refreshes its own entry: " + entry);
            }
        }

        [Fact]
        public void Only_the_windows_startup_command_marks_a_sign_in()
        {
            // CFG-043 Windows gets a quoted executable path and a separate argument
            Assert.Equal($"\"{Portable}\" --startup", StartupHelper.StartupCommand(Portable));
            Assert.True(StartupHelper.IsWindowsStartup(new[] { "--STARTUP" }), "APP-045 a sign-in launch");
            Assert.False(StartupHelper.IsWindowsStartup(Array.Empty<string>()), "APP-045 a manual launch");
            Assert.False(StartupHelper.IsWindowsStartup(new[] { "--startup-other" }), "APP-045 only the exact argument counts");
        }

        [Fact]
        public void Older_startup_settings_do_not_opt_into_a_silent_sign_in()
        {
            var options = JsonSerializer.Deserialize<AppOptions>("""{"RunAtStartup":true}""")!;
            Assert.False(StartupHelper.ShouldStartSilently(true, false, options),
                         "APP-036 existing startup users keep seeing the window until they opt in");
            Assert.Null(options.StartSilently);
            options.StartSilently = false;
            options.RunAtStartup = false;
            var saved = JsonSerializer.SerializeToElement(options);
            Assert.False(saved.GetProperty("StartSilently").GetBoolean(), "APP-036 the preference is saved even with startup off");
            Assert.False(saved.Deserialize<AppOptions>()!.StartSilently, "APP-036 the choice survives a restart");
        }

        [Theory]
        [InlineData(true,  true,  true,  false, true)]
        [InlineData(false, true,  true,  false, false)]
        [InlineData(true,  false, true,  false, false)]
        [InlineData(true,  true,  false, false, false)]
        [InlineData(true,  true,  true,  true,  false)]
        public void Only_sign_in_with_both_switches_on_can_skip_the_window(
            bool windowsStartup, bool enabled, bool silent, bool firstRun, bool expected)
        {
            var options = new AppOptions { RunAtStartup = enabled, StartSilently = silent };
            // APP-045 manual launches and the first run always show the window
            Assert.Equal(expected, StartupHelper.ShouldStartSilently(windowsStartup, firstRun, options));
        }
    }
}
