using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Enumeration;
using System.Linq;

namespace Pickets.Services
{
    /// <summary>
    /// Classifies desktop items and maps them to a target fence using the user's rules.
    /// Shared by the one-shot Auto-Import and the continuous auto-organize watcher.
    /// </summary>
    public static class DesktopRules
    {
        public static bool IsExecutableTarget(string? targetPath)
        {
            if (string.IsNullOrWhiteSpace(targetPath)) return false;
            string ext = Path.GetExtension(targetPath).ToLowerInvariant();
            return ext is ".exe" or ".bat" or ".cmd" or ".ps1" or ".msi" or ".appref-ms";
        }

        /// <summary>The fence Auto-Import puts an item in: Windows' own items in "System", apps
        /// (as the Apps rule sees them, never a folder) in "Apps", everything else in "Documents"
        /// (ORG-060, ORG-061).</summary>
        internal static string AutoImportFence(string path, bool isSpecial) =>
            isSpecial ? "System" : !Directory.Exists(path) && IsExecutableItem(path) ? "Apps" : "Documents";

        // ORG-069: an ID from an imported layout must match the original group and kind.
        internal static string? ImportLabel(FenceModel fence)
        {
            if (!fence.HoldsDesktopItems || fence.AutoImportId != fence.Name) return null;
            return fence.AutoImportId switch
            {
                "Apps" => Loc.Get("Import_Apps"),
                "Documents" => Loc.Get("Import_Documents"),
                "System" => Loc.Get("Import_System"),
                _ => null
            };
        }

        /// <summary>True if the item is (or points at) a runnable application.</summary>
        public static bool IsExecutableItem(string path)
        {
            string ext = Path.GetExtension(path).ToLowerInvariant();
            if (ext is ".exe" or ".bat" or ".cmd" or ".ps1" or ".msi" or ".appref-ms" or ".url")
                return true;

            if (ext == ".lnk")
            {
                try { return IsExecutableTarget(ShellLink.GetShortcutTarget(path)); }
                catch { return false; }
            }
            return false;
        }

        /// <summary>
        /// Returns the name of the fence the item should land in, or null if no rule matches.
        /// Rules are evaluated top-to-bottom; first match wins.
        /// </summary>
        public static string? ResolveTargetFence(string path, IEnumerable<FenceRule> rules, DateTime? now = null)
        {
            bool isDir = Directory.Exists(path);
            string ext = Path.GetExtension(path).ToLowerInvariant();
            string name = Path.GetFileName(path);

            foreach (var rule in rules)
            {
                bool match = rule.Kind switch
                {
                    RuleKind.Executable => !isDir && IsExecutableItem(path),
                    RuleKind.Folder => isDir,
                    RuleKind.Extensions => !isDir && rule.Extensions
                        .Any(e => string.Equals(e, ext, StringComparison.OrdinalIgnoreCase)),
                    RuleKind.NamePattern => PortalFilter.ParsePatterns(rule.Pattern)
                        .Any(p => FileSystemName.MatchesSimpleExpression(p, name, ignoreCase: true)),
                    RuleKind.OlderThan => rule.Amount > 0 &&
                        LastWrite(path, isDir) < AgeCutoff(now ?? DateTime.Now, rule.Amount),
                    RuleKind.LargerThan => !isDir && rule.Amount > 0 &&
                        SizeOf(path) > rule.Amount * 1024 * 1024,
                    RuleKind.Any => true,
                    _ => false
                };

                if (match) return rule.TargetFence;
            }
            return null;
        }

        /// <summary>The moment an item must have last changed before to be older than <paramref name="days"/>.
        /// A number reaching back past the year 1 (or infinity) gives DateTime.MinValue, which nothing is
        /// older than, instead of throwing (ORG-006).</summary>
        internal static DateTime AgeCutoff(DateTime now, double days) =>
            days >= (now - DateTime.MinValue).TotalDays ? DateTime.MinValue : now.AddDays(-days);

        private static DateTime LastWrite(string path, bool isDir)
        {
            try
            {
                // Windows reports 1601 for an item that's gone; that must not count as "old".
                if (isDir ? !Directory.Exists(path) : !File.Exists(path)) return DateTime.MaxValue;
                return isDir ? Directory.GetLastWriteTime(path) : File.GetLastWriteTime(path);
            }
            catch { return DateTime.MaxValue; } // unreadable: never "old"
        }

        private static long SizeOf(string path)
        {
            try { return new FileInfo(path).Length; }
            catch { return 0; }
        }
    }
}
