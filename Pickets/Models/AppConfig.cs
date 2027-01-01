using System.Collections.Generic;
using System.Linq;

namespace Pickets
{
    public class AppOptions
    {
        public bool RunAtStartup { get; set; } = false;
        // Older configs have no preference. InitHub resolves it after checking the startup entry.
        public bool? StartSilently { get; set; }
        public bool DoubleClickDesktopToToggleIcons { get; set; } = true;

        // Pickets has taken over the desktop (hid the real icons, Desktop fence): only once desktop
        // items are first put in a fence. Null in configs from before this existed (Services/DesktopTakeover).
        public bool? DesktopTakenOver { get; set; }

        // Pickets hides Windows' own desktop icons: saved before it does, false once they're back (or were
        // off in Explorer anyway). Still true at a start means it was killed. Null in configs from up to 1.19.1.
        public bool? DesktopIconsHidden { get; set; }

        // Continuously route newly added desktop items into fences using Rules.
        public bool AutoOrganize { get; set; } = false;

        // Double-clicking empty desktop hides/shows all fences ("peek").
        public bool DoubleClickPeekFences { get; set; } = false;

        // Check GitHub for a newer release at startup and once a day.
        public bool CheckForUpdates { get; set; } = true;

        // A version the user chose "Skip this version" for; automatic checks stay quiet about it.
        public string? SkippedVersion { get; set; }

        // While moving/resizing, fences snap to screen edges and to each other (Alt = free)…
        public bool SnapToEdges { get; set; } = true;
        // …and optionally to a 20px grid.
        public bool SnapToGrid { get; set; } = false;

        // Fences snapped one under another stay together: rolling one up pulls the ones below it
        // up, and Alt-dragging a title bar moves the whole stack (Services/FenceStacks).
        public bool MoveStacksTogether { get; set; } = true;
        // With stacks on, a plain title-bar drag moves the whole stack (and Alt-drag one fence)
        // instead of the other way round.
        public bool DragStacksTogether { get; set; } = false;
        // In a stack, opening one fence rolls the others up.
        public bool StackOneOpen { get; set; } = false;

        // System-wide shortcuts: Ctrl+Alt+H hides/shows fences, Ctrl+Alt+F searches them.
        public bool GlobalHotkeys { get; set; } = true;
        public string SearchHotkey { get; set; } = "Ctrl+Alt+F";
        public string ToggleFencesHotkey { get; set; } = "Ctrl+Alt+H";
        // Brings every fence in front of app windows until you click elsewhere (Services/FencesInFront).
        public string FrontHotkey { get; set; } = "Ctrl+Alt+Space";
        // Switches to the next desktop profile.
        public string ProfileHotkey { get; set; } = "Ctrl+Alt+P";

        // The "still running in the tray" notification is shown once, not on every minimize.
        public bool TrayHintShown { get; set; }

        // Where the Pickets window was and which page it showed, to reopen it the same way.
        public double? MainLeft { get; set; }
        public double? MainTop { get; set; }
        public double? MainWidth { get; set; }
        public double? MainHeight { get; set; }
        public bool MainMaximized { get; set; }
        public string? MainPage { get; set; }

        // Rolled-up (collapsed) fences open while the mouse rests on them.
        public bool ExpandCollapsedOnHover { get; set; } = true;

        // Pictures and videos show a preview instead of a generic file icon.
        public bool ShowThumbnails { get; set; } = true;

        // Tile labels leave out file extensions ("Budget" instead of "Budget.xlsx").
        public bool HideFileExtensions { get; set; } = false;

        // System monitor fences: how often they read (seconds), how much history the graphs
        // show (minutes), network speed in bits (Mbps) instead of bytes (MB/s), and amber/red
        // readings when something is busy, nearly full or low.
        public int MonitorIntervalSeconds { get; set; } = 2;
        public int MonitorHistoryMinutes { get; set; } = 2;
        public bool MonitorNetworkBits { get; set; } = false;
        public bool MonitorWarnColors { get; set; } = true;
        // Network info also shows the public IP, which means asking a service on the internet
        // (see SystemMonitor.PublicIpService and the privacy policy), so it's off unless turned on.
        public bool MonitorPublicIp { get; set; } = false;

        // Light or dark look; System follows Windows' app mode.
        public Pickets.Services.AppTheme Theme { get; set; } = Pickets.Services.AppTheme.System;

