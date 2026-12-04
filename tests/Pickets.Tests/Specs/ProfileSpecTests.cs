using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Windows.Threading;
using Pickets.Services;
using Xunit;

namespace Pickets.Tests.Specs
{
    public class ProfileSpecTests : IDisposable
    {
        private readonly string _dir = CfgSpecKit.TempDir();
        public void Dispose() => CfgSpecKit.Delete(_dir);

        // Friday 2026-10-02, Saturday 2026-10-03, Sunday 2026-10-04.
        private static readonly DateTime Fri = new(2026, 10, 2);

        [Fact]
        public void Profiles_are_kept_in_config_json_with_the_active_ones_name()
        {
            var fresh = new AppConfig();
            Assert.True(fresh.Profiles.Count == 0 && fresh.ActiveProfile == null, "PROF-001 no profiles until the first is made");

            var cfg = new AppConfig
            {
                Fences = { new FenceModel { Name = "OnScreen" } },
                Profiles = { new DeskProfile { Name = "Work", SwitchAt = "09:00", WeekdaysOnly = true, Fences = { new FenceModel { Name = "Waiting" } } } },
                ActiveProfile = "Home",
            };
            using var doc = JsonDocument.Parse(JsonSerializer.Serialize(cfg));
            var profile = doc.RootElement.GetProperty("Profiles")[0];
            // PROF-001 each profile has Name, Fences, SwitchAt and WeekdaysOnly
            Assert.Equal(new[] { "Name", "Fences", "SwitchAt", "WeekdaysOnly" }, profile.EnumerateObject().Select(p => p.Name));
            Assert.Equal("Waiting", profile.GetProperty("Fences")[0].GetProperty("Name").GetString()); // PROF-001 a profile keeps its own fences
            Assert.Equal("Home", doc.RootElement.GetProperty("ActiveProfile").GetString()); // PROF-001 ActiveProfile names the one on screen
            Assert.Equal("OnScreen", doc.RootElement.GetProperty("Fences")[0].GetProperty("Name").GetString()); // PROF-001 its fences are the top-level Fences
        }

        [Fact]
        public void The_active_profile_is_found_by_name_ignoring_case()
        {
            var work = new DeskProfile { Name = "Work" };
            var cfg = new AppConfig { Profiles = { new DeskProfile { Name = "Main" }, work }, ActiveProfile = "wORK" };
            var w = CfgSpecKit.SettingsWindow(_dir, cfg);
            Assert.Same(work, CfgSpecKit.Get(w, "ActiveProfile")); // PROF-002 matched ignoring case

            cfg.ActiveProfile = "Gone";
            Assert.True(CfgSpecKit.Get(w, "ActiveProfile") == null, "PROF-002 no match means no active profile");
        }

        [Fact]
        public void A_profile_can_be_renamed_to_its_own_name_in_another_case()
        {
            var work = new DeskProfile { Name = "work" };
            var profiles = new List<DeskProfile> { work, new DeskProfile { Name = "Home" } };
            Assert.False(MainWindow.ProfileNameTaken(profiles, "Work", renaming: work),
                         "PROF-014 the profile being renamed doesn't count: work can become Work");
            Assert.True(MainWindow.ProfileNameTaken(profiles, "HOME", renaming: work),
                        "PROF-014 another profile's name, ignoring case, is taken");
            Assert.True(MainWindow.ProfileNameTaken(profiles, "WORK", renaming: null),
                        "PROF-014 a new profile can't take an existing name in another case");
        }

        [Fact]
        public void The_profile_shortcut_is_ctrl_alt_p_by_default() =>
            Assert.Equal("Ctrl+Alt+P", new AppOptions().ProfileHotkey); // PROF-024

        // ----- Schedule -----

        [Theory]
        [InlineData("0:00", 0, 0)]
        [InlineData("23:59", 23, 59)]
        [InlineData("\t7:05\t", 7, 5)]
        public void Times_from_0_00_to_23_59_parse(string text, int h, int m)
        {
            Assert.True(ProfileSchedule.TryParseTime(text, out var t), "PROF-043 " + text + " is a time");
            Assert.Equal(new TimeSpan(h, m, 0), t); // PROF-043
        }

        [Theory]
        [InlineData("24:00")]
        [InlineData("9")]
        [InlineData("9.30")]
        [InlineData("9:00 pm")]
        [InlineData("   ")]
        public void Other_text_is_not_a_time(string text) =>
            Assert.False(ProfileSchedule.TryParseTime(text, out _), "PROF-043 " + text + " is not a time");

        [Fact]
        public void A_profile_with_a_time_that_does_not_parse_never_switches()
        {
            var broken = new DeskProfile { Name = "Broken", SwitchAt = "25:00" };
            Assert.Null(ProfileSchedule.Due(new[] { broken }, Fri, Fri.AddDays(2))); // PROF-043
            Assert.Equal("", ProfileSchedule.Describe(broken)); // PROF-047 no description without a valid time
        }

