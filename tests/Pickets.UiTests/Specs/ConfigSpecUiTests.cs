using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text.Json;
using System.Threading;
using System.Windows.Automation;
using Xunit;

namespace Pickets.UiTests.Specs
{
    /// <summary>
    /// Drives Pickets.exe in a sandbox (PICKETS_SANDBOX: its own settings and desktop folder; the real
    /// desktop, %AppData%\Pickets, shortcuts and startup setting are left alone) through UI Automation,
    /// for the CFG, LAYOUT and PROF spec tests.
    /// </summary>
    internal static class CfgUiKit
    {
        public static (string Sandbox, string Desktop, string Data) NewSandbox()
        {
            var sandbox = Ui.TempFolder();
            var desktop = Directory.CreateDirectory(Path.Combine(sandbox, "Desktop")).FullName;
            var data = Directory.CreateDirectory(Path.Combine(sandbox, "AppData")).FullName;
            return (sandbox, desktop, data);
        }

        public static void WriteConfig(string data, object config, string file = "config.json") =>
            File.WriteAllText(Path.Combine(data, file), JsonSerializer.Serialize(config));

        public static Process Start(string sandboxValue, string? workingDirectory = null, IDictionary<string, string>? env = null)
        {
            var start = new ProcessStartInfo(PicketsExe()) { UseShellExecute = false };
            if (workingDirectory != null) start.WorkingDirectory = workingDirectory;
            start.Environment["PICKETS_SANDBOX"] = sandboxValue;
            foreach (var kv in env ?? new Dictionary<string, string>()) start.Environment[kv.Key] = kv.Value;
            return Process.Start(start)!;
        }

        public static void Stop(Process app)
        {
            if (!app.HasExited) app.Kill();
            app.Dispose();
        }

        /// <summary>A window of the app by name, top-level or owned by another of its windows.</summary>
        public static AutomationElement? FindWindow(int processId, string name, Func<AutomationElement, bool>? where = null)
        {
            var named = new AndCondition(
                new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Window),
                new PropertyCondition(AutomationElement.NameProperty, name));
            var tops = AutomationElement.RootElement.FindAll(TreeScope.Children,
                new PropertyCondition(AutomationElement.ProcessIdProperty, processId)).Cast<AutomationElement>().ToList();
            return tops.Where(t => t.Current.Name == name)
                       .Concat(tops.SelectMany(t => t.FindAll(TreeScope.Descendants, named).Cast<AutomationElement>()))
                       .FirstOrDefault(w => where == null || where(w));
        }

        public static AutomationElement WaitForWindow(int processId, string name, Func<AutomationElement, bool>? where = null, int timeoutMs = 30000) =>
            Retry(() => FindWindow(processId, name, where), timeoutMs);

        /// <summary>A message box (ThemedMessageBox) by caption whose text contains <paramref name="text"/>.</summary>
        public static AutomationElement WaitForMessage(int processId, string caption, string text, int timeoutMs = 20000) =>
            WaitForWindow(processId, caption, w => w.Current.HelpText.Contains(text, StringComparison.Ordinal), timeoutMs);

        public static AutomationElement Find(AutomationElement root, ControlType type, string name) =>
            Retry(() => root.FindFirst(TreeScope.Descendants, new AndCondition(
                new PropertyCondition(AutomationElement.ControlTypeProperty, type),
                new PropertyCondition(AutomationElement.NameProperty, name))));

        public static AutomationElement? TryFind(AutomationElement root, ControlType type, string name) =>
            root.FindFirst(TreeScope.Descendants, new AndCondition(
                new PropertyCondition(AutomationElement.ControlTypeProperty, type),
                new PropertyCondition(AutomationElement.NameProperty, name)));

        public static void Invoke(AutomationElement e) => ((InvokePattern)e.GetCurrentPattern(InvokePattern.Pattern)).Invoke();

        public static void Click(AutomationElement window, string button) => Invoke(Find(window, ControlType.Button, button));

