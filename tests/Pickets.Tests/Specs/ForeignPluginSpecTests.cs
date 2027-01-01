using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Win32;
using Pickets.Services;
using Xunit;

namespace Pickets.Tests.Specs
{
    /// <summary>docs/specs/items.md, ITEM-074 and ITEM-139: other programs' Explorer plug-ins can't freeze the fences.
    /// One waiting for a service that never answers did (issue #48).</summary>
    [Collection("Measures time")]
    public class ForeignPluginSpecTests
    {
        // ----- ITEM-139: icons -----

        // The icon-overlay plug-ins registered on this PC: Windows' own Offline Files is always there.
        private static List<string> OverlayPlugins()
        {
            var dlls = new List<string>();
            using var root = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\ShellIconOverlayIdentifiers");
            foreach (var name in root?.GetSubKeyNames() ?? Array.Empty<string>())
            {
                using var key = root!.OpenSubKey(name);
                using var server = Registry.ClassesRoot.OpenSubKey($@"CLSID\{key?.GetValue(null)}\InprocServer32");
                if (server?.GetValue(null) is string dll) dlls.Add(Path.GetFileName(Environment.ExpandEnvironmentVariables(dll.Trim('"'))));
            }
            return dlls.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        }

        private static List<string> Loaded(List<string> dlls)
        {
            using var me = Process.GetCurrentProcess();
            return me.Modules.Cast<ProcessModule>().Select(m => m.ModuleName).Where(m => dlls.Contains(m, StringComparer.OrdinalIgnoreCase)).ToList();
        }

        [Fact]
        public void Icons_come_without_loading_other_programs_overlay_plugins()
        {
            var dir = Directory.CreateTempSubdirectory("PicketsPlugins").FullName;
            try
            {
                var url = Path.Combine(dir, "site.url");
                File.WriteAllText(url, "[InternetShortcut]\r\nURL=https://example.com/\r\n");
                var txt = Path.Combine(dir, "notes.txt");
                File.WriteAllText(txt, "x");
                var lnk = Path.Combine(dir, "nowhere.lnk");
                var plugins = OverlayPlugins();
                var before = Loaded(plugins);
                Pickets.Tests.ItemFindSpecs.ItemSpecTests.Sta(() =>
                {
                    ShellLink.CreateShortcut(lnk, "shell:::{20D04FE0-3AEA-1069-A2D8-08002B30309D}");
                    foreach (var path in new[] { url, txt, lnk, dir, Path.Combine(dir, "gone.url"), Path.Combine(dir, "gone.lnk"), Path.Combine(dir, "gone.docx") })
                        Assert.True(IconHelper.GetImageSourceForPath(path) != null, "ITEM-139 there is an icon for " + Path.GetFileName(path));
                    return 0;
                });
                var news = Loaded(plugins).Except(before).ToList();
                Assert.True(news.Count == 0, "ITEM-139 no overlay plug-in was loaded, but: " + string.Join(", ", news));
            }
            finally { Directory.Delete(dir, true); }
        }

        [Fact]
        public void An_icon_Windows_is_still_fetching_is_asked_for_again()
        {
            int asked = 0;
            Assert.True(ShellThumbnail.WhenReady(() => ++asked < 4 ? ShellThumbnail.E_PENDING : 0, 5000) == 0 && asked == 4,
                "ITEM-144 not ready yet means ask again");

            asked = 0;
            Assert.True(ShellThumbnail.WhenReady(() => { asked++; return unchecked((int)0x80004005); }, 5000) != 0 && asked == 1,
                "ITEM-144 any other answer counts at once");

            var waited = Stopwatch.StartNew();
            Assert.True(ShellThumbnail.WhenReady(() => ShellThumbnail.E_PENDING, 200) == ShellThumbnail.E_PENDING && waited.ElapsedMilliseconds >= 150, // Windows' clock for the time limit moves in steps of about 16 ms
                "ITEM-144 and it ends when the icon never gets ready");
        }

