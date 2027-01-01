using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.ExceptionServices;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Threading;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Interop;
using System.Windows.Threading;
using Pickets.Services;
using Xunit;
using Button = System.Windows.Controls.Button;

namespace Pickets.UiTests.Specs
{
    /// <summary>
    /// Helpers for the APP, KEY, UNDO and A11Y spec tests: a MainWindow "shell" whose constructor
    /// never ran (so it never touches the real desktop, tray, startup entry or settings), answering
    /// modal dialogs from the test, and driving the real Pickets.exe in a sandbox.
    /// </summary>
    internal static class AppSpecUi
    {
        // ---------- MainWindow shell ----------

        /// <summary>A MainWindow without its constructor: only the fields its fence-list, undo and
        /// tray code read. Its config is saved to <paramref name="configPath"/>. Never call code
        /// with it that takes over the desktop (fences holding items + Undo/PlaceUnownedItems).</summary>
        public static MainWindow Shell(List<FenceModel> fences, string configPath)
        {
            var w = (MainWindow)RuntimeHelpers.GetUninitializedObject(typeof(MainWindow));
            var cfg = new AppConfig { Fences = fences };
            cfg.Options.DesktopTakenOver = false;
            Set(w, "_config", cfg);
            Set(w, "_undo", new UndoHistory());
            Set(w, "_hotkeyProblems", new List<string>());
            Set(w, "_openWindows", new List<FenceWindow>());
            Set(w, "_configPath", configPath);
            w.SettingsPage = new StackPanel { Visibility = Visibility.Collapsed };
            return w;
        }

        /// <summary>Opens a fence window for the shell, wired the way the app wires it.</summary>
        public static FenceWindow Open(MainWindow shell, FenceModel model)
        {
            var win = new FenceWindow(model);
            Call(shell, "HookFenceWindow", win, model);
            OpenWindows(shell).Add(win);
            if (!model.Closed) win.Show();
            return win;
        }

        public static List<FenceWindow> OpenWindows(MainWindow shell) => Get<List<FenceWindow>>(shell, "_openWindows");
        public static UndoHistory History(MainWindow shell) => Get<UndoHistory>(shell, "_undo");

        private static FieldInfo Field(string name) =>
            typeof(MainWindow).GetField(name, BindingFlags.NonPublic | BindingFlags.Instance) ?? throw new MissingFieldException(name);

        public static void Set(object o, string name, object? value) => Field(name).SetValue(o, value);
        public static T Get<T>(object o, string name) => (T)Field(name).GetValue(o)!;

        public static object? Call(object o, string name, params object?[] args)
        {
            var m = o.GetType().GetMethod(name, BindingFlags.NonPublic | BindingFlags.Instance) ?? throw new MissingMethodException(name);
            try { return m.Invoke(o, args); }
            catch (TargetInvocationException e) { ExceptionDispatchInfo.Capture(e.InnerException!).Throw(); throw; }
        }

        // ---------- modal dialogs ----------

        /// <summary>When a dialog of type <typeparamref name="T"/> opens on this thread (within 10 s),
        /// hand it to <paramref name="answer"/>.</summary>
        public static void WhenOpens<T>(Action<T> answer) where T : Window
        {
            var until = DateTime.UtcNow.AddSeconds(10);
            var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(50) };
            timer.Tick += (_, __) =>
            {
                var dialog = PresentationSource.CurrentSources.OfType<HwndSource>().Select(s => s.RootVisual).OfType<T>().FirstOrDefault(d => d.IsVisible);
                if (dialog != null) { timer.Stop(); answer(dialog); }
                else if (DateTime.UtcNow > until) timer.Stop();
            };
            timer.Start();
        }