        [Fact]
        public void A_time_exactly_at_the_previous_check_already_counted_and_one_exactly_now_counts()
        {
            var nine = new DeskProfile { Name = "Nine", SwitchAt = "09:00" };
            Assert.Null(ProfileSchedule.Due(new[] { nine }, Fri.AddHours(9), Fri.AddHours(9.5))); // PROF-044 passed after the previous check only
            Assert.Same(nine, ProfileSchedule.Due(new[] { nine }, Fri.AddHours(8.5), Fri.AddHours(9))); // PROF-044 up to now
        }

        [Fact]
        public void Weekdays_only_skips_saturday_and_sunday_but_not_monday()
        {
            var work = new DeskProfile { Name = "Work", SwitchAt = "9:00", WeekdaysOnly = true };
            Assert.Null(ProfileSchedule.Due(new[] { work }, Fri.AddHours(10), Fri.AddDays(2).AddHours(23))); // PROF-046 Saturday and Sunday
            Assert.Same(work, ProfileSchedule.Due(new[] { work }, Fri.AddHours(10), Fri.AddDays(3).AddHours(9))); // PROF-046 Monday counts
            var everyDay = new DeskProfile { Name = "Daily", SwitchAt = "9:00" };
            Assert.Same(everyDay, ProfileSchedule.Due(new[] { everyDay }, Fri.AddDays(1).AddHours(8), Fri.AddDays(1).AddHours(10))); // PROF-046 only weekday profiles skip
        }

        [Fact]
        public void After_a_long_sleep_the_latest_time_wins_across_days()
        {
            var morning = new DeskProfile { Name = "Morning", SwitchAt = "08:00" };
            var evening = new DeskProfile { Name = "Evening", SwitchAt = "20:00" };
            // Asleep from Friday 07:00 to Saturday 09:00: Friday 08:00, Friday 20:00 and Saturday 08:00 passed.
            Assert.Same(morning, ProfileSchedule.Due(new[] { morning, evening }, Fri.AddHours(7), Fri.AddDays(1).AddHours(9))); // PROF-047 the latest wins
            // Asleep from Friday 07:00 to Saturday 07:00: Friday 20:00 is the latest.
            Assert.Same(evening, ProfileSchedule.Due(new[] { evening, morning }, Fri.AddHours(7), Fri.AddDays(1).AddHours(7))); // PROF-047
        }

        [Fact]
        public void The_description_drops_the_leading_zero()
        {
            Assert.Equal("at 9:05", ProfileSchedule.Describe(new DeskProfile { SwitchAt = "09:05" })); // PROF-047
            Assert.Equal("at 0:30 on weekdays", ProfileSchedule.Describe(new DeskProfile { SwitchAt = "00:30", WeekdaysOnly = true })); // PROF-047
        }

        [Fact]
        public void The_schedule_is_checked_every_30_seconds_from_when_Pickets_started()
        {
            var home = new DeskProfile { Name = "Home", SwitchAt = DateTime.Now.AddMinutes(-30).ToString("HH:mm") };
            var cfg = new AppConfig { Profiles = { new DeskProfile { Name = "Main" }, home }, ActiveProfile = "Home" };
            CfgSpecKit.Sta(() =>
            {
                var w = CfgSpecKit.SettingsWindow(_dir, cfg);
                var started = DateTime.Now;
                CfgSpecKit.Call(w, "StartProfileSchedule");
                var timer = (DispatcherTimer)CfgSpecKit.Get(w, "_profileTimer")!;
                timer.Stop();
                // PROF-044 checked every 30 seconds
                Assert.Equal(TimeSpan.FromSeconds(30), timer.Interval);
                var from = (DateTime)CfgSpecKit.Get(w, "_profileCheckedUntil")!;
                Assert.True(from >= started, "PROF-044 the first check counts from when Pickets started, not from earlier times");

                // Home's time passed half an hour ago (before Pickets started): pretend the last
                // check was a day ago so it is due, while Home is already the active profile.
                CfgSpecKit.Set(w, "_profileCheckedUntil", DateTime.Now.AddDays(-1));
                var tick = Record.Exception(() => CfgSpecKit.FireTick(timer));
                Assert.True(tick == null, "PROF-045 a due profile that is already active isn't switched to again: " + tick);
                // PROF-045 the active profile stays
                Assert.Equal("Home", cfg.ActiveProfile);
                Assert.True((DateTime)CfgSpecKit.Get(w, "_profileCheckedUntil")! > DateTime.Now.AddMinutes(-1),
                            "PROF-044 each check moves on to now");
            });
        }
    }
}
