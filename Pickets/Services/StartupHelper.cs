using Microsoft.Win32;
using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;

namespace Pickets
{
    internal static class StartupHelper
    {
        private const string RUN_KEY = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string VALUE_NAME = "Pickets";

        public static void SetRunAtStartup(bool enable)
        {
            if (Pickets.Services.Sandbox.IsActive) return; // a sandbox never starts with Windows
            using var key = Registry.CurrentUser.OpenSubKey(RUN_KEY, writable: true) ??
                            Registry.CurrentUser.CreateSubKey(RUN_KEY, true);
            if (key == null) return;

            if (enable)
            {
                var exe = GetExecutablePath();
                key.SetValue(VALUE_NAME, $"\"{exe}\"");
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
            var target = entry.Trim().Trim('"');
            return string.Equals(target, thisExe, StringComparison.OrdinalIgnoreCase) || !exists(target);
        }

        /// <summary>At start: write the entry again for this copy when it is this copy's (CFG-041).</summary>
        public static void RefreshAtStart(bool settingOn)
        {
            if (Pickets.Services.Sandbox.IsActive) return;
            string? entry;
            using (var key = Registry.CurrentUser.OpenSubKey(RUN_KEY, false))
                entry = key?.GetValue(VALUE_NAME) as string;
            if (ShouldRefreshAtStart(settingOn, entry, GetExecutablePath(), File.Exists))
                SetRunAtStartup(true);
        }

        public static bool IsRunAtStartupEnabled()
        {
            if (Pickets.Services.Sandbox.IsActive) return false;
            using var key = Registry.CurrentUser.OpenSubKey(RUN_KEY, false);
            var val = key?.GetValue(VALUE_NAME) as string;
            return !string.IsNullOrEmpty(val);
        }

        private static string GetExecutablePath()
        {
            var exe = Process.GetCurrentProcess().MainModule?.FileName;
            if (!string.IsNullOrEmpty(exe) && File.Exists(exe)) return exe!;
            exe = Assembly.GetEntryAssembly()?.Location;
            return exe ?? "";
        }
    }
}