        // ----- ITEM-074: the right-click menu -----

        private static async Task<MenuThread.Outcome> Within(Task<MenuThread.Outcome> menu, int ms, string what)
        {
            Assert.True(await Task.WhenAny(menu, Task.Delay(ms)) == menu, what);
            return await menu;
        }

        [Fact]
        public async Task A_menu_entry_that_never_answers_holds_up_nobody()
        {
            var menus = new MenuThread(TimeSpan.FromSeconds(3)); // far more than a busy PC takes to get going
            int gaveUp = 0;
            menus.GaveUp += () => Interlocked.Increment(ref gaveUp);
            using var answers = new ManualResetEventSlim();
            bool? lateMenuShown = null;

            // A busy build machine can need seconds to get the menu thread going. A menu that is too late
            // before its turn comes isn't even begun, and then there is nothing here to check.
            for (int i = 0; i < 10 && await menus.Show(ready => ready()) != MenuThread.Outcome.Shown; i++) { }
            gaveUp = 0;

            var asked = Stopwatch.StartNew();
            var first = menus.Show(ready => { answers.Wait(); lateMenuShown = ready(); });
            Assert.True(asked.ElapsedMilliseconds < 2000, "ITEM-074 asking for the menu doesn't wait for it");
            Assert.True(await Within(first, 10000, "ITEM-074 no menu in time ends the wait") == MenuThread.Outcome.NotShown, "ITEM-074 then Pickets' own menu shows");
            Assert.True(gaveUp == 1, "ITEM-074 and it's reported once");

            asked.Restart();
            bool ran = false;
            var second = await Within(menus.Show(_ => ran = true), 2000, "ITEM-074 while that entry is stuck nobody waits for it again");
            Assert.True(second == MenuThread.Outcome.NotShown && !ran, "ITEM-074 Pickets' own menu shows at once");

            answers.Set();
            MenuThread.Outcome third = MenuThread.Outcome.NotShown;
            for (int i = 0; i < 200 && third != MenuThread.Outcome.Shown; i++)
            {
                await Task.Delay(20);
                third = await menus.Show(ready => ready());
            }
            Assert.True(lateMenuShown == false, "ITEM-074 the late menu never shows");
            Assert.True(third == MenuThread.Outcome.Shown, "ITEM-074 once it is back, Windows' menu shows again");
        }

        [Fact]
        public async Task A_menu_that_is_open_is_waited_for_however_long_it_stays_open()
        {
            var menus = new MenuThread(TimeSpan.FromMilliseconds(150));
            using var closed = new ManualResetEventSlim();
            var menu = menus.Show(ready => { ready(); closed.Wait(); });
            Assert.True(await menu == MenuThread.Outcome.Shown, "ITEM-074 an open menu counts as shown");
            await Task.Delay(400);
            closed.Set();
            Assert.True(await menus.Show(ready => ready()) == MenuThread.Outcome.Shown, "ITEM-074 and staying open long isn't being stuck");
        }

        [Fact]
        public async Task A_newer_right_click_replaces_an_older_one_and_a_menu_that_cannot_be_built_says_so()
        {
            var menus = new MenuThread(TimeSpan.FromSeconds(20));
            using var go = new ManualResetEventSlim();
            bool? olderShown = null;
            var older = menus.Show(ready => { go.Wait(); olderShown = ready(); });
            var newer = menus.Show(ready => ready());
            Assert.True(await older == MenuThread.Outcome.Dropped, "ITEM-074 the older one shows nothing, not Pickets' own menu either");
            go.Set();
            Assert.True(await newer == MenuThread.Outcome.Shown && olderShown != true, "ITEM-074 only the newer menu shows");
            Assert.True(await menus.Show(_ => { }) == MenuThread.Outcome.NotShown, "ITEM-070 a menu that can't be built gives way to Pickets' own");
            Assert.True(await menus.Show(_ => throw new InvalidOperationException()) == MenuThread.Outcome.NotShown, "ITEM-070 also when building it fails");
        }
    }
}
