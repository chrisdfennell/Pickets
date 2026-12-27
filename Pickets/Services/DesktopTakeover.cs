using System;
using System.Collections.Generic;
using System.Linq;

namespace Pickets.Services
{
    /// <summary>
    /// Pickets leaves the desktop alone until desktop items are first put in a fence (Auto-Import,
    /// dragging items in, restoring a layout…). Only then does it hide the real desktop icons and
    /// show everything not in another fence in the Desktop fence. A fresh start changes nothing.
    /// </summary>
    internal static class DesktopTakeover
    {
        // DESK-043: a user-named fence keeps its name, even when closed.
        public static string DesktopLabel(IEnumerable<string> names, string translated) =>
            names.Contains(translated, StringComparer.OrdinalIgnoreCase) ? MainWindow.CatchAllFenceName : translated;

        /// <summary>Whether Pickets has taken over: the saved answer, or for a config from before
        /// it was saved, whether any fence holds desktop items.</summary>
        public static bool IsTakenOver(bool? saved, IEnumerable<FenceModel> fences) =>
            saved ?? HoldsDesktopItems(fences);

        /// <summary>Whether any fence holds desktop items (portals and system monitors don't).</summary>
        public static bool HoldsDesktopItems(IEnumerable<FenceModel> fences) =>
            fences.Any(f => f.HoldsDesktopItems && f.ItemPaths.Count > 0);

        /// <summary>Whether a double-click on empty desktop toggles Windows' own icons: only once
        /// Pickets has taken over, so a fresh install never hides them (DESK-095).</summary>
        public static bool DoubleClickTogglesIcons(bool toggleIconsSetting, bool takenOver) =>
            toggleIconsSetting && takenOver;

        /// <summary>Whether desktop double-clicks need watching at all.</summary>
        public static bool WatchDoubleClicks(bool peekFencesSetting, bool toggleIconsSetting, bool takenOver) =>
            peekFencesSetting || DoubleClickTogglesIcons(toggleIconsSetting, takenOver);
    }
}
