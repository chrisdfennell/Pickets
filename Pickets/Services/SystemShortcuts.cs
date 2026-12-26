using System;
using System.IO;
using Pickets.Services;

namespace Pickets
{
    internal static class SystemShortcuts
    {
        public static string CantReachMessage => Loc.Get("Shortcuts_ThisFolderCantBeReachedSo");

        /// <summary>Add the shortcuts to a portal's folder and say what happened, for the user: a
        /// folder that can't be reached is never created, and a write that fails (no access, a
        /// read-only drive) gives the reason instead of an error box (PORTAL-024).</summary>
        public static bool TryAddToFolder(string folder, out string message)
        {
            if (!Directory.Exists(folder))
            {
                message = CantReachMessage;
                return false;
            }
            try
            {
                int count = AddToFolder(folder);
                message = Loc.Format("Shortcuts_AddedSystemShortcutS", count);
                return true;
            }
            catch (Exception ex)
            {
                message = Loc.Get("Shortcuts_TheSystemShortcutsCouldntBeAdded") + ex.Message;
                return false;
            }
        }

        // Adds This PC, Control Panel, Network, Recycle Bin, and the user's home folder.
        // Returns number of links created. The folder must exist: it's never created (PORTAL-024).
        public static int AddToFolder(string folder)
        {
            if (!Directory.Exists(folder)) throw new DirectoryNotFoundException(Loc.Format("Shortcuts_CouldNotFindTheFolder", folder));
            int count = 0;

            count += CreateIfMissing(folder, "This PC.lnk", @"::{20D04FE0-3AEA-1069-A2D8-08002B30309D}");
            count += CreateIfMissing(folder, "Control Panel.lnk", @"shell:ControlPanelFolder");
            count += CreateIfMissing(folder, "Network.lnk", @"::{F02C1A0D-BE21-4350-88B0-7367FC96EF3C}");
            count += CreateIfMissing(folder, "Recycle Bin.lnk", @"::{645FF040-5081-101B-9F08-00AA002F954E}");

            var user = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            var userLinkName = $"{Path.GetFileName(user)}.lnk";
            count += CreateIfMissing(folder, userLinkName, user);

            return count;
        }

        private static int CreateIfMissing(string destFolder, string linkName, string target)
        {
            var linkPath = Path.Combine(destFolder, linkName);
            if (File.Exists(linkPath)) return 0;

            // NOTE: parameter is args (not 'arguments')
            ShellLink.CreateShortcut(
                linkPath,
                target,
                args: null,
                workingDir: null,
                iconPath: null,
                iconIndex: 0);

            return 1;
        }
    }
}