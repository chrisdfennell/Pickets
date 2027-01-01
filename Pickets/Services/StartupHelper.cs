using Microsoft.Win32;
using System;
using System.IO;

namespace Pickets
{
    internal static class StartupHelper
    {
        private const string RUN_KEY = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string VALUE_NAME = "Pickets";
        private const string StartupArgument = "--startup";

        internal static string StartupCommand(string exe) => $"\"{exe}\" {StartupArgument}";

        internal static bool IsWindowsStartup(string[] args) =>
            Array.Exists(args, arg => arg.Equals(StartupArgument, StringComparison.OrdinalIgnoreCase));

        internal static bool ShouldStartSilently(bool windowsStartup, bool firstRun, AppOptions options) =>
            windowsStartup && !firstRun && options.RunAtStartup && options.StartSilently == true;

        public static void SetRunAtStartup(bool enable)
        {
            if (Pickets.Services.Sandbox.IsActive) return; // a sandbox never starts with Windows
            using var key = Registry.CurrentUser.OpenSubKey(RUN_KEY, writable: true) ??
                            Registry.CurrentUser.CreateSubKey(RUN_KEY, true);
            if (key == null) return;

            if (enable)
            {
                // ProcessPath also identifies a single-file portable exe under its actual name.
                if (Environment.ProcessPath is { } exe)
                    key.SetValue(VALUE_NAME, StartupCommand(exe));
            }
            else
            {
                if (key.GetValue(VALUE_NAME) != null)
                    key.DeleteValue(VALUE_NAME, throwOnMissingValue: false);
            }
        }

        /// <summary>Whether a change on the Settings page writes or deletes the startup entry (CFG-042):
        /// only when the Start with Windows switch itself moved. Every switch shares one handler, and
        /// writing on any of them would point the entry at this copy even when it is another copy's.</summary>
        internal static bool SwitchChangesEntry(bool shownBefore, bool now) => shownBefore != now;

        /// <summary>Whether the startup entry should be written again when Pickets starts (CFG-041).</summary>
        /// Only this copy's own entry is kept up to date: missing while the setting is on, pointing at
        /// this exe, or pointing at a file that is gone. Another copy's entry (the installed Pickets,
        /// when a portable one starts; they share their settings) is left alone.
        internal static bool ShouldRefreshAtStart(bool settingOn, string? entry, string thisExe, Func<string, bool> exists)
        {
            if (string.IsNullOrWhiteSpace(entry)) return settingOn;
            // Both the old path-only entry and the current command can point at another copy.
            var target = entry.Trim();
            int endQuote = target.StartsWith('"') ? target.IndexOf('"', 1) : -1;
            if (endQuote > 0)
                target = target[1..endQuote];
            else if (target.EndsWith(" " + StartupArgument, StringComparison.OrdinalIgnoreCase))
                target = target[..^StartupArgument.Length].TrimEnd();
            return string.Equals(target, thisExe, StringComparison.OrdinalIgnoreCase) || !exists(target);
        }

        /// <summary>At start: write the entry again for this copy when it is this copy's (CFG-041).</summary>
        public static void RefreshAtStart(bool settingOn)
        {
            if (Pickets.Services.Sandbox.IsActive || Environment.ProcessPath is not { } exe) return;
            string? entry;
            using (var key = Registry.CurrentUser.OpenSubKey(RUN_KEY, false))
                entry = key?.GetValue(VALUE_NAME) as string;
            if (ShouldRefreshAtStart(settingOn, entry, exe, File.Exists))
                SetRunAtStartup(true);
        }

        public static bool IsRunAtStartupEnabled()
        {
            if (Pickets.Services.Sandbox.IsActive) return false;
            using var key = Registry.CurrentUser.OpenSubKey(RUN_KEY, false);
            var val = key?.GetValue(VALUE_NAME) as string;
            return !string.IsNullOrEmpty(val);
        }
    }
}