        public static void Click(Button b) => b.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent, b));

        public static Button ButtonIn(Window w, string content) =>
            LogicalTree(w).OfType<Button>().First(b => b.Content as string == content);

        /// <summary>Answer the next message with the button labeled <paramref name="label"/>.</summary>
        public static void AnswerMessage(string label, Action<MessageDialog>? seen = null) =>
            WhenOpens<MessageDialog>(d => { seen?.Invoke(d); Click(d.ButtonRow.Children.OfType<Button>().First(b => (string)b.Content == label)); });

        /// <summary>Answer the next input dialog with <paramref name="text"/>, or cancel it when null.</summary>
        public static void AnswerInput(string? text) =>
            WhenOpens<InputDialog>(d =>
            {
                if (text == null) { Click(ButtonIn(d, "Cancel")); return; }
                d.InputBox.Text = text;
                Click(ButtonIn(d, "OK"));
            });

        public static IEnumerable<DependencyObject> LogicalTree(DependencyObject root)
        {
            foreach (var child in LogicalTreeHelper.GetChildren(root).OfType<DependencyObject>())
            {
                yield return child;
                foreach (var d in LogicalTree(child)) yield return d;
            }
        }

        // ---------- the real app in a sandbox ----------

        public static (string Sandbox, string Desktop, string Data) NewSandbox()
        {
            var sandbox = Ui.TempFolder();
            var desktop = Directory.CreateDirectory(Path.Combine(sandbox, "Desktop")).FullName;
            var data = Directory.CreateDirectory(Path.Combine(sandbox, "AppData")).FullName;
            return (sandbox, desktop, data);
        }

        public static void WriteConfig(string data, object config) =>
            File.WriteAllText(Path.Combine(data, "config.json"), JsonSerializer.Serialize(config));

        public static JsonElement ReadConfig(string data)
        {
            for (int i = 0; ; i++)
            {
                try
                {
                    using var doc = JsonDocument.Parse(File.ReadAllText(Path.Combine(data, "config.json")));
                    return doc.RootElement.Clone();
                }
                catch (IOException) when (i < 20) { Thread.Sleep(100); }
                catch (JsonException) when (i < 20) { Thread.Sleep(100); }
            }
        }

        /// <summary>Waits until config.json satisfies <paramref name="check"/>.</summary>
        public static bool ConfigBecomes(string data, Func<JsonElement, bool> check, int ms = 8000)
        {
            var until = DateTime.UtcNow.AddMilliseconds(ms);
            while (true)
            {
                try { if (check(ReadConfig(data))) return true; } catch (Exception) { /* not written yet */ }
                if (DateTime.UtcNow > until) return false;
                Thread.Sleep(150);
            }
        }

        public static Process Start(string sandbox, params string[] args)
        {
            var start = new ProcessStartInfo(PicketsExe()) { UseShellExecute = false };
            foreach (var arg in args) start.ArgumentList.Add(arg);
            start.Environment["PICKETS_SANDBOX"] = sandbox;
            return Process.Start(start)!;
        }

        /// <summary>Closes the app like Alt+F4 and checks it quit cleanly.</summary>
        public static void Quit(Process app)
        {
            var main = WaitForWindow(app.Id, "Pickets");
            ((WindowPattern)main.GetCurrentPattern(WindowPattern.Pattern)).Close();
            Assert.True(app.WaitForExit(20000), "Pickets didn't quit after its window was closed.");
        }

        public static void Kill(Process app)
        {
            try { if (!app.HasExited) app.Kill(); } catch { /* gone */ }
        }

        /// <summary>A window of the app by name, top-level or owned by another of its windows.</summary>
        public static AutomationElement? FindWindow(int processId, string name)
        {
            var named = new AndCondition(
                new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Window),
                new PropertyCondition(AutomationElement.NameProperty, name));
            var tops = AutomationElement.RootElement.FindAll(TreeScope.Children,
                new PropertyCondition(AutomationElement.ProcessIdProperty, processId)).Cast<AutomationElement>().ToList();
            return tops.Where(t => t.Current.Name == name)
                       .Concat(tops.SelectMany(t => t.FindAll(TreeScope.Descendants, named).Cast<AutomationElement>()))
                       .FirstOrDefault();
        }

        /// <summary>Every window of the app with this name, top-level or owned.</summary>
        public static List<AutomationElement> AllWindows(int processId, string name)
        {
            var named = new AndCondition(
                new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Window),
                new PropertyCondition(AutomationElement.NameProperty, name));
            var tops = AutomationElement.RootElement.FindAll(TreeScope.Children,
                new PropertyCondition(AutomationElement.ProcessIdProperty, processId)).Cast<AutomationElement>().ToList();
            return tops.Where(t => t.Current.Name == name)
                       .Concat(tops.SelectMany(t => t.FindAll(TreeScope.Descendants, named).Cast<AutomationElement>())).ToList();
        }

        public static AutomationElement WaitForWindow(int processId, string name, int timeoutMs = 30000) =>
            Retry(() => FindWindow(processId, name), timeoutMs) ?? throw new Exception($"No window called “{name}” appeared.");

        public static AutomationElement Find(AutomationElement root, ControlType type, string name, int timeoutMs = 10000) =>
            Retry(() => root.FindFirst(TreeScope.Descendants, new AndCondition(
                new PropertyCondition(AutomationElement.ControlTypeProperty, type),
                new PropertyCondition(AutomationElement.NameProperty, name))), timeoutMs);

        public static AutomationElement? TryFind(AutomationElement root, ControlType type, string name) =>
            root.FindFirst(TreeScope.Descendants, new AndCondition(
                new PropertyCondition(AutomationElement.ControlTypeProperty, type),
                new PropertyCondition(AutomationElement.NameProperty, name)));

        public static void Invoke(AutomationElement root, string button) =>
            ((InvokePattern)Find(root, ControlType.Button, button).GetCurrentPattern(InvokePattern.Pattern)).Invoke();

        public static void Page(AutomationElement main, string page) =>
            ((SelectionItemPattern)Find(main, ControlType.RadioButton, page).GetCurrentPattern(SelectionItemPattern.Pattern)).Select();

        /// <summary>Every named element under <paramref name="root"/> in document order, including
        /// text inside list templates that UI Automation's control view leaves out.</summary>
        public static List<(ControlType Type, string Name)> RawNames(AutomationElement root)
        {
            var result = new List<(ControlType, string)>();
            void Walk(AutomationElement e)
            {
                for (var c = TreeWalker.RawViewWalker.GetFirstChild(e); c != null; c = TreeWalker.RawViewWalker.GetNextSibling(c))
                {
                    try { result.Add((c.Current.ControlType, c.Current.Name)); } catch (ElementNotAvailableException) { continue; }
                    Walk(c);
                }
            }
            Walk(root);
            return result;
        }

        public static bool Visible(AutomationElement window) => IsWindowVisible(new IntPtr(window.Current.NativeWindowHandle));

        public static bool VisibleHandle(IntPtr hwnd) => IsWindowVisible(hwnd);

        /// <summary>Asks a window to close, also while it is hidden (as the tray's Exit does).</summary>
        public static void PostClose(IntPtr hwnd) => PostMessage(hwnd, 0x0010 /*WM_CLOSE*/, IntPtr.Zero, IntPtr.Zero);

        /// <summary>Presses Space on <paramref name="element"/>: focuses it through UI Automation, then
        /// posts the key to its window, so no real input is sent. (UI Automation's Toggle doesn't raise
        /// WPF's Click, which the Settings switches act on.)</summary>
        public static void PressSpace(IntPtr hwnd, AutomationElement element)
        {
            element.SetFocus();
            Eventually(() => element.Current.HasKeyboardFocus, 3000);
            PostMessage(hwnd, 0x0100 /*WM_KEYDOWN*/, new IntPtr(0x20), new IntPtr(0x00390001));
            PostMessage(hwnd, 0x0101 /*WM_KEYUP*/, new IntPtr(0x20), unchecked((IntPtr)(int)0xC0390001));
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

        public static bool Eventually(Func<bool> condition, int timeoutMs = 10000)
        {
            var until = DateTime.UtcNow.AddMilliseconds(timeoutMs);
            while (true)
            {
                try { if (condition()) return true; } catch (ElementNotAvailableException) { /* look again */ }
                if (DateTime.UtcNow > until) return false;
                Thread.Sleep(150);
            }
        }

        /// <summary>The color of one pixel of a window's own content (even if covered by others).</summary>
        public static int PixelOf(IntPtr hwnd, int x, int y)
        {
            GetWindowRect(hwnd, out var r);
            int w = r.Right - r.Left, h = r.Bottom - r.Top;
            using var bmp = new System.Drawing.Bitmap(w, h);
            using (var g = System.Drawing.Graphics.FromImage(bmp))
            {
                var dc = g.GetHdc();
                try { PrintWindow(hwnd, dc, 2 /*PW_RENDERFULLCONTENT*/); }
                finally { g.ReleaseHdc(dc); }
            }
            return bmp.GetPixel(x, y).ToArgb() & 0xFFFFFF;
        }

        public static (int Width, int Height) SizeOf(IntPtr hwnd)
        {
            GetWindowRect(hwnd, out var r);
            return (r.Right - r.Left, r.Bottom - r.Top);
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

        [StructLayout(LayoutKind.Sequential)]
        private struct RECT { public int Left, Top, Right, Bottom; }

                [DllImport("user32.dll")] private static extern bool PostMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll")] private static extern bool IsWindowVisible(IntPtr hWnd);
        [DllImport("user32.dll")] private static extern bool GetWindowRect(IntPtr hWnd, out RECT rect);
        [DllImport("user32.dll")] private static extern bool PrintWindow(IntPtr hWnd, IntPtr hdc, uint flags);
        [DllImport("user32.dll")] public static extern bool RegisterHotKey(IntPtr hWnd, int id, uint modifiers, uint vk);
        [DllImport("user32.dll")] public static extern bool UnregisterHotKey(IntPtr hWnd, int id);
    }
}

namespace Pickets.UiTests.Specs
{
    using static AppSpecUi;

    /// <summary>The Pickets window, tray, dialogs, welcome, theme and one copy at a time
    /// (docs/specs/app.md): the real Pickets.exe in a sandbox, plus dialogs and the tray menu in-process.</summary>
    public class AppSpecUiTests
    {
        // ---------- in-process ----------

        [Theory]
        [InlineData("en-US", 12.5)]
        [InlineData("zh-Hans", 14)]
        [InlineData("zh-Hant", 14)] // APP-134
        [InlineData("ja", 14)] // APP-134
        [InlineData("ko", 14)] // APP-134
        public void General_hint_size_follows_the_displayed_language(string tag, double size)
        {
            Ui.Run(() =>
            {
                var styles = (ResourceDictionary)System.Windows.Application.LoadComponent(
                    new Uri("/Pickets;component/Themes/HubStyles.xaml", UriKind.Relative));
                var row = new StackPanel { Language = System.Windows.Markup.XmlLanguage.GetLanguage(tag) };
                var hint = new TextBlock { Style = (Style)styles["Hub.LocalizedRowText"] };
                row.Children.Add(hint);
                // APP-124 localized text inherits the language and its hint size
                Assert.Equal(size, hint.FontSize);
                hint.Style = (Style)styles["Hub.RowText"];
                // APP-124 untranslated rows keep the original size
                Assert.Equal(12.5, hint.FontSize);
            });
        }

        [Fact]
        public void The_tray_icon_and_its_menu()
        {
            Ui.Run(() =>
            {
                var shell = Shell(new List<FenceModel>(), Path.Combine(Ui.TempFolder(), "config.json"));
                Call(shell, "InitTrayIcon");
                var tray = Get<System.Windows.Forms.NotifyIcon>(shell, "_tray");
                var menu = Get<System.Windows.Forms.ContextMenuStrip>(shell, "_trayMenu");
                try
                {
                    // APP-050 the tooltip
                    Assert.Equal("Pickets", tray.Text);
                    Assert.True(tray.Visible && tray.Icon != null, "APP-050 the icon shows while Pickets runs");
                    // APP-050 at the small-icon size
                    Assert.Equal(System.Windows.Forms.SystemInformation.SmallIconSize, tray.Icon!.Size);
                    // APP-051 the entries, in order (a separator is an empty entry)
                    Assert.Equal(new[] { "Restore Pickets", "Undo", "", "New Fence", "New Folder Portal…", "New System Monitor", "Search Fences…",
                                         "Show All Fences", "Hide All Fences", "Toggle Desktop Icons", "Delete All Fences…", "Profiles", "",
                                         "Check for Updates…", "Exit" },
                                 menu.Items.Cast<System.Windows.Forms.ToolStripItem>().Select(i => i is System.Windows.Forms.ToolStripSeparator ? "" : i.Text));
                    Assert.True(tray.ContextMenuStrip == menu, "APP-051 the menu belongs to the tray icon");
                }
                finally
                {
                    tray.Visible = false;
                    tray.Dispose();
                    menu.Dispose();
                }
            });
        }

