using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Threading;
using Pickets.Services;
using Xunit;

namespace Pickets.Tests.Specs
{
    /// <summary>
    /// Helpers for the CFG/LAYOUT/PROF/UPD/DIAG/REL spec tests. MainWindow's settings code runs on
    /// an object made without its constructor, with its settings file in a temp folder, so no
    /// window, tray icon or desktop hook is created and the real %AppData%\Pickets is never
    /// touched. What depends on PICKETS_SANDBOX (read once per process) is tested by starting
    /// Pickets.exe in a sandbox, in tests/Pickets.UiTests/Specs.
    /// </summary>
    internal static class CfgSpecKit
    {
        private const BindingFlags Any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;

        public static string RepoRoot()
        {
            var dir = new DirectoryInfo(Path.GetDirectoryName(typeof(CfgSpecKit).Assembly.Location)!);
            while (dir != null && !File.Exists(Path.Combine(dir.FullName, "Pickets.sln"))) dir = dir.Parent;
            return dir?.FullName ?? throw new DirectoryNotFoundException("No Pickets.sln above the test assembly.");
        }

        public static string ReadRepoFile(string relative) => File.ReadAllText(Path.Combine(RepoRoot(), relative));

        public static string TempDir()
        {
            var dir = Path.Combine(Path.GetTempPath(), "Pickets.CfgSpecTests", Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            return dir;
        }

        public static void Delete(string dir)
        {
            try { Directory.Delete(dir, recursive: true); } catch { /* temp; the OS cleans it */ }
        }

        public static T Uninitialized<T>() => (T)RuntimeHelpers.GetUninitializedObject(typeof(T));

        public static void Set(object target, string field, object? value) =>
            FindField(target.GetType(), field).SetValue(target, value);

        public static object? Get(object target, string member)
        {
            for (var t = target.GetType(); t != null; t = t.BaseType)
            {
                var f = t.GetField(member, Any | BindingFlags.DeclaredOnly);
                if (f != null) return f.GetValue(target);
                var p = t.GetProperty(member, Any | BindingFlags.DeclaredOnly);
                if (p != null) return p.GetValue(target);
            }
            throw new MissingMemberException(target.GetType().Name, member);
        }

        public static object? Call(object target, string method, params object?[] args)
        {
            try { return target.GetType().GetMethod(method, Any)!.Invoke(target, args); }
            catch (TargetInvocationException e) when (e.InnerException != null)
            {
                System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(e.InnerException).Throw();
                throw;
            }
        }

        private static FieldInfo FindField(Type type, string name)
        {
            for (var t = type; t != null; t = t.BaseType)
                if (t.GetField(name, Any | BindingFlags.DeclaredOnly) is { } f) return f;
            throw new MissingFieldException(type.Name, name);
        }

        /// <summary>A MainWindow (no constructor run) whose settings live in <paramref name="dir"/>.</summary>
        public static MainWindow SettingsWindow(string dir, AppConfig? config = null)
        {
            var w = Uninitialized<MainWindow>();
            Set(w, "_configPath", Path.Combine(dir, "config.json"));
            Set(w, "_config", config ?? new AppConfig());
            return w;
        }

        public static AppConfig ConfigOf(MainWindow w) => (AppConfig)Get(w, "_config")!;

        /// <summary>Runs <paramref name="body"/> on its own STA thread (WPF objects need one).</summary>
        public static void Sta(Action body)
        {
            Exception? error = null;
            var t = new Thread(() => { try { body(); } catch (Exception e) { error = e; } });
            t.SetApartmentState(ApartmentState.STA);
            t.Start();
            Assert.True(t.Join(TimeSpan.FromSeconds(60)), "The STA test body didn't finish.");
            if (error != null) System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(error).Throw();
        }

        /// <summary>Raises a DispatcherTimer's Tick the way the dispatcher would.</summary>
        public static void FireTick(System.Windows.Threading.DispatcherTimer timer) =>
            typeof(System.Windows.Threading.DispatcherTimer).GetMethod("FireTick", BindingFlags.Instance | BindingFlags.NonPublic)!
                .Invoke(timer, Array.Empty<object>());
    }

    public class ConfigSpecTests : IDisposable
    {
        private readonly string _dir = CfgSpecKit.TempDir();
        public void Dispose() => CfgSpecKit.Delete(_dir);