        // Existing configs without a language keep the interface they used before.
        public string Language { get; set; } = Services.Loc.English;
    }

    // How a desktop item is matched to a target fence by the rules engine.
    public enum RuleKind { Executable, Folder, Extensions, Any, NamePattern, OlderThan, LargerThan }

    public class FenceRule
    {
        public RuleKind Kind { get; set; } = RuleKind.Any;

        // Only used when Kind == Extensions (e.g. ".png", ".jpg"). Case-insensitive.
        public List<string> Extensions { get; set; } = new();

        // Kind == NamePattern: wildcard names, e.g. "invoice* screenshot*" (see Services/PortalFilter).
        public string Pattern { get; set; } = "";

        // Kind == OlderThan: days since last change. Kind == LargerThan: size in MB.
        public double Amount { get; set; }

        // Name of the fence to route matching items into (created if missing).
        public string TargetFence { get; set; } = "Documents";
    }

    /// <summary>A named set of fences ("Work", "Home"). The active profile's fences are
    /// AppConfig.Fences; the others wait here until switched to.</summary>
    public class DeskProfile
    {
        public string Name { get; set; } = "Profile";
        public List<FenceModel> Fences { get; set; } = new();

        // Switch to this profile when the clock reaches this time ("HH:mm"); null = never.
        public string? SwitchAt { get; set; }
        public bool WeekdaysOnly { get; set; }
    }

    public class AppConfig
    {
        public List<FenceModel> Fences { get; set; } = new();
        public AppOptions Options { get; set; } = new();

        // Empty until the first profile is made; ActiveProfile names the one whose fences are shown.
        public List<DeskProfile> Profiles { get; set; } = new();
        public string? ActiveProfile { get; set; }

        // Evaluated top-to-bottom; first match wins. Defaults mirror the one-shot import.
        public List<FenceRule> Rules { get; set; } = new()
        {
            new FenceRule { Kind = RuleKind.Executable, TargetFence = "Apps" },
            new FenceRule { Kind = RuleKind.Any,        TargetFence = "Documents" },
        };

        /// <summary>A hand-edited config.json can say null where a section or list belongs: read
        /// that as missing (its default), drop null entries, and give null lists and names their
        /// defaults, so the rest of the file is kept and nothing fails later (CFG-015).</summary>
        internal void FillGaps()
        {
            Options ??= new AppOptions();
            if (!Services.Loc.Languages.Contains(Options.Language)) Options.Language = Services.Loc.English;
            Fences = FillFences(Fences);
            Profiles = (Profiles ?? new()).Where(p => p != null).ToList();
            foreach (var p in Profiles)
            {
                p.Name ??= "Profile";
                p.Fences = FillFences(p.Fences);
            }
            Rules = Rules == null ? new AppConfig().Rules : Rules.Where(r => r != null).ToList();
            foreach (var r in Rules)
            {
                r.Extensions ??= new();
                r.Pattern ??= "";
                r.TargetFence ??= "Documents";
            }
        }

        private static List<FenceModel> FillFences(List<FenceModel>? fences)
        {
            var list = (fences ?? new()).Where(f => f != null).ToList();
            foreach (var f in list)
            {
                f.Name ??= "Fence";
                f.FolderPath ??= "";
                f.IconNames = (f.IconNames ?? new()).Where(n => n != null).ToList();
                f.ItemPaths = (f.ItemPaths ?? new()).Where(p => p != null).ToList();
                f.Tabs = (f.Tabs ?? new()).Where(t => t != null).ToList();
                foreach (var t in f.Tabs)
                {
                    t.Name ??= "Tab";
                    t.ItemPaths = (t.ItemPaths ?? new()).Where(p => p != null).ToList();
                }
            }
            return list;
        }
    }

    /// <summary>config.json's numbers: infinity and NaN, which JSON can't hold, are written as 0, so
    /// one such number never stops the settings from being saved (CFG-006). Reading is unchanged.</summary>
    internal sealed class FiniteNumberConverter : System.Text.Json.Serialization.JsonConverter<double>
    {
        public override double Read(ref System.Text.Json.Utf8JsonReader reader, System.Type typeToConvert,
                                    System.Text.Json.JsonSerializerOptions options) => reader.GetDouble();

        public override void Write(System.Text.Json.Utf8JsonWriter writer, double value,
                                   System.Text.Json.JsonSerializerOptions options) =>
            writer.WriteNumberValue(double.IsFinite(value) ? value : 0);
    }
}