        [Fact]
        public void The_trays_show_all_leaves_closed_fences_closed_and_hide_all_hides_every_fence()
        {
            Ui.Run(() =>
            {
                FenceWindow.Options = new AppOptions();
                var open = new FenceModel { Name = "Open", Left = 100, Top = 100, Width = 300, Height = 200 };
                var closed = new FenceModel { Name = "Closed", Left = 500, Top = 100, Width = 300, Height = 200, Closed = true };
                var shell = Shell(new List<FenceModel> { open, closed }, Path.Combine(Ui.TempFolder(), "config.json"));
                var a = Open(shell, open);
                var b = Open(shell, closed);
                Ui.Pump(400);

                Call(shell, "HideAll_Click", null, null);
                Assert.True(!a.IsVisible && !b.IsVisible, "APP-052 Hide All Fences hides every fence");
                Call(shell, "TogglePeek");
                Assert.True(a.IsVisible && !b.IsVisible, "APP-025 showing them again leaves a closed fence closed");
                Call(shell, "HideAll_Click", null, null);
                Call(shell, "ShowAll_Click", null, null);
                Assert.True(a.IsVisible && !b.IsVisible && closed.Closed, "APP-052 Show All Fences shows the open fences and leaves a closed one closed, as Home does");
            });
        }

        [Fact]
        public void The_welcome_answers_organize_or_skip()
        {
            Ui.Run(() =>
            {
                var organize = new WelcomeDialog();
                WhenOpens<WelcomeDialog>(d => Click(ButtonIn(d, "Organize my desktop for me")));
                Assert.True(organize.ShowDialog() == true && organize.OrganizeRequested, "APP-082 Organize asks for Auto-import");

                var skip = new WelcomeDialog();
                WhenOpens<WelcomeDialog>(d => Click(ButtonIn(d, "I'll set it up myself")));
                Assert.True(skip.ShowDialog() == false && !skip.OrganizeRequested, "APP-082 I'll set it up myself leaves the desktop alone");

                var closed = new WelcomeDialog();
                WhenOpens<WelcomeDialog>(d => d.Close());
                Assert.True(closed.ShowDialog() != true && !closed.OrganizeRequested, "APP-082 closing it leaves the desktop alone");
            });
        }

        [Fact]
        public void An_input_dialog_selects_its_suggestion_and_a_close_button_closes_without_an_answer()
        {
            Ui.Run(() =>
            {
                var input = new InputDialog("Rename Tab", "New name for this tab:", "Docs");
                Assert.True(input.Owner == null && input.WindowStartupLocation == WindowStartupLocation.CenterScreen,
                            "APP-046 without a visible main window the dialog centers on the screen");
                input.Show();
                Ui.Pump(300);
                Assert.True(System.Windows.Input.FocusManager.GetFocusedElement(input) == input.InputBox, "APP-095 the text box has focus");
                Assert.True(input.InputBox.SelectionStart == 0 && input.InputBox.SelectionLength == 4, "APP-095 the suggestion is selected");
                input.Close();

                // The borderless dialogs' close button (Themes/DialogStyles.xaml, DialogChrome).
                var dialog = new System.Windows.Window { Width = 200, Height = 120, ShowInTaskbar = false };
                var x = new System.Windows.Controls.Button { Content = "x" };
                DialogChrome.SetClosesWindow(x, true);
                dialog.Content = x;
                bool closedEvent = false;
                dialog.Closed += (_, __) => closedEvent = true;
                WhenOpens<System.Windows.Window>(d => { if (d == dialog) Click(x); });
                var answer = dialog.ShowDialog();
                Assert.True(closedEvent && answer == false, "APP-096 the close button closes the dialog without an answer");
            });
        }

        // ---------- the real app in a sandbox ----------

        [Fact]
        public void The_window_its_pages_buttons_version_and_the_close_question()
        {
            var (sandbox, desktop, data) = NewSandbox();
            var notes = Path.Combine(desktop, "Notes.txt");
            File.WriteAllText(notes, "x");
            WriteConfig(data, new
            {
                Fences = new[] { new { Name = "Work", ItemPaths = new[] { notes }, Left = 120, Top = 120, Width = 400, Height = 240 } },
                Options = new { CheckForUpdates = false, DesktopTakenOver = true, ToggleFencesHotkey = "Ctrl+Alt+Shift+F21" },
            });
            using var app = Start(sandbox);
            try
            {
                var main = WaitForWindow(app.Id, "Pickets");
                foreach (var page in new[] { "Home", "Settings", "About" })
                    Assert.True(TryFind(main, ControlType.RadioButton, page) != null, "APP-001 the sidebar's pages: " + page);
                Assert.True(((SelectionItemPattern)Find(main, ControlType.RadioButton, "Home").GetCurrentPattern(SelectionItemPattern.Pattern)).Current.IsSelected,
                            "APP-001 no saved page: Home");
                foreach (var button in new[] { "Minimize to tray", "Maximize", "Quit Pickets", "Hide to tray", "Locate on screen", "Delete fence…" })
                    Assert.True(TryFind(main, ControlType.Button, button) != null, "APP-002 A11Y-032 a button read as " + button);
                Assert.True(Eventually(() => RawNames(main).Any(n => System.Text.RegularExpressions.Regex.IsMatch(n.Name, @"^Version \d+\.\d+\.\d+ · sandbox$"))),
                            "APP-005 the version, marked as a sandbox");

                Page(main, "About");
                foreach (var button in new[] { "Website", "Source code on GitHub", "Report a problem", "Privacy policy", "Welcome tour",
                                               "Keyboard shortcuts", "Copy diagnostics" })
                    Assert.True(Eventually(() => TryFind(main, ControlType.Button, button) != null), "APP-006 About has " + button);
                Assert.True(Eventually(() => RawNames(main).Count(n => System.Text.RegularExpressions.Regex.IsMatch(n.Name, @"^Version \d+\.\d+\.\d+ · sandbox$")) == 3),
                            "APP-005 the same version text in the sidebar, Settings and About");
                var about = RawNames(main).Select(n => n.Name).ToList();
                Assert.True(about.Any(n => n.StartsWith("A free, open-source app that organizes your Windows desktop")) &&
                            about.Any(n => n.StartsWith("© Christopher Fennell · MIT license")), "APP-006 the description and copyright line");
                Page(main, "Home");

                // A sandbox never registers global shortcuts: this one is still free.
                Assert.True(Pickets.Services.HotkeyText.TryParse("Ctrl+Alt+Shift+F21", out var mods, out var vk));
                Assert.True(RegisterHotKey(IntPtr.Zero, 0x5A01, mods, vk), "KEY-005 the sandbox left its shortcut unregistered");
                UnregisterHotKey(IntPtr.Zero, 0x5A01);

                Invoke(main, "Quit Pickets");
                var ask = WaitForWindow(app.Id, "Close Pickets");
                var texts = RawNames(ask).Select(n => n.Name).ToList();
                Assert.True(texts.Any(t => t.StartsWith("Minimize Pickets to the tray, or exit?") && t.Contains("Your fences only stay on the desktop while Pickets is running.")),
                            "APP-042 the question: " + string.Join(" | ", texts));
                foreach (var b in new[] { "Minimize to tray", "Exit", "Cancel" })
                    Assert.True(TryFind(ask, ControlType.Button, b) != null, "APP-042 APP-091 the choice " + b);
                Assert.True(RawNames(ask).Any(n => n.Name.Length == 1 && n.Name[0] >= '' && n.Name[0] <= ''),
                            "APP-090 a question shows an icon");
                Invoke(ask, "Cancel");
                Assert.True(Eventually(() => FindWindow(app.Id, "Close Pickets") == null), "APP-042 Cancel closes the question");
                Thread.Sleep(500);
                Assert.True(!app.HasExited && Visible(main), "APP-042 Cancel leaves Pickets as it was");

                Invoke(main, "Quit Pickets");
                Invoke(WaitForWindow(app.Id, "Close Pickets"), "Exit");
                Assert.True(app.WaitForExit(20000), "APP-042 Exit quits");
                // APP-110 a clean exit
                Assert.Equal(0, app.ExitCode);
                Assert.True(ReadConfig(data).GetProperty("Fences")[0].GetProperty("Name").GetString() == "Work", "APP-110 quitting saved the settings");
                // APP-100 the theme is saved as its word
                Assert.Equal("System", ReadConfig(data).GetProperty("Options").GetProperty("Theme").GetString());
            }
            finally { Kill(app); Ui.DeleteTempFolders(); }
        }