        private string ConfigPath => Path.Combine(_dir, "config.json");
        private string BackupPath => ConfigPath + ".bak";

        // ----- The settings file -----

        [Fact]
        public void The_settings_folder_of_a_normal_copy_is_AppData_Pickets()
        {
            var appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            Assert.False(Sandbox.IsActive, "CFG-032 the tests run without a sandbox");
            // CFG-001 CFG-032 the settings folder of a normal copy is %AppData%\Pickets
            Assert.Equal(Path.Combine(appData, "Pickets"), Sandbox.DataDir);
            Assert.Equal("", Sandbox.InstanceSuffix); // CFG-033 a normal copy has no suffix
        }

        [Fact]
        public void Saving_writes_indented_json_with_enum_names_and_keeps_the_previous_file_as_bak()
        {
            var w = CfgSpecKit.SettingsWindow(_dir, new AppConfig { Fences = { new FenceModel { Name = "First" } } });
            CfgSpecKit.Call(w, "SaveConfig");

            Assert.True(File.Exists(ConfigPath), "CFG-002 the first save writes config.json");
            Assert.False(File.Exists(BackupPath), "CFG-003 the very first save makes no backup");
            var first = File.ReadAllText(ConfigPath);
            Assert.True(first.Contains("\n  \"Fences\"") || first.Contains("\r\n  \"Fences\""), "CFG-002 config.json is indented JSON");
            Assert.True(first.Contains("\"Theme\": \"System\""), "CFG-002 enum values are written as names");

            CfgSpecKit.ConfigOf(w).Fences[0].Name = "Second";
            CfgSpecKit.Call(w, "SaveConfig");

            Assert.True(File.ReadAllText(ConfigPath).Contains("\"Second\""), "CFG-002 every save writes the current settings");
            // CFG-003 the config.json that was replaced is kept as config.json.bak
            Assert.Equal(first, File.ReadAllText(BackupPath));
            Assert.False(File.Exists(ConfigPath + ".tmp"), "CFG-003 no .tmp file is left behind");
        }

        [Fact]
        public void A_save_that_fails_deletes_its_temporary_file_and_leaves_config_json_alone()
        {
            var w = CfgSpecKit.SettingsWindow(_dir, new AppConfig { Fences = { new FenceModel { Name = "Kept" } } });
            CfgSpecKit.Call(w, "SaveConfig");
            CfgSpecKit.Call(w, "SaveConfig");
            var before = File.ReadAllText(ConfigPath);
            File.SetAttributes(ConfigPath, FileAttributes.ReadOnly);
            try
            {
                CfgSpecKit.ConfigOf(w).Fences[0].Name = "Lost";
                var error = Record.Exception(() => CfgSpecKit.Call(w, "SaveConfig"));
                Assert.True(error == null, "CFG-004 a failing save doesn't throw: " + error);
                // CFG-004 config.json stays as it was
                Assert.Equal(before, File.ReadAllText(ConfigPath));
                Assert.False(File.Exists(ConfigPath + ".tmp"), "CFG-004 the temporary file is deleted");
            }
            finally { File.SetAttributes(ConfigPath, FileAttributes.Normal); }
        }

        [Fact]
        public void A_number_JSON_cant_hold_is_saved_as_0()
        {
            var cfg = new AppConfig { Fences = { new FenceModel { Name = "Kept" } } };
            cfg.Rules.Insert(0, new FenceRule { Kind = RuleKind.OlderThan, Amount = double.PositiveInfinity, TargetFence = "Archive" });
            cfg.Options.MainLeft = double.NaN;
            var w = CfgSpecKit.SettingsWindow(_dir, cfg);
            CfgSpecKit.Call(w, "SaveConfig");

            Assert.True(File.Exists(ConfigPath), "CFG-006 infinity or NaN doesn't stop config.json from being saved");
            using var doc = JsonDocument.Parse(File.ReadAllText(ConfigPath));
            // CFG-006 the rule's infinity is saved as 0
            Assert.Equal(0, doc.RootElement.GetProperty("Rules")[0].GetProperty("Amount").GetDouble());
            // CFG-006 a NaN window position is saved as 0
            Assert.Equal(0, doc.RootElement.GetProperty("Options").GetProperty("MainLeft").GetDouble());
            Assert.Equal("Kept", doc.RootElement.GetProperty("Fences")[0].GetProperty("Name").GetString()); // CFG-006 the rest is saved as usual
        }

