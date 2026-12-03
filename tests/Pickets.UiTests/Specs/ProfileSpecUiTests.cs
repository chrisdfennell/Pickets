using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Windows.Automation;
using Xunit;

using K = Pickets.UiTests.Specs.CfgUiKit;

namespace Pickets.UiTests.Specs
{
    /// <summary>Desktop profiles through the profile button on the Home page, in a sandboxed Pickets.exe.</summary>
    public class ProfileSpecUiTests
    {
        private static object Fence(string name, params string[] items) =>
            new { Name = name, ItemPaths = items, Left = 120, Top = 120, Width = 400, Height = 240 };

        private static AutomationElement ProfileButton(AutomationElement main, string name) => K.Find(main, ControlType.Button, name);

        private static JsonElement Profile(JsonElement cfg, string name) =>
            cfg.GetProperty("Profiles").EnumerateArray().Single(p => p.GetProperty("Name").GetString() == name);

        private static string[] FenceNames(JsonElement fences) =>
            fences.EnumerateArray().Select(f => f.GetProperty("Name").GetString()!).ToArray();

        [Fact]
        public void Making_naming_and_renaming_profiles()
        {
            var (sandbox, desktop, data) = K.NewSandbox();
            var notes = Path.Combine(desktop, "Notes.txt");
            File.WriteAllText(notes, "x");
            K.WriteConfig(data, new { Fences = new[] { Fence("Work", notes) }, Options = new { CheckForUpdates = false } });

            var app = K.Start(sandbox);
            try
            {
                K.WaitForWindow(app.Id, "Work fence");
                var main = K.Main(app);

                // No layouts yet (LAYOUT-005), then back to Home.
                K.Select(main, "Settings");
                K.Find(main, ControlType.Text, "No saved layouts yet. Pickets also saves one automatically before big changes."); // LAYOUT-005
                K.Select(main, "Home");

                var button = ProfileButton(main, "Profiles  ▾"); // PROF-003 no active profile
                // PROF-004 the tooltip with no profiles
                Assert.Equal("Keep several fence arrangements, like Work and Home, and switch between them", button.Current.HelpText);
                K.ChooseFromMenu(() => ProfileButton(main, "Profiles  ▾"), app.Id, "Make a profile…"); // PROF-010
                Assert.Equal("Main", K.Answer(app.Id, "Name your current fences", "Main")); // PROF-010 "Main" suggested
                Assert.Equal("Work", K.Answer(app.Id, "New profile", "  main  ")); // PROF-011 "Work" suggested when one profile exists
                K.Click(K.WaitForMessage(app.Id, "Profiles", "There's already a profile called “main”."), "OK"); // PROF-014 trimmed, ignoring case

                // PROF-010 PROF-013 the first profile is active and saved although the second question was answered with a name in use
                button = ProfileButton(main, "Main  ▾");
                Assert.True(K.WaitFor(() => K.ReadConfig(data).GetProperty("Profiles").GetArrayLength() == 1), "PROF-013 the first profile is saved");
                var cfg = K.ReadConfig(data);
                Assert.Equal("Main", cfg.GetProperty("ActiveProfile").GetString()); // PROF-010
                // PROF-004 the tooltip with profiles and global shortcuts on
                Assert.Equal("Switch between your fence arrangements (Ctrl+Alt+P goes to the next one)", button.Current.HelpText);

                var names = K.ReadMenu(() => ProfileButton(main, "Main  ▾"), app.Id, "Main", "New profile…", "Rename “Main”…", "Switch automatically").Select(i => i.Name);
                Assert.Equal(new[] { "Main", "New profile…", "Rename “Main”…", "Switch automatically" }, names); // PROF-011 PROF-031 no Delete without another profile
                K.ChooseFromMenu(() => ProfileButton(main, "Main  ▾"), app.Id, "New profile…");
                Assert.Equal("Work", K.Answer(app.Id, "New profile", "   ")); // PROF-014 an empty name is ignored
                Assert.Equal("Main  ▾", ProfileButton(main, "Main  ▾").Current.Name);

                K.ChooseFromMenu(() => ProfileButton(main, "Main  ▾"), app.Id, "New profile…");
                K.Answer(app.Id, "New profile", "Work");
                // PROF-012 a copy of the fences on screen, and Pickets says so
                K.Click(K.WaitForMessage(app.Id, "Profiles", "“Work” starts as a copy of your current fences. Arrange it the way you want; switching profiles keeps each one's fences."), "OK");
                ProfileButton(main, "Work  ▾"); // PROF-012 the new profile is the active one
                Assert.Equal(new[] { "Notes.txt" }, K.TileNames(K.WaitForWindow(app.Id, "Work fence"), "Work")); // PROF-012 the same fences

                K.ChooseFromMenu(() => ProfileButton(main, "Work  ▾"), app.Id, "New profile…");
                Assert.Equal("Profile 3", K.Answer(app.Id, "New profile", null)); // PROF-011 "Profile N" with N = profiles + 1

                K.ChooseFromMenu(() => ProfileButton(main, "Work  ▾"), app.Id, "Rename “Work”…");
                Assert.Equal("Work", K.Answer(app.Id, "Rename profile", "MAIN")); // PROF-030 the current name suggested
                K.Click(K.WaitForMessage(app.Id, "Profiles", "There's already a profile called “MAIN”."), "OK"); // PROF-030 PROF-014 checked like a new name
                K.ChooseFromMenu(() => ProfileButton(main, "Work  ▾"), app.Id, "Rename “Work”…");
                K.Answer(app.Id, "Rename profile", " Office ");
                ProfileButton(main, "Office  ▾"); // PROF-030 the active profile follows the new name

                K.CloseMain(app);
                cfg = K.ReadConfig(data);
                Assert.Equal(new[] { "Main", "Office" }, cfg.GetProperty("Profiles").EnumerateArray().Select(p => p.GetProperty("Name").GetString())); // PROF-001 PROF-030
                Assert.Equal("Office", cfg.GetProperty("ActiveProfile").GetString()); // PROF-030
                Assert.Equal(new[] { "Work" }, FenceNames(Profile(cfg, "Main").GetProperty("Fences"))); // PROF-021 the fences left behind stay with Main
                Assert.Equal(new[] { "Work" }, FenceNames(cfg.GetProperty("Fences"))); // PROF-001 PROF-012 the copy is on screen
            }
            finally { K.Stop(app); Ui.DeleteTempFolders(); }
        }