        [Fact]
        public void A_silent_sign_in_shows_fences_until_a_manual_launch_opens_the_window()
        {
            var (sandbox, _, data) = NewSandbox();
            WriteConfig(data, new
            {
                Fences = new[] { new { Name = "Work" } },
                Options = new { RunAtStartup = true, StartSilently = true, MainMaximized = true }
            });
            using var app = Start(sandbox, "--startup");
            try
            {
                var work = WaitForWindow(app.Id, "Work fence");
                Assert.True(Visible(work), "APP-045 a silent sign-in still shows the fences");
                Assert.False(FindWindow(app.Id, "Pickets") is { } main && Visible(main),
                             "APP-045 the main window stays hidden");
                using (var duplicate = Start(sandbox, "--startup"))
                    Assert.True(duplicate.WaitForExit(20000) && duplicate.ExitCode == 0, "APP-073 a second sign-in quits");
                Assert.False(FindWindow(app.Id, "Pickets") is { } shown && Visible(shown),
                             "APP-073 another sign-in leaves the running window hidden");

                using (var manual = Start(sandbox))
                    Assert.True(manual.WaitForExit(20000) && manual.ExitCode == 0, "APP-071 a manual launch hands off");
                var restored = WaitForWindow(app.Id, "Pickets");
                var state = (WindowPattern)restored.GetCurrentPattern(WindowPattern.Pattern);
                Assert.True(Eventually(() => Visible(restored) && state.Current.WindowVisualState == WindowVisualState.Maximized),
                            "APP-071 a manual launch restores the same process and saved window state");
                Quit(app);
                Assert.False(ReadConfig(data).GetProperty("Options").GetProperty("TrayHintShown").GetBoolean(),
                             "APP-045 a silent start doesn't use up the minimize hint");
            }
            finally { Kill(app); Ui.DeleteTempFolders(); }
        }

        [Theory]
        [InlineData(true)]  // global shortcuts on: the unseen window has its handle since sign-in
        [InlineData(false)]
        public void A_window_first_opened_after_a_silent_sign_in_is_on_a_screen(bool hasHandle)
        {
            Ui.Run(() =>
            {
                var options = new AppOptions { MainLeft = 60, MainTop = 60, MainWidth = 320, MainHeight = 240 };
                // Its place at sign-in, on a monitor that has been unplugged since.
                var w = new Window { Left = -30000, Top = -30000, Width = 320, Height = 240, WindowStartupLocation = WindowStartupLocation.Manual, ShowActivated = false, ShowInTaskbar = false };
                try
                {
                    if (hasHandle) new System.Windows.Interop.WindowInteropHelper(w).EnsureHandle();
                    MainWindow.ShowOnScreen(w, options);
                    Ui.Pump(150);
                    Assert.True(w.IsVisible && Math.Abs(w.Left - 60) < 2 && Math.Abs(w.Top - 60) < 2,
                                $"APP-013 it opens at the saved place, not where it was put at sign-in: {w.Left}, {w.Top}");

                    w.Hide();
                    w.Left = 90;
                    MainWindow.ShowOnScreen(w, options);
                    Ui.Pump(150);
                    Assert.True(Math.Abs(w.Left - 90) < 2, $"APP-071 a window that was open before comes back where it was: {w.Left}");
                }
                finally { w.Close(); }

                var gone = new AppOptions { MainLeft = -30000, MainTop = -30000, MainWidth = 320, MainHeight = 240 };
                var lost = new Window { ShowActivated = false, ShowInTaskbar = false };
                try
                {
                    MainWindow.ShowOnScreen(lost, gone);
                    Ui.Pump(150);
                    Assert.True(lost.Left > -10000 && lost.Top > -10000, $"APP-013 a saved place that is gone: the nearest screen, not {lost.Left}, {lost.Top}");
                }
                finally { lost.Close(); }
            });
        }

        [Fact]
        public void A_fence_can_be_renamed_before_the_main_window_opens_after_silent_sign_in()
        {
            var (sandbox, _, data) = NewSandbox();
            WriteConfig(data, new
            {
                Fences = new[] { new { Name = "Work" } },
                Options = new { RunAtStartup = true, StartSilently = true, GlobalHotkeys = false }
            });
            using var app = Start(sandbox, "--startup");
            try
            {
                var work = WaitForWindow(app.Id, "Work fence");
                Assert.True(Visible(work), "APP-046 the fence is available after silent sign-in");
                Assert.False(FindWindow(app.Id, "Pickets") is { } main && Visible(main),
                             "APP-046 the main window has not been shown");

                CfgUiKit.ChooseFromMenu(() => Find(work, ControlType.Button, "Fence menu"), app.Id, "Rename…");
                Assert.Equal("Work", CfgUiKit.Answer(app.Id, "Rename Fence", "Projects"));

                Assert.True(Eventually(() => FindWindow(app.Id, "Projects fence") is { } renamed && Visible(renamed)),
                            "APP-046 the fence rename dialog accepts a new name before the main window is shown");
                Assert.False(FindWindow(app.Id, "Pickets") is { } after && Visible(after),
                             "APP-046 renaming leaves the main window hidden");
                Assert.True(ConfigBecomes(data, c => c.GetProperty("Fences")[0].GetProperty("Name").GetString() == "Projects"),
                            "APP-046 the renamed fence is saved");
            }
            finally { Kill(app); Ui.DeleteTempFolders(); }
        }

        [Fact]
        public void Hiding_to_the_tray_and_starting_again_brings_the_window_back()
        {
            var (sandbox, _, data) = NewSandbox();
            WriteConfig(data, new { Fences = Array.Empty<object>(), Options = new { CheckForUpdates = false, MainMaximized = true } });
            using var app = Start(sandbox);
            Process? other = null;
            try
            {
                var main = WaitForWindow(app.Id, "Pickets");
                var hwnd = new IntPtr(main.Current.NativeWindowHandle);
                var state = (WindowPattern)main.GetCurrentPattern(WindowPattern.Pattern);
                Assert.True(Eventually(() => state.Current.WindowVisualState == WindowVisualState.Maximized), "APP-011 it opens maximized as saved");
                Assert.True(Eventually(() => TryFind(main, ControlType.Button, "Restore") != null), "APP-002 opened maximized, the maximize button already reads Restore");
                state.SetWindowVisualState(WindowVisualState.Normal);
                Assert.True(Eventually(() => TryFind(main, ControlType.Button, "Maximize") != null), "APP-002 Maximize while not maximized");
                state.SetWindowVisualState(WindowVisualState.Maximized);
                Assert.True(Eventually(() => TryFind(main, ControlType.Button, "Restore") != null), "APP-002 the maximize button reads Restore while maximized");
                Assert.False(ReadConfig(data).GetProperty("Options").TryGetProperty("TrayHintShown", out var hint) && hint.GetBoolean(),
                             "APP-041 not shown yet");

                state.SetWindowVisualState(WindowVisualState.Minimized);
                Assert.True(Eventually(() => !VisibleHandle(hwnd)), "APP-040 minimizing hides the window");
                Assert.True(!app.HasExited, "APP-040 Pickets keeps running");
                Assert.True(ConfigBecomes(data, c => c.GetProperty("Options").GetProperty("TrayHintShown").GetBoolean()), "APP-041 the hint is shown once and saved");

                // Start it again: the running copy comes back, the new one quits.
                using (var second = Start(sandbox))
                {
                    Assert.True(second.WaitForExit(20000), "APP-071 the second copy quits at once");
                    // APP-071 without a fuss
                    Assert.Equal(0, second.ExitCode);
                }
                Assert.True(Eventually(() => VisibleHandle(hwnd)), "APP-071 the running copy's window is back");
                var back = (WindowPattern)AutomationElement.FromHandle(hwnd).GetCurrentPattern(WindowPattern.Pattern);
                Assert.True(Eventually(() => back.Current.WindowVisualState == WindowVisualState.Maximized), "APP-071 back as it was: maximized, no longer minimized");
                Assert.True(!app.HasExited, "APP-070 the first copy still runs");

                // Another sandbox folder is another copy of its own.
                var (otherSandbox, _, otherData) = NewSandbox();
                WriteConfig(otherData, new { Fences = Array.Empty<object>(), Options = new { CheckForUpdates = false } });
                other = Start(otherSandbox);
                Assert.True(WaitForWindow(other.Id, "Pickets") != null && !other.HasExited, "APP-070 one copy per sandbox folder");
                Quit(other);

                Quit(app);
                // APP-043 closed like Alt+F4: quits without asking
                Assert.Equal(0, app.ExitCode);
            }
            finally { Kill(app); if (other != null) Kill(other); Ui.DeleteTempFolders(); }
        }