        [Fact]
        public void A_config_from_an_older_version_that_is_only_a_list_of_fences_is_read()
        {
            File.WriteAllText(ConfigPath, """[ { "Name": "Old", "ItemPaths": [ "C:\\x.txt" ] } ]""");
            var w = CfgSpecKit.SettingsWindow(_dir);
            CfgSpecKit.Call(w, "LoadConfig");
            var cfg = CfgSpecKit.ConfigOf(w);
            // CFG-005 the list becomes the fences
            Assert.Equal("Old", Assert.Single(cfg.Fences).Name);
            Assert.True(cfg.Options.CheckForUpdates && cfg.Rules.Count == 2, "CFG-005 the rest takes its defaults");
        }

        [Fact]
        public void Settings_missing_from_config_json_take_their_defaults()
        {
            File.WriteAllText(ConfigPath, """{ "Fences": [ { "Name": "Only" } ], "Options": { "SnapToGrid": true } }""");
            var w = CfgSpecKit.SettingsWindow(_dir);
            CfgSpecKit.Call(w, "LoadConfig");
            var cfg = CfgSpecKit.ConfigOf(w);
            Assert.True(cfg.Options.SnapToGrid, "CFG-005 settings in the file are read");
            Assert.True(cfg.Options.CheckForUpdates, "CFG-005 a missing setting takes its default");
            // CFG-005 missing rules take the default rules
            Assert.Equal(new[] { "Apps", "Documents" }, cfg.Rules.Select(r => r.TargetFence));
            Assert.Empty(cfg.Profiles);
        }

        // ----- A damaged settings file -----

        [Fact]
        public void A_missing_config_json_is_restored_from_the_backup_without_asking()
        {
            File.WriteAllText(BackupPath, """{ "Fences": [ { "Name": "FromBackup" } ] }""");
            var w = CfgSpecKit.SettingsWindow(_dir);
            // No message is shown here: one would need an STA thread and throw on this one.
            CfgSpecKit.Call(w, "LoadConfig");
            // CFG-010 the fences come from config.json.bak
            Assert.Equal("FromBackup", Assert.Single(CfgSpecKit.ConfigOf(w).Fences).Name);
        }

        [Fact]
        public void With_neither_file_it_is_a_first_start_with_a_new_config()
        {
            var w = CfgSpecKit.SettingsWindow(_dir, new AppConfig());
            CfgSpecKit.Call(w, "LoadConfig");
            var cfg = CfgSpecKit.ConfigOf(w);
            Assert.True(cfg.Fences.Count == 0 && cfg.Profiles.Count == 0, "CFG-013 a first start has a new, empty config");
            Assert.False(File.Exists(ConfigPath), "CFG-013 loading writes nothing");
        }

        [Fact]
        public void Reading_a_damaged_file_fails_instead_of_returning_half_a_config()
        {
            File.WriteAllText(ConfigPath, "{ \"Fences\": [ { \"Name\": \"Half");
            var args = new object?[] { ConfigPath, null };
            var ok = (bool)typeof(MainWindow).GetMethod("TryReadConfig", BindingFlags.NonPublic | BindingFlags.Static)!.Invoke(null, args)!;
            Assert.False(ok, "CFG-011 a damaged config.json counts as unreadable");
        }

        [Fact]
        public void Null_sections_take_their_defaults_and_the_file_is_kept()
        {
            File.WriteAllText(ConfigPath, """{ "Fences": null, "Options": null, "Profiles": null, "ActiveProfile": "Work", "Rules": null }""");
            var w = CfgSpecKit.SettingsWindow(_dir);
            CfgSpecKit.Call(w, "LoadConfig");
            var cfg = CfgSpecKit.ConfigOf(w);
            Assert.True(cfg.Options != null && cfg.Options.CheckForUpdates, "CFG-015 null Options are the default settings");
            Assert.True(cfg.Fences != null && cfg.Fences.Count == 0, "CFG-015 null Fences are no fences");
            Assert.True(cfg.Profiles != null && cfg.Profiles.Count == 0, "CFG-015 null Profiles are no profiles");
            // CFG-015 null Rules are the default rules
            Assert.Equal(new[] { "Apps", "Documents" }, cfg.Rules?.Select(r => r.TargetFence));
            Assert.True(cfg.ActiveProfile == "Work", "CFG-015 the rest of the file is kept");
            Assert.True(File.Exists(ConfigPath) && Directory.GetFiles(_dir, "config.damaged-*").Length == 0,
                        "CFG-015 the file isn't set aside as damaged");
        }