        [Fact]
        public void Switching_scheduling_and_deleting_profiles()
        {
            var (sandbox, desktop, data) = K.NewSandbox();
            var alpha = Path.Combine(desktop, "alpha.txt");
            var beta = Path.Combine(desktop, "beta.txt");
            File.WriteAllText(alpha, "x");
            File.WriteAllText(beta, "x");
            K.WriteConfig(data, new
            {
                Fences = new[] { Fence("Alpha", alpha) },
                Options = new { CheckForUpdates = false, DesktopTakenOver = true },
                Profiles = new object[]
                {
                    new { Name = "Main", Fences = Array.Empty<object>() },
                    new { Name = "Home", Fences = new[] { Fence("Beta", beta) }, SwitchAt = "17:30" },
                    new { Name = "Old", Fences = Array.Empty<object>(), SwitchAt = "08:15", WeekdaysOnly = true },
                },
                ActiveProfile = "main",
            });

            var app = K.Start(sandbox);
            try
            {
                K.WaitForWindow(app.Id, "Alpha fence");
                var main = K.Main(app);
                var button = ProfileButton(main, "Main  ▾"); // PROF-002 PROF-003 found ignoring case

                AutomationElement Button() => ProfileButton(main, "Main  ▾");
                var menu = K.ReadMenu(Button, app.Id, "Main", "Home", "Old", "Delete");
                // PROF-020 every profile, the active one checked
                Assert.Equal(new[] { ("Main", true), ("Home", false), ("Old", false) }, menu.Take(3));
                var schedule = K.ReadSubmenu(Button, app.Id, "Switch automatically", "Main…", "Home (at 17:30)…", "Old (at 8:15 on weekdays)…");
                Assert.Contains(("Home (at 17:30)…", false), schedule); // PROF-040 the schedule after the name
                K.ChooseFromMenu(Button, app.Id, "Old (at 8:15 on weekdays)…", "Switch automatically"); // PROF-040
                // PROF-040 prefilled with the time and " weekdays"
                Assert.Equal("08:15 weekdays", K.Answer(app.Id, "Switch to “Old” automatically", "9am weekdays"));
                K.Click(K.WaitForMessage(app.Id, "Profiles", "“9am” isn't a time. Use 24-hour time like 9:00 or 17:30."), "OK"); // PROF-042

                K.ChooseFromMenu(Button, app.Id, "Main…", "Switch automatically");
                Assert.Equal("", K.Answer(app.Id, "Switch to “Main” automatically", "7:05 on WEEKDAYS")); // PROF-040 empty without a schedule
                Assert.True(K.WaitFor(() => Profile(K.ReadConfig(data), "Main").TryGetProperty("SwitchAt", out var at) && at.GetString() == "07:05"),
                            "PROF-041 the first word is the time, stored as HH:mm");
                Assert.True(Profile(K.ReadConfig(data), "Main").GetProperty("WeekdaysOnly").GetBoolean(), "PROF-041 \"weekday\" in any case sets WeekdaysOnly");
                Assert.Equal("08:15", Profile(K.ReadConfig(data), "Old").GetProperty("SwitchAt").GetString()); // PROF-042 the bad answer changed nothing

                K.ChooseFromMenu(Button, app.Id, "Home (at 17:30)…", "Switch automatically");
                Assert.Equal("17:30", K.Answer(app.Id, "Switch to “Home” automatically", ""));
                Assert.True(K.WaitFor(() => Profile(K.ReadConfig(data), "Home").GetProperty("SwitchAt").ValueKind == JsonValueKind.Null),
                            "PROF-042 an empty answer clears the time");
                Assert.False(Profile(K.ReadConfig(data), "Home").GetProperty("WeekdaysOnly").GetBoolean(), "PROF-042 and the weekdays flag");

                var deletable = K.ReadSubmenu(Button, app.Id, "Delete", "Home…", "Old…").Select(i => i.Name).ToList();
                Assert.DoesNotContain("Main…", deletable); // PROF-031 the profile on screen can't be deleted
                K.ChooseFromMenu(Button, app.Id, "Old…", "Delete");
                var ask = K.WaitForMessage(app.Id, "Profiles", "Delete the profile “Old” and its fence arrangement?");
                Assert.Contains("Nothing on your desktop is deleted.", ask.Current.HelpText); // PROF-032
                K.Click(ask, "Cancel");
                Assert.Equal(3, K.ReadConfig(data).GetProperty("Profiles").GetArrayLength()); // PROF-032 Cancel keeps it

                K.ChooseFromMenu(Button, app.Id, "Old…", "Delete");
                K.Click(K.WaitForMessage(app.Id, "Profiles", "Delete the profile “Old” and its fence arrangement?"), "OK");
                Assert.True(K.WaitFor(() => K.ReadConfig(data).GetProperty("Profiles").GetArrayLength() == 2), "PROF-032 OK removes it");

                K.ChooseFromMenu(Button, app.Id, "Home"); // PROF-020 clicking a profile switches to it
                Assert.Equal(new[] { "beta.txt" }, K.TileNames(K.WaitForWindow(app.Id, "Beta fence"), "Beta")); // PROF-021 the target's fences
                Assert.True(K.WaitFor(() => K.FindWindow(app.Id, "Alpha fence") == null), "PROF-021 instead of the ones that were on screen");
                ProfileButton(main, "Home  ▾");
                var saved = K.ReadConfig(data);
                Assert.Equal("Home", saved.GetProperty("ActiveProfile").GetString()); // PROF-021 saved at once

                K.ChooseFromMenu(() => ProfileButton(main, "Home  ▾"), app.Id, "Home"); // PROF-021 the active one: nothing happens
                K.WaitForWindow(app.Id, "Beta fence");

                K.CloseMain(app);
                var cfg = K.ReadConfig(data);
                Assert.Equal(new[] { "Main", "Home" }, cfg.GetProperty("Profiles").EnumerateArray().Select(p => p.GetProperty("Name").GetString())); // PROF-032
                // PROF-021 the fences left behind (Alpha, and the Desktop fence that held beta.txt) stay with Main
                Assert.Equal(new[] { "Alpha", "Desktop" }, FenceNames(Profile(cfg, "Main").GetProperty("Fences")));
                Assert.Equal(new[] { "Beta", "Desktop" }, FenceNames(cfg.GetProperty("Fences"))); // PROF-021 PROF-001 Home's fences are on screen
                var desktopFence = cfg.GetProperty("Fences")[1].GetProperty("ItemPaths").EnumerateArray().Select(p => p.GetString());
                Assert.Equal(new[] { alpha }, desktopFence); // LAYOUT-011 what Home's fences don't place goes to the Desktop fence
            }
            finally { K.Stop(app); Ui.DeleteTempFolders(); }
        }
    }
}