        [Fact]
        public void A_maximized_window_stays_maximized_through_the_tray_and_a_restart()
        {
            var (sandbox, _, data) = NewSandbox();
            WriteConfig(data, new { Fences = Array.Empty<object>(), Options = new { CheckForUpdates = false, MainMaximized = true, TrayHintShown = true } });
            using var app = Start(sandbox);
            try
            {
                var main = WaitForWindow(app.Id, "Pickets");
                var hwnd = new IntPtr(main.Current.NativeWindowHandle);
                var state = (WindowPattern)main.GetCurrentPattern(WindowPattern.Pattern);
                Assert.True(Eventually(() => state.Current.WindowVisualState == WindowVisualState.Maximized), "APP-011 it opens maximized as saved");

                // Bringing an open, maximized window forward.
                using (var second = Start(sandbox))
                    Assert.True(second.WaitForExit(20000), "APP-071 the second copy quits at once");
                Thread.Sleep(1500); // the running copy handles the request
                Assert.True(VisibleHandle(hwnd) && state.Current.WindowVisualState == WindowVisualState.Maximized,
                            "APP-071 an open, maximized window stays maximized");

                // Hidden in the tray, then quit (as the tray's Exit does).
                state.SetWindowVisualState(WindowVisualState.Minimized);
                Assert.True(Eventually(() => !VisibleHandle(hwnd)), "APP-040 minimizing hides the window");
                PostClose(hwnd);
                Assert.True(app.WaitForExit(20000), "APP-110 Pickets quits");
                Assert.True(ReadConfig(data).GetProperty("Options").GetProperty("MainMaximized").GetBoolean(),
                            "APP-010 quitting from the tray remembers it was maximized");
            }
            finally { Kill(app); Ui.DeleteTempFolders(); }
        }

        [Fact]
        public void The_window_reopens_where_it_was_on_its_page()
        {
            var (sandbox, _, data) = NewSandbox();
            WriteConfig(data, new
            {
                Fences = Array.Empty<object>(),
                Options = new { CheckForUpdates = false, MainLeft = 150.0, MainTop = 130.0, MainWidth = 900.0, MainHeight = 600.0, MainPage = "About" }
            });
            using var app = Start(sandbox);
            try
            {
                var main = WaitForWindow(app.Id, "Pickets");
                Assert.True(Eventually(() => TryFind(main, ControlType.Button, "Copy diagnostics") is { } b && !b.Current.IsOffscreen, 25000), "APP-011 it opens on the saved page");
                Assert.True(TryFind(main, ControlType.Button, "Edit rules…") == null, "APP-011 only that page shows");
                Page(main, "Settings");
                Assert.True(Eventually(() => TryFind(main, ControlType.Button, "Edit rules…") != null));
                Quit(app);

                var o = ReadConfig(data).GetProperty("Options");
                // APP-010 APP-011 the position and size, back where they were
                Assert.Equal((150.0, 130.0, 900.0, 600.0), (Math.Round(o.GetProperty("MainLeft").GetDouble()), Math.Round(o.GetProperty("MainTop").GetDouble()),
                                                           Math.Round(o.GetProperty("MainWidth").GetDouble()), Math.Round(o.GetProperty("MainHeight").GetDouble())));
                // APP-010 the page it showed
                Assert.Equal("Settings", o.GetProperty("MainPage").GetString());
                Assert.False(o.GetProperty("MainMaximized").GetBoolean(), "APP-010 not maximized");

                // Too small, and off every screen.
                WriteConfig(data, new
                {
                    Fences = Array.Empty<object>(),
                    Options = new { CheckForUpdates = false, MainLeft = -50000.0, MainTop = -50000.0, MainWidth = 400.0, MainHeight = 300.0 }
                });
                using (var again = Start(sandbox))
                {
                    WaitForWindow(again.Id, "Pickets");
                    Quit(again);
                }
                o = ReadConfig(data).GetProperty("Options");
                // APP-004 never smaller than 860 × 560
                Assert.Equal((860.0, 560.0), (Math.Round(o.GetProperty("MainWidth").GetDouble()), Math.Round(o.GetProperty("MainHeight").GetDouble())));
                Assert.True(o.GetProperty("MainLeft").GetDouble() > -20000 && o.GetProperty("MainTop").GetDouble() > -20000, "APP-012 moved onto a screen");

                // Nothing saved: the default size.
                WriteConfig(data, new { Fences = Array.Empty<object>(), Options = new { CheckForUpdates = false } });
                using (var fresh = Start(sandbox))
                {
                    WaitForWindow(fresh.Id, "Pickets");
                    Quit(fresh);
                }
                o = ReadConfig(data).GetProperty("Options");
                double w = Math.Round(o.GetProperty("MainWidth").GetDouble()), h = Math.Round(o.GetProperty("MainHeight").GetDouble());
                var area = SystemParameters.WorkArea;
                if (area.Width >= 1200 && area.Height >= 840)
                    // APP-004 1080 × 720 by default
                    Assert.Equal((1080.0, 720.0), (w, h));
                else
                    // APP-004 on a smaller screen (such as CI's) the default is kept on screen (APP-012): never larger
                    Assert.True(w <= 1080 && h <= 720 && w >= 860 && h >= 560, $"APP-004 the default size fitted to a small screen: {w} × {h}");
                // APP-010 Home was showing
                Assert.Equal("Home", o.GetProperty("MainPage").GetString());
            }
            finally { Kill(app); Ui.DeleteTempFolders(); }
        }