        [Fact]
        public void Null_entries_lists_and_names_inside_the_lists_are_filled()
        {
            File.WriteAllText(ConfigPath, """
                {
                  "Fences": [ null, { "Name": null, "FolderPath": null, "IconNames": null, "ItemPaths": null, "Tabs": [ null, { "Name": null, "ItemPaths": null } ] } ],
                  "Profiles": [ null, { "Name": null, "Fences": [ null, { "Name": "Away", "ItemPaths": [ "C:\\a.txt", null ] } ] } ],
                  "Rules": [ null, { "Kind": "Any", "TargetFence": null, "Extensions": null, "Pattern": null } ]
                }
                """);
            var args = new object?[] { ConfigPath, null };
            var ok = (bool)typeof(MainWindow).GetMethod("TryReadConfig", BindingFlags.NonPublic | BindingFlags.Static)!.Invoke(null, args)!;
            var cfg = (AppConfig)args[1]!;
            Assert.True(ok, "CFG-015 null entries don't make the file unreadable");

            var fence = Assert.Single(cfg.Fences);
            Assert.True(fence.Name == "Fence" && fence.FolderPath == "" && fence.IconNames.Count == 0 && fence.ItemPaths.Count == 0,
                        "CFG-015 a fence's null name and lists get their defaults");
            var tab = Assert.Single(fence.Tabs);
            Assert.True(tab.Name == "Tab" && tab.ItemPaths.Count == 0, "CFG-015 a tab's null name and items get their defaults");

            var profile = Assert.Single(cfg.Profiles);
            Assert.True(profile.Name == "Profile", "CFG-015 a profile's null name is Profile");
            // CFG-015 a profile's fences are filled the same way: null entries and null items dropped
            Assert.Equal(new[] { "C:\\a.txt" }, Assert.Single(profile.Fences).ItemPaths);

            var rule = Assert.Single(cfg.Rules);
            Assert.True(rule.TargetFence == "Documents" && rule.Extensions.Count == 0 && rule.Pattern == "",
                        "CFG-015 a rule's null fence goes to Documents, its null lists are empty");
        }

        [Fact]
        public void A_damaged_copy_never_overwrites_an_earlier_one()
        {
            var now = new DateTime(2026, 12, 3, 14, 5, 9);
            var first = MainWindow.FreeDamagedPath(_dir, now);
            Assert.Equal(Path.Combine(_dir, "config.damaged-20261203-140509.json"), first); // CFG-011 the name
            File.WriteAllText(first, "damaged once");
            var second = MainWindow.FreeDamagedPath(_dir, now);
            // CFG-011 a second damage in the same second gets -2
            Assert.Equal(Path.Combine(_dir, "config.damaged-20261203-140509-2.json"), second);
            File.WriteAllText(second, "damaged twice");
            // CFG-011 and a third -3
            Assert.Equal(Path.Combine(_dir, "config.damaged-20261203-140509-3.json"), MainWindow.FreeDamagedPath(_dir, now));
        }

        [Fact]
        public void A_damaged_config_that_stayed_in_place_never_becomes_the_backup()
        {
            File.WriteAllText(ConfigPath, "damaged");
            File.WriteAllText(BackupPath, "last good");
            var w = CfgSpecKit.SettingsWindow(_dir);
            CfgSpecKit.Set(w, "_skipBackupOnce", true); // what LoadConfig sets when the rename failed

            CfgSpecKit.Call(w, "SaveConfig");
            Assert.True(File.ReadAllText(BackupPath) == "last good", "CFG-014 the save leaves config.json.bak alone");
            Assert.True(File.ReadAllText(ConfigPath).Contains("\"Fences\""), "CFG-014 config.json now holds the good config");

            CfgSpecKit.Call(w, "SaveConfig");
            Assert.True(File.ReadAllText(BackupPath).Contains("\"Fences\""), "CFG-014 later saves keep a backup again");
        }