        // The first start can be in any language. NavHome and NavSettings are stable.
        internal static AutomationElement? Navigation(AutomationElement main, string page) =>
            main.FindFirst(TreeScope.Descendants, new AndCondition(
                new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.RadioButton),
                new PropertyCondition(AutomationElement.AutomationIdProperty, "Nav" + page)));

        public static void Select(AutomationElement main, string page) =>
            ((SelectionItemPattern)Retry(() => Navigation(main, page)).GetCurrentPattern(SelectionItemPattern.Pattern)).Select();

        /// <summary>The text box of an input dialog.</summary>
        public static ValuePattern Input(AutomationElement dialog) =>
            (ValuePattern)Retry(() => dialog.FindFirst(TreeScope.Descendants,
                new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Edit))).GetCurrentPattern(ValuePattern.Pattern);

        /// <summary>Answers an input dialog: returns what it suggested, types <paramref name="answer"/>, then OK (or Cancel when null).</summary>
        public static string Answer(int processId, string title, string? answer, string ok = "OK")
        {
            var dialog = WaitForWindow(processId, title, timeoutMs: 15000);
            var box = Input(dialog);
            var suggested = box.Current.Value;
            if (answer == null) { Click(dialog, "Cancel"); return suggested; }
            box.SetValue(answer);
            Click(dialog, ok);
            return suggested;
        }

        /// <summary>Menu items on screen (the open context menu and its submenus).</summary>
        public static List<AutomationElement> MenuItems(int processId) =>
            AutomationElement.RootElement.FindAll(TreeScope.Children, new PropertyCondition(AutomationElement.ProcessIdProperty, processId))
                .Cast<AutomationElement>()
                .SelectMany(w => w.FindAll(TreeScope.Descendants, new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.MenuItem)).Cast<AutomationElement>())
                .ToList();

        public static AutomationElement MenuItem(int processId, string name) =>
            Retry(() => MenuItems(processId).FirstOrDefault(m => m.Current.Name == name), 10000);

        public static void Expand(AutomationElement item) =>
            ((ExpandCollapsePattern)item.GetCurrentPattern(ExpandCollapsePattern.Pattern)).Expand();

        /// <summary>Opens the submenu <paramref name="submenu"/> and returns its item <paramref name="item"/>.</summary>
        public static AutomationElement SubmenuItem(int processId, string submenu, string item, int timeoutMs = 10000) =>
            Retry(() =>
            {
                var found = MenuItems(processId).FirstOrDefault(m => m.Current.Name == item);
                if (found != null) return found;
                if (MenuItems(processId).FirstOrDefault(m => m.Current.Name == submenu) is { } parent) Expand(parent);
                Thread.Sleep(300);
                return MenuItems(processId).FirstOrDefault(m => m.Current.Name == item);
            }, timeoutMs);

        /// <summary>
        /// Opens the menu of <paramref name="button"/> and clicks <paramref name="item"/> (inside the submenu
        /// <paramref name="submenu"/> when given). A menu closes when another window takes the focus (other
        /// UI tests may run on the same desktop), so it is opened again until the click gets through.
        /// </summary>
        public static void ChooseFromMenu(Func<AutomationElement> button, int processId, string item, string? submenu = null) =>
            WithMenu(button, processId, () =>
            {
                var found = submenu == null
                    ? Retry(() => MenuItems(processId).FirstOrDefault(m => m.Current.Name == item), 3000)
                    : SubmenuItem(processId, submenu, item, 4000);
                Invoke(found);
                return true;
            });

        /// <summary>The menu's items (name, checked) once all of <paramref name="expected"/> are showing.</summary>
        public static List<(string Name, bool Checked)> ReadMenu(Func<AutomationElement> button, int processId, params string[] expected) =>
            ReadSubmenu(button, processId, null, expected);

        /// <summary>Like ReadMenu, with the submenu <paramref name="submenu"/> opened first.</summary>
        public static List<(string Name, bool Checked)> ReadSubmenu(Func<AutomationElement> button, int processId, string? submenu, params string[] expected) =>
            WithMenu(button, processId, () => Retry(() =>
            {
                if (submenu != null) SubmenuItem(processId, submenu, expected[0], 4000);
                var items = MenuItems(processId);
                var names = items.Select(m => m.Current.Name).ToList();
                if (!expected.All(names.Contains)) return null;
                var seen = new HashSet<string>();
                var read = items.Where(m => seen.Add(m.Current.Name)).Select(m => (m.Current.Name,
                    m.TryGetCurrentPattern(TogglePattern.Pattern, out var t) && ((TogglePattern)t).Current.ToggleState == ToggleState.On)).ToList();
                return read;
            }, 3000));

        private static T WithMenu<T>(Func<AutomationElement> button, int processId, Func<T> use)
        {
            Exception? last = null;
            for (int attempt = 0; attempt < 6; attempt++)
            {
                try
                {
                    var b = button();
                    try { b.SetFocus(); } catch (InvalidOperationException) { /* not focusable right now */ }
                    Invoke(b);
                    return use();
                }
                catch (Exception e) when (e is TimeoutException or ElementNotAvailableException) { last = e; Thread.Sleep(400); }
            }
            throw new TimeoutException("The menu kept closing before it could be used.", last);
        }

        public static void CloseMain(Process app)
        {
            var main = Main(app);
            ((WindowPattern)main.GetCurrentPattern(WindowPattern.Pattern)).Close();
            Assert.True(app.WaitForExit(20000), "Pickets didn't quit after its window was closed.");
        }

        public static AutomationElement Main(Process app) =>
            WaitForWindow(app.Id, "Pickets", w => Navigation(w, "Settings") != null);

        public static JsonElement ReadConfig(string data)
        {
            using var doc = JsonDocument.Parse(File.ReadAllText(Path.Combine(data, "config.json")));
            return doc.RootElement.Clone();
        }

        public static string[] TileNames(AutomationElement fenceWindow, string listName)
        {
            var list = Find(fenceWindow, ControlType.List, listName);
            return Retry(() =>
            {
                var names = list.FindAll(TreeScope.Children, new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.ListItem))
                                .Cast<AutomationElement>().Select(e => e.Current.Name).ToArray();
                return names.Length > 0 ? names : null;
            });
        }

        public static T Retry<T>(Func<T?> attempt, int timeoutMs = 10000) where T : class
        {
            var until = DateTime.UtcNow.AddMilliseconds(timeoutMs);
            while (true)
            {
                try { if (attempt() is T found) return found; }
                catch (ElementNotAvailableException) { /* the UI changed under us; look again */ }
                if (DateTime.UtcNow > until) throw new TimeoutException("Gave up waiting for the UI.");
                Thread.Sleep(200);
            }
        }

        public static bool WaitFor(Func<bool> condition, int timeoutMs = 10000)
        {
            var until = DateTime.UtcNow.AddMilliseconds(timeoutMs);
            while (!condition())
            {
                if (DateTime.UtcNow > until) return false;
                Thread.Sleep(200);
            }
            return true;
        }

        // The app as built next to these tests (same configuration).
        public static string PicketsExe()
        {
            var here = AppContext.BaseDirectory;
            var dir = new DirectoryInfo(here);
            while (dir != null && !File.Exists(Path.Combine(dir.FullName, "Pickets.sln"))) dir = dir.Parent;
            if (dir == null) throw new FileNotFoundException("Couldn't find the repository root from " + here);
            var config = new DirectoryInfo(here.TrimEnd('\\')).Parent!.Name;
            var exe = Path.Combine(dir.FullName, "Pickets", "bin", config, "net8.0-windows", "Pickets.exe");
            if (!File.Exists(exe)) throw new FileNotFoundException("Build Pickets first.", exe);
            return exe;
        }
    }

    /// <summary>
    /// A proxy that only counts the connections it is asked for: given to Pickets as HTTPS_PROXY, it
    /// shows whether Pickets tried to go online (and keeps it from actually doing so).
    /// </summary>
    internal sealed class CfgUiProxy : IDisposable
    {
        private readonly TcpListener _listener = new(IPAddress.Loopback, 0);
        private int _connections;

        public CfgUiProxy()
        {
            _listener.Start();
            _ = Accept();
        }

        public string Url => $"http://127.0.0.1:{((IPEndPoint)_listener.LocalEndpoint).Port}";
        public int Connections => Volatile.Read(ref _connections);

        private async System.Threading.Tasks.Task Accept()
        {
            try
            {
                while (true)
                {
                    using var client = await _listener.AcceptTcpClientAsync();
                    Interlocked.Increment(ref _connections);
                }
            }
            catch { /* stopped */ }
        }

        public void Dispose() => _listener.Stop();
    }

    public class ConfigSpecUiTests
    {
        private static object Fence(string name, params string[] items) =>
            new { Name = name, ItemPaths = items, Left = 120, Top = 120, Width = 400, Height = 240 };

        [Fact]
        public void A_damaged_settings_file_is_set_aside_and_the_backup_is_used()
        {
            var (sandbox, desktop, data) = CfgUiKit.NewSandbox();
            var notes = Path.Combine(desktop, "Notes.txt");
            File.WriteAllText(notes, "x");
            File.WriteAllText(Path.Combine(data, "config.json"), "{ \"Fences\": [ { \"Name\": \"Hal");
            CfgUiKit.WriteConfig(data, new { Fences = new[] { Fence("Rescued", notes) }, Options = new { CheckForUpdates = false } }, "config.json.bak");

            var app = CfgUiKit.Start(sandbox);
            try
            {
                var message = CfgUiKit.WaitForMessage(app.Id, "Pickets", "Your Pickets settings file was damaged, so your fences were restored from the last backup.");
                var damaged = Directory.GetFiles(data, "config.damaged-*.json").Single();
                // CFG-011 the damaged file is kept as config.damaged-yyyyMMdd-HHmmss.json, unchanged
                Assert.Matches(@"\\config\.damaged-\d{8}-\d{6}\.json$", damaged);
                Assert.Equal("{ \"Fences\": [ { \"Name\": \"Hal", File.ReadAllText(damaged));
                Assert.True(message.Current.HelpText.Contains("The damaged file was kept as:\n" + damaged), "CFG-011 the message names the damaged copy");
                CfgUiKit.Click(message, "OK");

                // CFG-011 the fences come from config.json.bak
                Assert.Equal(new[] { "Notes.txt" }, CfgUiKit.TileNames(CfgUiKit.WaitForWindow(app.Id, "Rescued fence"), "Rescued"));
                CfgUiKit.CloseMain(app);
                Assert.Equal("Rescued", CfgUiKit.ReadConfig(data).GetProperty("Fences")[0].GetProperty("Name").GetString()); // CFG-001 CFG-030 saved in <sandbox>\AppData\config.json
            }
            finally { CfgUiKit.Stop(app); Ui.DeleteTempFolders(); }
        }

        [Fact]
        public void A_damaged_settings_file_without_a_backup_starts_fresh()
        {
            var (sandbox, _, data) = CfgUiKit.NewSandbox();
            File.WriteAllText(Path.Combine(data, "config.json"), "not json at all");

            var app = CfgUiKit.Start(sandbox);
            try
            {
                var message = CfgUiKit.WaitForMessage(app.Id, "Pickets",
                    "Your Pickets settings file couldn't be read and no backup was available, so Pickets is starting with a fresh layout.");
                var damaged = Directory.GetFiles(data, "config.damaged-*.json").Single();
                Assert.True(message.Current.HelpText.Contains("The damaged file was kept as:\n" + damaged), "CFG-012 the damaged copy is named");
                Assert.Equal("not json at all", File.ReadAllText(damaged)); // CFG-012 and kept
                CfgUiKit.Click(message, "OK");
                CfgUiKit.CloseMain(app);
                var cfg = CfgUiKit.ReadConfig(data);
                Assert.Equal(0, cfg.GetProperty("Fences").GetArrayLength()); // CFG-012 a fresh layout
                Assert.Equal(2, cfg.GetProperty("Rules").GetArrayLength()); // CFG-012 with the default settings
            }
            finally { CfgUiKit.Stop(app); Ui.DeleteTempFolders(); }
        }

        [Fact]
        public void A_failed_save_is_logged_and_the_change_goes_ahead()
        {
            var (sandbox, desktop, data) = CfgUiKit.NewSandbox();
            var notes = Path.Combine(desktop, "Notes.txt");
            File.WriteAllText(notes, "x");
            CfgUiKit.WriteConfig(data, new { Fences = new[] { Fence("Work", notes) }, Options = new { CheckForUpdates = false, DesktopTakenOver = true } });
            var original = File.ReadAllText(Path.Combine(data, "config.json"));
            File.SetAttributes(Path.Combine(data, "config.json"), FileAttributes.ReadOnly); // every save fails
            File.WriteAllText(Path.Combine(data, "layouts"), "a file where the layouts folder would go"); // automatic layouts fail

            var app = CfgUiKit.Start(sandbox);
            try
            {
                CfgUiKit.WaitForWindow(app.Id, "Work fence");
                var main = CfgUiKit.Main(app);
                CfgUiKit.Select(main, "Settings");
                CfgUiKit.Click(main, "Delete all fences…");
                CfgUiKit.Click(CfgUiKit.WaitForMessage(app.Id, "Delete All Fences", "Delete all fences and portals?"), "OK");

                Assert.True(CfgUiKit.WaitFor(() => CfgUiKit.FindWindow(app.Id, "Work fence") == null), "LAYOUT-008 the change goes ahead without its automatic layout");
                var log = Path.Combine(data, "error.log");
                Assert.True(CfgUiKit.WaitFor(() => File.Exists(log) && File.ReadAllText(log).Contains("] SaveConfig: ")),
                            "CFG-004 DIAG-020 a failed save is logged in <sandbox>\\AppData\\error.log");
                Assert.Contains("] Auto snapshot: ", File.ReadAllText(log)); // LAYOUT-008 the failed automatic layout is logged
                Assert.Matches(@"(?m)^-{40}$", File.ReadAllText(log)); // DIAG-021
                Assert.False(app.HasExited, "CFG-004 Pickets keeps running");
                // CFG-004 config.json stays as it was, and no temporary file is left
                Assert.Equal(original, File.ReadAllText(Path.Combine(data, "config.json")));
                Assert.False(File.Exists(Path.Combine(data, "config.json.tmp")), "CFG-004 the temporary file is deleted");
            }
            finally
            {
                CfgUiKit.Stop(app);
                File.SetAttributes(Path.Combine(data, "config.json"), FileAttributes.Normal);
                Ui.DeleteTempFolders();
            }
        }

        [Fact]
        public void Two_sandboxes_run_side_by_side_each_in_its_own_folder_and_never_go_online()
        {
            var (first, firstDesktop, firstData) = CfgUiKit.NewSandbox();
            File.WriteAllText(Path.Combine(firstDesktop, "First.txt"), "x");
            CfgUiKit.WriteConfig(firstData, new { Fences = new[] { Fence("One", Path.Combine(firstDesktop, "First.txt")) }, Options = new { CheckForUpdates = true } });

            // The second sandbox: a relative folder with spaces around it, made by Pickets itself.
            var parent = Ui.TempFolder();
            var second = Path.Combine(parent, "Second");

            using var proxy = new CfgUiProxy();
            var env = new Dictionary<string, string> { ["HTTPS_PROXY"] = proxy.Url, ["HTTP_PROXY"] = proxy.Url, ["NO_PROXY"] = "" };
            var started = DateTime.UtcNow;
            var a = CfgUiKit.Start(first, env: env);
            var b = CfgUiKit.Start("  Second  ", workingDirectory: parent, env: env);
            try
            {
                // CFG-031 the sandbox's desktop is <folder>\Desktop
                Assert.Equal(new[] { "First.txt" }, CfgUiKit.TileNames(CfgUiKit.WaitForWindow(a.Id, "One fence"), "One"));
                CfgUiKit.Main(a);
                CfgUiKit.Main(b); // CFG-033 a second sandbox in another folder runs next to the first
                Assert.False(b.HasExited || a.HasExited, "CFG-033 both copies keep running");
                // CFG-030 trimmed, made absolute, and both folders created
                Assert.True(Directory.Exists(Path.Combine(second, "AppData")) && Directory.Exists(Path.Combine(second, "Desktop")),
                            "CFG-030 <folder>\\AppData and <folder>\\Desktop are created");

                // The first automatic check would come 10 seconds after start.
                var wait = TimeSpan.FromSeconds(13) - (DateTime.UtcNow - started);
                if (wait > TimeSpan.Zero) Thread.Sleep(wait);
                Assert.True(proxy.Connections == 0, "CFG-034 UPD-002 a sandbox never checks for updates");

                CfgUiKit.Click(CfgUiKit.WaitForWindow(b.Id, FirstRun.Text("Welcome_Title")), FirstRun.Text("Welcome_Manual")); // a first start there
                CfgUiKit.CloseMain(b);
                Assert.True(File.Exists(Path.Combine(second, "AppData", "config.json")), "CFG-030 the settings are kept in <folder>\\AppData");
            }
            finally { CfgUiKit.Stop(a); CfgUiKit.Stop(b); Ui.DeleteTempFolders(); }
        }
    }
}