        [Fact]
        public void Home_lists_every_fence_with_its_state_and_buttons()
        {
            var (sandbox, desktop, data) = NewSandbox();
            string Make(string n) { var p = Path.Combine(desktop, n); File.WriteAllText(p, "x"); return p; }
            var a = Make("a.txt"); var b = Make("b.txt"); var c = Make("c.txt");
            var shared = Ui.TempFolder();
            File.WriteAllText(Path.Combine(shared, "report.pdf"), "x");
            WriteConfig(data, new
            {
                Fences = new object[]
                {
                    new { Name = "work", ItemPaths = new[] { a, b }, Left = 100, Top = 100, Width = 300, Height = 200,
                          Tabs = new[] { new { Name = "Main", ItemPaths = Array.Empty<string>() }, new { Name = "Docs", ItemPaths = new[] { b } } } },
                    new { Name = "Archive", ItemPaths = new[] { c }, Left = 450, Top = 100, Width = 300, Height = 200, Collapsed = true },
                    new { Name = "Old", ItemPaths = Array.Empty<string>(), Left = 800, Top = 100, Width = 300, Height = 200, Closed = true },
                    new { Name = "Downloads", IsPortal = true, FolderPath = shared, Left = 100, Top = 400, Width = 300, Height = 200 },
                },
                Options = new { CheckForUpdates = false, DesktopTakenOver = true },
            });
            using var app = Start(sandbox);
            try
            {
                var main = WaitForWindow(app.Id, "Pickets");
                // Rows: open fences by name (ignoring case), then closed ones.
                var expected = new[]
                {
                    "Archive", "1 item", "Rolled up", "Close",
                    "Downloads", $"Folder portal · 1 item · {shared}", "Shown", "Close",
                    "work", "2 items · 2 tabs", "Shown", "Close",
                    "Old", "0 items", "Closed", "Open",
                };
                Assert.True(Eventually(() => ContainsInOrder(RawNames(main).Select(n => n.Name).ToList(), expected)),
                            "APP-022 APP-023 APP-024 the rows, their details, states and buttons: " + string.Join(" | ", RawNames(main).Select(n => n.Name)));
                Assert.True(Eventually(() => RawNames(main).Any(n => n.Name == "4 fences · 3 desktop items · 1 closed")), "APP-020 the summary");
                Assert.True(RawNames(main).Any(n => n.Name == "Your fences"), "APP-020 the title");
                foreach (var tile in new[] { "New fence", "New folder portal", "System monitor", "Recent files", "Auto-import desktop" })
                    Assert.True(RawNames(main).Any(n => n.Type == ControlType.Button && n.Name.StartsWith(tile + " ")), "APP-021 the quick action " + tile);
                Assert.True(RawNames(main).Any(n => n.Type == ControlType.Button && n.Name.StartsWith("Search fences") &&
                                                    n.Name.Contains("Find any item (Ctrl⁠+⁠Alt⁠+⁠F)")), "APP-021 the Search tile names the shortcut");

                // Open the closed fence from its row.
                ((InvokePattern)OpenButtons(main).Single().GetCurrentPattern(InvokePattern.Pattern)).Invoke();
                Assert.True(Eventually(() => FindWindow(app.Id, "Old fence") != null), "APP-024 Open reopens the fence");
                Assert.True(ConfigBecomes(data, cfg => cfg.GetProperty("Fences").EnumerateArray().Single(f => f.GetProperty("Name").GetString() == "Old")
                                                         .GetProperty("Closed").GetBoolean() == false), "APP-024 and saves");
                Assert.True(Eventually(() => OpenButtons(main).Count == 0 && RawNames(main).Any(n => n.Name == "4 fences · 3 desktop items")),
                            "APP-026 the list follows by itself");

                // Close "work" from its row, then Locate brings it back.
                var workWindow = WaitForWindow(app.Id, "work fence");
                var workHwnd = new IntPtr(workWindow.Current.NativeWindowHandle);
                ((InvokePattern)RowButtons(main, "work")[0].GetCurrentPattern(InvokePattern.Pattern)).Invoke();
                Assert.True(Eventually(() => !VisibleHandle(workHwnd)), "APP-024 Close closes the fence");
                Assert.True(Eventually(() => ContainsInOrder(RawNames(main).Select(n => n.Name).ToList(), new[] { "work", "2 items · 2 tabs", "Closed", "Open" })),
                            "APP-026 its row says Closed");
                ((InvokePattern)RowButtons(main, "work").Single(e => e.Current.Name == "Locate on screen").GetCurrentPattern(InvokePattern.Pattern)).Invoke();
                Assert.True(Eventually(() => VisibleHandle(workHwnd)), "APP-024 Locate reopens a closed fence");

                // Hide all fences, then show them again.
                Invoke(main, "Hide all fences");
                Assert.True(Eventually(() => !VisibleHandle(workHwnd)), "APP-025 every fence is hidden");
                Assert.True(Eventually(() => RawNames(main).Count(n => n.Name == "Hidden") == 4), "APP-023 the rows say Hidden");
                Invoke(main, "Show all fences");
                Assert.True(Eventually(() => VisibleHandle(workHwnd)), "APP-025 Show all fences shows them again");
                Assert.True(Eventually(() => TryFind(main, ControlType.Button, "Hide all fences") != null), "APP-025 the button says what it will do");

                Quit(app);
            }
            finally { Kill(app); Ui.DeleteTempFolders(); }
        }

        [Fact]
        public void Existing_startup_users_keep_the_window_at_sign_in_until_they_opt_in()
        {
            var (sandbox, _, data) = NewSandbox();
            WriteConfig(data, new { Options = new { RunAtStartup = true, MainPage = "Settings" } });
            using var app = Start(sandbox, "--startup");
            try
            {
                var main = WaitForWindow(app.Id, "Pickets");
                Assert.True(Visible(main), "APP-036 upgrading keeps the window visible at sign-in");
                var silent = Find(main, ControlType.CheckBox, "Start silently");
                var toggle = (TogglePattern)silent.GetCurrentPattern(TogglePattern.Pattern);
                Assert.True(toggle.Current.ToggleState == ToggleState.Off, "APP-036 silent startup is opt-in on upgrade");
                Quit(app);
                Assert.False(ReadConfig(data).GetProperty("Options").GetProperty("StartSilently").GetBoolean(),
                             "APP-036 the upgrade choice is saved");
            }
            finally { Kill(app); Ui.DeleteTempFolders(); }
        }

        [Fact]
        public void Start_silently_follows_Start_with_Windows_and_remembers_the_choice()
        {
            var (sandbox, _, data) = NewSandbox();
            WriteConfig(data, new { Options = new { MainPage = "Settings" } });
            using var app = Start(sandbox);
            try
            {
                var main = WaitForWindow(app.Id, "Pickets");
                var parent = Find(main, ControlType.CheckBox, "Start with Windows");
                bool ChildVisible() => TryFind(main, ControlType.CheckBox, "Start silently") is { } child && !child.Current.IsOffscreen;
                TogglePattern Toggle(AutomationElement box) => (TogglePattern)box.GetCurrentPattern(TogglePattern.Pattern);
                Assert.True(Eventually(() => !parent.Current.IsOffscreen && !ChildVisible()), "APP-036 initially hidden");
                Toggle(parent).Toggle();
                Assert.True(Eventually(ChildVisible), "APP-036 enabling startup reveals the second switch");
                var silent = Toggle(Find(main, ControlType.CheckBox, "Start silently"));
                Assert.True(silent.Current.ToggleState == ToggleState.On, "APP-036 on by default");
                silent.Toggle();
                Assert.True(ConfigBecomes(data, c => !c.GetProperty("Options").GetProperty("StartSilently").GetBoolean()),
                            "APP-036 the choice is saved immediately");
                Toggle(parent).Toggle();
                Assert.True(Eventually(() => !ChildVisible()), "APP-036 turning off startup hides the second switch");
                Toggle(parent).Toggle();
                Assert.True(Eventually(ChildVisible) && Toggle(Find(main, ControlType.CheckBox, "Start silently")).Current.ToggleState == ToggleState.Off,
                            "APP-036 the second switch remembers the choice");
                Quit(app);

                using var signIn = Start(sandbox, "--startup");
                try
                {
                    Assert.True(Visible(WaitForWindow(signIn.Id, "Pickets")), "APP-045 with Start silently off the window opens");
                    Quit(signIn);
                }
                finally { Kill(signIn); }
            }
            finally { Kill(app); Ui.DeleteTempFolders(); }
        }