        [Fact]
        public void At_start_a_copy_only_refreshes_its_own_startup_entry()
        {
            const string installed = @"C:\Program Files\Pickets\Pickets.exe";
            const string portable = @"D:\Tools\Pickets-x64-portable.exe";
            bool Exists(string p) => p == installed || p == portable;

            Assert.False(StartupHelper.ShouldRefreshAtStart(true, $"\"{installed}\"", portable, Exists),
                         "CFG-041 a portable copy leaves the installed copy's entry alone");
            Assert.True(StartupHelper.ShouldRefreshAtStart(true, $"\"{installed}\"", installed, Exists),
                        "CFG-041 an entry pointing at this copy is written again");
            Assert.True(StartupHelper.ShouldRefreshAtStart(false, installed.ToUpperInvariant(), installed, Exists),
                        "CFG-041 the path matches without quotes and in any case");
            Assert.True(StartupHelper.ShouldRefreshAtStart(false, "\"C:\\Old\\Pickets.exe\"", installed, Exists),
                        "CFG-041 an entry pointing at a file that is gone is taken over");
            Assert.True(StartupHelper.ShouldRefreshAtStart(true, null, portable, Exists),
                        "CFG-041 no entry while the setting is on: written for this copy");
            Assert.False(StartupHelper.ShouldRefreshAtStart(false, null, portable, Exists),
                         "CFG-041 no entry and the setting off: nothing is written");
        }

        [Fact]
        public void Only_the_Start_with_Windows_switch_changes_the_startup_entry()
        {
            Assert.False(StartupHelper.SwitchChangesEntry(shownBefore: true, now: true),
                         "CFG-042 another switch flipped while Start with Windows shows on: the entry is left alone");
            Assert.False(StartupHelper.SwitchChangesEntry(shownBefore: false, now: false),
                         "CFG-042 another switch flipped while it shows off: nothing is deleted");
            Assert.True(StartupHelper.SwitchChangesEntry(shownBefore: false, now: true),
                        "CFG-042 turning it on writes the entry");
            Assert.True(StartupHelper.SwitchChangesEntry(shownBefore: true, now: false),
                        "CFG-042 turning it off deletes the entry");
        }

        // ----- What config.json holds -----

        [Fact]
        public void Config_json_has_five_top_level_entries()
        {
            var w = CfgSpecKit.SettingsWindow(_dir);
            CfgSpecKit.Call(w, "SaveConfig");
            using var doc = JsonDocument.Parse(File.ReadAllText(ConfigPath));
            // CFG-020 Fences, Options, Profiles, ActiveProfile and Rules
            Assert.Equal(new[] { "Fences", "Options", "Profiles", "ActiveProfile", "Rules" },
                         doc.RootElement.EnumerateObject().Select(p => p.Name));
        }

        [Fact]
        public void A_new_config_has_no_fences_or_profiles_and_two_rules()
        {
            var cfg = new AppConfig();
            Assert.True(cfg.Fences.Count == 0 && cfg.Profiles.Count == 0 && cfg.ActiveProfile == null,
                        "CFG-021 no fences, no profiles, no active profile");
            // CFG-021 programs go to Apps, anything else to Documents
            Assert.Equal(new[] { (RuleKind.Executable, "Apps"), (RuleKind.Any, "Documents") },
                         cfg.Rules.Select(r => (r.Kind, r.TargetFence)));
        }

        [Fact]
        public void The_options_of_this_area_have_their_defaults()
        {
            var o = new AppOptions();
            Assert.False(o.RunAtStartup, "CFG-022 start with Windows is off by default");
            Assert.True(o.CheckForUpdates, "CFG-022 update checks are on by default");
            Assert.Null(o.SkippedVersion); // CFG-022 no skipped version
        }

        // ----- Sandbox -----

        [Fact]
        public void Without_a_sandbox_the_desktop_is_the_users_and_the_public_one()
        {
            // CFG-032 the user's desktop plus the public desktop
            Assert.Equal(new[]
            {
                Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),
                Environment.GetFolderPath(Environment.SpecialFolder.CommonDesktopDirectory),
            }, Sandbox.DesktopRoots);
            // CFG-032 new desktop files go to the user's desktop
            Assert.Equal(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), Sandbox.UserDesktop);
        }
    }
}