        [Fact]
        public void Settings_apply_right_away()
        {
            var (sandbox, desktop, data) = NewSandbox();
            var budget = Path.Combine(desktop, "Budget.xlsx");
            File.WriteAllText(budget, "x");
            WriteConfig(data, new
            {
                Fences = new[] { new { Name = "Work", ItemPaths = new[] { budget }, Left = 120, Top = 120, Width = 400, Height = 240 } },
                Options = new { CheckForUpdates = false, DesktopTakenOver = true, DoubleClickPeekFences = true, GlobalHotkeys = false },
            });
            using var app = Start(sandbox);
            try
            {
                var main = WaitForWindow(app.Id, "Pickets");
                var work = WaitForWindow(app.Id, "Work fence");
                var workHwnd = new IntPtr(work.Current.NativeWindowHandle);
                Assert.True(Eventually(() => RawNames(main).Any(n => n.Type == ControlType.Button && n.Name.Contains("Find any item in any fence"))),
                            "APP-021 with global shortcuts off the Search tile names no shortcut");

                Page(main, "Settings");
                Assert.True(Eventually(() => RawNames(main).Any(n => n.Name == "Changes are saved automatically.")), "APP-030 the promise");
                var mainHwnd = new IntPtr(main.Current.NativeWindowHandle);
                foreach (var name in new[] { "Start with Windows", "Double-click the desktop to hide fences", "Double-click the desktop to show desktop icons",
                                             "Snap to screen edges and other fences", "Snap to a grid", "Keep stacked fences together", "Drag the whole stack",
                                             "One open fence per stack", "Open rolled-up fences on hover", "Show picture and video thumbnails",
                                             "Hide file extensions", "Use global shortcuts", "Auto-organize new desktop items", "Show speeds in bits",
                                             "Warning colors", "Show public IP", "Check for updates automatically" })
                    Assert.True(TryFind(main, ControlType.CheckBox, name) != null, "APP-031 APP-032 APP-033 APP-034 the switch " + name);
                foreach (var button in new[] { "System  ▾", "Edit rules…", "Check now", "Delete all fences…" })
                    Assert.True(TryFind(main, ControlType.Button, button) != null, "APP-031 APP-034 the button " + button);
                var hideBox = Find(main, ControlType.CheckBox, "Hide file extensions");
                PressSpace(mainHwnd, hideBox);
                Assert.True(ConfigBecomes(data, c => c.GetProperty("Options").GetProperty("HideFileExtensions").GetBoolean()), "APP-030 saved at once");
                Assert.True(Eventually(() => TryFind(work, ControlType.ListItem, "Budget") != null), "APP-030 and in effect at once");

                // The four shortcut boxes, named after their rows, show the saved shortcuts.
                foreach (var (row, value) in new[] { ("Search fences", "Ctrl+Alt+F"), ("Hide or show all fences", "Ctrl+Alt+H"),
                                                     ("Bring fences in front of windows", "Ctrl+Alt+Space"), ("Next desktop profile", "Ctrl+Alt+P") })
                {
                    var box = Find(main, ControlType.Edit, row);
                    // KEY-020 A11Y-031 the box for each shortcut shows its text
                    Assert.Equal(value, ((ValuePattern)box.GetCurrentPattern(ValuePattern.Pattern)).Current.Value);
                    Assert.False(box.Current.IsEnabled, "KEY-004 with global shortcuts off the boxes are disabled");
                }

                // The Search tile's name follows its hint when global shortcuts are turned on.
                PressSpace(mainHwnd, Find(main, ControlType.CheckBox, "Use global shortcuts"));
                Assert.True(ConfigBecomes(data, c => c.GetProperty("Options").GetProperty("GlobalHotkeys").GetBoolean()), "global shortcuts on");
                Page(main, "Home");
                Assert.True(Eventually(() => RawNames(main).Any(n => n.Type == ControlType.Button && n.Name.Contains("Find any item (Ctrl\u2060+\u2060Alt\u2060+\u2060F)"))),
                            "A11Y-036 the Search tile is read with its current hint");
                Page(main, "Settings");
                PressSpace(mainHwnd, Find(main, ControlType.CheckBox, "Use global shortcuts"));
                Assert.True(ConfigBecomes(data, c => !c.GetProperty("Options").GetProperty("GlobalHotkeys").GetBoolean()), "global shortcuts off again");

                // Turning "double-click to hide" off while the fences are hidden shows them again.
                Page(main, "Home");
                Invoke(main, "Hide all fences");
                Assert.True(Eventually(() => !VisibleHandle(workHwnd)));
                Page(main, "Settings");
                PressSpace(mainHwnd, Find(main, ControlType.CheckBox, "Double-click the desktop to hide fences"));
                Assert.True(Eventually(() => VisibleHandle(workHwnd)), "APP-035 the fences show again");

                Quit(app);
                Assert.False(ReadConfig(data).GetProperty("Options").GetProperty("DoubleClickPeekFences").GetBoolean(), "APP-030 the switch was saved");
            }
            finally { Kill(app); Ui.DeleteTempFolders(); }
        }

        [Fact]
        public void Delete_all_fences_asks_saves_the_layout_and_gives_the_desktop_back()
        {
            var (sandbox, desktop, data) = NewSandbox();
            var notes = Path.Combine(desktop, "Notes.txt");
            File.WriteAllText(notes, "x");
            WriteConfig(data, new
            {
                Fences = new object[]
                {
                    new { Name = "Work", ItemPaths = new[] { notes }, Left = 120, Top = 120, Width = 400, Height = 240 },
                    new { Name = "Share", IsPortal = true, FolderPath = Ui.TempFolder(), Left = 600, Top = 120, Width = 300, Height = 200 },
                },
                Options = new { CheckForUpdates = false, DesktopTakenOver = true },
            });
            using var app = Start(sandbox);
            try
            {
                var main = WaitForWindow(app.Id, "Pickets");
                var work = WaitForWindow(app.Id, "Work fence");
                var workHwnd = new IntPtr(work.Current.NativeWindowHandle);
                Page(main, "Settings");

                Invoke(main, "Delete all fences…");
                var ask = WaitForWindow(app.Id, "Delete All Fences");
                var text = string.Join(" ", RawNames(ask).Select(n => n.Name));
                Assert.True(text.Contains("Nothing on your desktop is deleted") && text.Contains("their folders are left alone") && text.Contains("The current layout is saved first"),
                            "APP-060 it says what happens first: " + text);
                Assert.True(TryFind(ask, ControlType.Button, "OK") != null && TryFind(ask, ControlType.Button, "Cancel") != null, "APP-060 OK and Cancel");
                Invoke(ask, "Cancel");
                Thread.Sleep(800);
                Assert.True(VisibleHandle(workHwnd), "APP-060 Cancel changes nothing");
                Assert.Equal(2, ReadConfig(data).GetProperty("Fences").GetArrayLength());

                Invoke(main, "Delete all fences…");
                Invoke(WaitForWindow(app.Id, "Delete All Fences"), "OK");
                Assert.True(Eventually(() => FindWindow(app.Id, "Work fence") == null && FindWindow(app.Id, "Share folder portal") == null),
                            "APP-061 every fence and portal is closed");
                Assert.True(ConfigBecomes(data, c => c.GetProperty("Fences").GetArrayLength() == 0 &&
                                                    c.GetProperty("Options").GetProperty("DesktopTakenOver").GetBoolean() == false),
                            "APP-061 saved with no fences and the desktop given back");
                var layouts = Directory.GetFiles(Path.Combine(data, "layouts"), "*-auto.json");
                Assert.True(layouts.Any(f =>
                {
                    using var doc = JsonDocument.Parse(File.ReadAllText(f));
                    return doc.RootElement.GetProperty("Name").GetString() == "Before deleting all fences" && doc.RootElement.GetProperty("Fences").GetArrayLength() == 2;
                }), "APP-061 the layout was saved first, automatically");

                Quit(app);
            }
            finally { Kill(app); Ui.DeleteTempFolders(); }
        }

        [Theory]
        [InlineData("config.json")]
        [InlineData("config.json.bak")]
        public void Language_choice_is_saved_now_and_applied_on_the_next_launch(string file)
        {
            var (sandbox, desktop, data) = NewSandbox();
            var path = Path.Combine(desktop, "报告.txt");
            File.WriteAllText(path, "x");
            CfgUiKit.WriteConfig(data, new
            {
                Fences = new[] { new { Name = "Work 工作", ItemPaths = new[] { path } } },
                Options = new { CheckForUpdates = false, MainPage = "Settings", DesktopTakenOver = true },
            }, file);
            using var app = Start(sandbox);
            try
            {
                var main = WaitForWindow(app.Id, "Pickets");
                var picker = Find(main, ControlType.Button, "Language, English (US)");
                Assert.True(picker.Current.IsKeyboardFocusable && picker.Current.HelpText.Contains("reopen"),
                            "APP-031 APP-120 CFG-023 the old config starts in English and explains the restart");
                Pick(main, app.Id, picker.Current.Name, "简体中文");
                Assert.True(ConfigBecomes(data, c => c.GetProperty("Options").GetProperty("Language").GetString() == "zh-Hans"),
                            "APP-120 saved immediately");
                Assert.True(Eventually(() => TryFind(main, ControlType.Button, "Language, 简体中文") != null),
                            "APP-120 only the selection changes until restart");
                Quit(app);

                using var next = Start(sandbox);
                try
                {
                    main = WaitForWindow(next.Id, "Pickets");
                    var button = Find(main, ControlType.Button, "语言，简体中文");
                    Assert.True(button.Current.HelpText.Contains("退出"), "APP-120 the restart hint is translated");
                    Assert.True(TryFind(main, ControlType.CheckBox, "隐藏文件扩展名") != null &&
                                TryFind(main, ControlType.Button, "立即检查") != null,
                                "APP-122 APP-125 Settings stays in Chinese beyond General");
                    Assert.True(TryFind(main, ControlType.CheckBox, "以位为单位显示速度") != null,
                                "APP-128 the monitor settings use Chinese");
                    var fenceWindow = WaitForWindow(next.Id, "Work 工作 分区");
                    Assert.True(TryFind(fenceWindow, ControlType.Button, "分区菜单") != null,
                                "APP-127 translated fence action with an unchanged custom name");
                    Assert.True(TryFind(main, ControlType.RadioButton, "设置") != null &&
                                TryFind(main, ControlType.Button, "隐藏到托盘") != null &&
                                TryFind(main, ControlType.CheckBox, "随 Windows 启动") != null &&
                                RawNames(main).Any(n => n.Name.StartsWith("版本 ")), "APP-122 translated navigation, General and version");
                    Page(main, "关于");
                    Invoke(main, "键盘快捷键");
                    var shortcuts = WaitForWindow(next.Id, "键盘快捷键");
                    Assert.True(Visible(shortcuts), "APP-126 About opens keyboard help in Chinese");
                    ((WindowPattern)shortcuts.GetCurrentPattern(WindowPattern.Pattern)).Close();
                    Page(main, "设置");
                    Pick(main, next.Id, button.Current.Name, "English (US)");
                    Assert.True(ConfigBecomes(data, c => c.GetProperty("Options").GetProperty("Language").GetString() == "en-US"),
                                "APP-120 English is always selectable by its own name");
                    Quit(next);
                    var saved = ReadConfig(data);
                    var fence = saved.GetProperty("Fences")[0];
                    Assert.True(saved.GetProperty("Options").GetProperty("MainPage").GetString() == "Settings" &&
                                fence.GetProperty("Name").GetString() == "Work 工作" &&
                                fence.GetProperty("ItemPaths")[0].GetString() == path, "APP-122 page ID, name and path survive");
                }
                finally { Kill(next); }
            }
            finally { Kill(app); Ui.DeleteTempFolders(); }
        }

        [Fact]
        public void The_theme_is_light_dark_or_follows_Windows_and_switches_at_once()
        {
            var (sandbox, _, data) = NewSandbox();
            WriteConfig(data, new { Fences = Array.Empty<object>(), Options = new { CheckForUpdates = false, Theme = "Dark", MainPage = "Settings" } });
            using var app = Start(sandbox);
            try
            {
                var main = WaitForWindow(app.Id, "Pickets");
                var hwnd = new IntPtr(main.Current.NativeWindowHandle);
                int TitleBar() { var (w, _) = SizeOf(hwnd); return PixelOf(hwnd, w / 2, 12); }

                Assert.True(Eventually(() => TitleBar() == 0x12151C), $"APP-102 dark title bar, got {TitleBar():X6}");
                Pick(main, app.Id, "Dark  ▾", "Light");
                Assert.True(Eventually(() => TitleBar() == 0xEAECF1), $"APP-100 APP-102 switched to light at once, got {TitleBar():X6}");
                Assert.True(ConfigBecomes(data, c => c.GetProperty("Options").GetProperty("Theme").GetString() == "Light"), "APP-100 and saved");

                using var key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
                bool windowsLight = key?.GetValue("AppsUseLightTheme") is int v && v != 0;
                Pick(main, app.Id, "Light  ▾", "System");
                int expected = windowsLight ? 0xEAECF1 : 0x12151C;
                Assert.True(Eventually(() => TitleBar() == expected), $"APP-101 System follows Windows' app mode, got {TitleBar():X6}");
                Assert.True(ConfigBecomes(data, c => c.GetProperty("Options").GetProperty("Theme").GetString() == "System"), "APP-100 saved");

                Quit(app);
            }
            finally { Kill(app); Ui.DeleteTempFolders(); }
        }

        [Fact]
        public void The_welcome_comes_on_a_first_start_and_from_About_as_do_the_keyboard_shortcuts()
        {
            var (sandbox, _, data) = NewSandbox();
            using var app = Start(sandbox);
            try
            {
                var welcome = Retry(() => FindWindow(app.Id, FirstRun.Text("Welcome_Title")), timeoutMs: 30000);
                Invoke(welcome, FirstRun.Text("Welcome_Manual"));
                var main = WaitForWindow(app.Id, "Pickets");

                var about = Retry(() => CfgUiKit.Navigation(main, "About"));
                // APP-121 first start uses the Windows display language
                Assert.Equal(FirstRun.Text("Nav_About"), about.Current.Name);
                ((SelectionItemPattern)about.GetCurrentPattern(SelectionItemPattern.Pattern)).Select();
                Invoke(main, FirstRun.Text("About_WelcomeTour"));
                var again = Retry(() => FindWindow(app.Id, FirstRun.Text("Welcome_Title")));
                Assert.True(again != null, "APP-083 About opens the welcome again");
                Invoke(again!, FirstRun.Text("Welcome_Manual"));
                Assert.True(Eventually(() => FindWindow(app.Id, FirstRun.Text("Welcome_Title")) == null));

                Invoke(main, FirstRun.Text("Keyboard_Title"));
                Assert.True(Eventually(() => FindWindow(app.Id, FirstRun.Text("Keyboard_Title")) != null), "KEY-031 About opens the keyboard shortcuts");
                Invoke(main, FirstRun.Text("Keyboard_Title"));
                Thread.Sleep(800);
                int count = AutomationElement.RootElement.FindAll(TreeScope.Children, new AndCondition(
                    new PropertyCondition(AutomationElement.ProcessIdProperty, app.Id),
                    new PropertyCondition(AutomationElement.NameProperty, FirstRun.Text("Keyboard_Title")))).Count;
                // KEY-031 only one at a time
                Assert.Equal(1, count);
                Quit(app);
                Assert.True(ReadConfig(data).GetProperty("Options").GetProperty("Language").GetString() == "system",
                            "CFG-023 first start follows the system");

                using var second = Start(sandbox);
                try
                {
                    WaitForWindow(second.Id, "Pickets");
                    Thread.Sleep(3000);
                    Assert.True(FindWindow(second.Id, FirstRun.Text("Welcome_Title")) == null, "APP-080 later starts don't show the welcome");
                    Quit(second);
                }
                finally { Kill(second); }
            }
            finally { Kill(app); Ui.DeleteTempFolders(); }
        }

        [Fact]
        public void Organizing_from_the_welcome_runs_Auto_import()
        {
            var (sandbox, desktop, _) = NewSandbox();
            File.WriteAllText(Path.Combine(desktop, "Setup.exe"), "x");
            using var app = Start(sandbox);
            try
            {
                Invoke(Retry(() => FindWindow(app.Id, FirstRun.Text("Welcome_Title")), timeoutMs: 30000), FirstRun.Text("Welcome_Organize"));
                var done = Retry(() => AllWindows(app.Id, "Pickets").FirstOrDefault(w => TryFind(w, ControlType.Button, FirstRun.Text("Dialog_OK")) != null), timeoutMs: 20000);
                Assert.True(RawNames(done).Any(n => n.Name.StartsWith(FirstRun.ImportDone)), "APP-082 Organize runs Auto-import");
                Invoke(done, FirstRun.Text("Dialog_OK"));
                Assert.True(Eventually(() => FindWindow(app.Id, FirstRun.Fence(FirstRun.Text("Import_Apps"))) != null), "APP-082 and the desktop is sorted");
                Quit(app);
            }
            finally { Kill(app); Ui.DeleteTempFolders(); }
        }

        // ---------- helpers ----------

        private static void Pick(AutomationElement main, int processId, string button, string choice)
        {
            Invoke(main, button);
            var item = Retry(() => AutomationElement.RootElement.FindFirst(TreeScope.Descendants, new AndCondition(
                new PropertyCondition(AutomationElement.ProcessIdProperty, processId),
                new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.MenuItem),
                new PropertyCondition(AutomationElement.NameProperty, choice))));
            ((InvokePattern)item.GetCurrentPattern(InvokePattern.Pattern)).Invoke();
        }

        private static bool ContainsInOrder(List<string> names, string[] expected)
        {
            int at = 0;
            foreach (var n in names)
                if (at < expected.Length && n == expected[at]) at++;
            return at == expected.Length;
        }

        private static List<AutomationElement> OpenButtons(AutomationElement main) =>
            main.FindAll(TreeScope.Descendants, new AndCondition(
                new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Button),
                new PropertyCondition(AutomationElement.NameProperty, "Open"))).Cast<AutomationElement>().ToList();

        /// <summary>The three buttons of the fence list row named <paramref name="fence"/>.</summary>
        private static List<AutomationElement> RowButtons(AutomationElement main, string fence)
        {
            var all = new List<AutomationElement>();
            void Walk(AutomationElement e)
            {
                for (var c = TreeWalker.RawViewWalker.GetFirstChild(e); c != null; c = TreeWalker.RawViewWalker.GetNextSibling(c))
                {
                    all.Add(c);
                    Walk(c);
                }
            }
            Walk(main);
            int name = all.FindIndex(e => e.Current.ControlType == ControlType.Text && e.Current.Name == fence);
            return all.Skip(name).Where(e => e.Current.ControlType == ControlType.Button).Take(3).ToList();
        }
    }
}
