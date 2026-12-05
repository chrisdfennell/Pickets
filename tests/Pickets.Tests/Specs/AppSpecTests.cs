using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.ExceptionServices;
using System.Text.Json;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using System.Xml.Linq;
using Pickets.Services;
using Xunit;
using Button = System.Windows.Controls.Button;
using Color = System.Windows.Media.Color;

namespace Pickets.Tests.Specs
{
    /// <summary>The Pickets window's settings and their defaults, the theme, the tray icon and
    /// the dialogs (docs/specs/app.md). Tests that need the running app are in Pickets.UiTests.</summary>
    public class AppSpecTests
    {
        [Fact]
        public void Settings_switches_have_their_documented_defaults()
        {
            var o = new AppOptions();
            Assert.False(o.RunAtStartup, "APP-031 Start with Windows is off");
            Assert.False(o.DoubleClickPeekFences, "APP-031 double-click to hide fences is off");
            Assert.True(o.DoubleClickDesktopToToggleIcons, "APP-031 double-click to show desktop icons is on");
            Assert.True(o.SnapToEdges, "APP-032 snap to edges is on");
            Assert.False(o.SnapToGrid, "APP-032 snap to a grid is off");
            Assert.True(o.MoveStacksTogether, "APP-032 keep stacked fences together is on");
            Assert.False(o.DragStacksTogether, "APP-032 drag the whole stack is off");
            Assert.False(o.StackOneOpen, "APP-032 one open fence per stack is off");
            Assert.True(o.ExpandCollapsedOnHover, "APP-032 open rolled-up fences on hover is on");
            Assert.True(o.ShowThumbnails, "APP-032 thumbnails are on");
            Assert.False(o.HideFileExtensions, "APP-032 hide file extensions is off");
            Assert.True(o.GlobalHotkeys, "APP-033 global shortcuts are on");
            Assert.False(o.AutoOrganize, "APP-034 auto-organize is off");
            Assert.False(o.MonitorNetworkBits, "APP-034 speeds in bits is off");
            Assert.True(o.MonitorWarnColors, "APP-034 warning colors are on");
            Assert.False(o.MonitorPublicIp, "APP-034 public IP is off");
            Assert.True(o.CheckForUpdates, "APP-034 automatic update checks are on");
            Assert.False(o.TrayHintShown, "APP-041 the tray hint hasn't been shown yet");
            // APP-100 the theme follows Windows by default
            Assert.Equal(AppTheme.System, o.Theme);
            Assert.True(o.MainLeft == null && o.MainTop == null && o.MainWidth == null && o.MainHeight == null && o.MainPage == null && !o.MainMaximized,
                        "APP-011 nothing saved: centered, default size, Home");
        }

        [Fact]
        public void Settings_are_saved_under_their_names_and_the_theme_as_a_word()
        {
            var jsonOpts = (JsonSerializerOptions)typeof(MainWindow).GetField("JsonOpts", BindingFlags.NonPublic | BindingFlags.Static)!.GetValue(null)!;
            var cfg = new AppConfig();
            cfg.Options.Theme = AppTheme.Light;
            cfg.Options.MainPage = "About";
            using var doc = JsonDocument.Parse(JsonSerializer.Serialize(cfg, jsonOpts));
            var options = doc.RootElement.GetProperty("Options");
            foreach (var name in new[] { "RunAtStartup", "DoubleClickPeekFences", "DoubleClickDesktopToToggleIcons", "SnapToEdges", "SnapToGrid",
                                         "MoveStacksTogether", "DragStacksTogether", "StackOneOpen", "ExpandCollapsedOnHover", "ShowThumbnails",
                                         "HideFileExtensions", "GlobalHotkeys", "AutoOrganize", "MonitorNetworkBits", "MonitorWarnColors",
                                         "MonitorPublicIp", "CheckForUpdates", "TrayHintShown" })
                Assert.True(options.TryGetProperty(name, out var v) && (v.ValueKind == JsonValueKind.True || v.ValueKind == JsonValueKind.False),
                            "APP-031 APP-032 APP-033 APP-034 APP-041 saved in config.json as " + name);
            foreach (var name in new[] { "MainLeft", "MainTop", "MainWidth", "MainHeight", "MainMaximized", "MainPage" })
                Assert.True(options.TryGetProperty(name, out _), "APP-010 the window placement is saved as " + name);
            // APP-100 the theme is saved as its word
            Assert.Equal("Light", options.GetProperty("Theme").GetString());
            // APP-100 and read back
            Assert.Equal(AppTheme.Dark, JsonSerializer.Deserialize<AppConfig>("{\"Options\":{\"Theme\":\"Dark\"}}", jsonOpts)!.Options.Theme);
        }

        [Fact]
        public void The_theme_button_names_the_choice()
        {
            var label = typeof(MainWindow).GetMethod("ThemeLabel", BindingFlags.NonPublic | BindingFlags.Static)!;
            // APP-100 the three choices
            Assert.Equal(new[] { "System", "Light", "Dark" },
                         new[] { AppTheme.System, AppTheme.Light, AppTheme.Dark }.Select(t => (string)label.Invoke(null, new object[] { t })!));
        }

        [Fact]
        public void System_follows_Windows_app_mode()
        {
            using var key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
            bool windowsLight = key?.GetValue("AppsUseLightTheme") is int v && v != 0;
            var read = typeof(Theme).GetMethod("WindowsUsesLightApps", BindingFlags.NonPublic | BindingFlags.Static)!;
            Assert.True((bool)read.Invoke(null, null)! == windowsLight, "APP-101 System reads AppsUseLightTheme (dark when missing)");
        }

        [Fact]
        public void Light_and_dark_palettes_define_the_same_colors()
        {
            var light = PaletteKeys("Light");
            Assert.True(light.Count > 40, "APP-102 the palettes hold the app's colors");
            // APP-102 the same keys in both
            Assert.Equal(light, PaletteKeys("Dark"));
            // APP-102 the Pickets window's title bar in dark
            Assert.Equal("#12151C", PaletteColor("Dark", "Hub.Sidebar"));
            // APP-102 and in light
            Assert.Equal("#EAECF1", PaletteColor("Light", "Hub.Sidebar"));
            var main = XDocument.Load(Path.Combine(RepoRoot(), "Pickets", "MainWindow.xaml"));
            var titleBar = main.Descendants().First(e => e.Name.LocalName == "Border" && (string?)e.Attribute("Grid.ColumnSpan") == "2");
            // APP-102 the title bar is painted with Hub.Sidebar
            Assert.Equal("{DynamicResource Hub.Sidebar}", (string?)titleBar.Attribute("Background"));
        }

        [Fact]
        public void About_links_open_the_website_source_issues_and_privacy_policy()
        {
            var main = XDocument.Load(Path.Combine(RepoRoot(), "Pickets", "MainWindow.xaml"));
            var links = main.Descendants().Where(e => e.Name.LocalName == "Button" && (string?)e.Attribute("Click") == "Link_Click")
                            .ToDictionary(e => (string)e.Attribute("Content")!, e => (string?)e.Attribute("Tag"));
            // APP-007 each link button and the page it opens
            Assert.Equal(new Dictionary<string, string?>
            {
                ["Website"] = "https://chrisdfennell.github.io/Pickets/",
                ["Source code on GitHub"] = "https://github.com/chrisdfennell/Pickets",
                ["Report a problem"] = "https://github.com/chrisdfennell/Pickets/issues",
                ["Privacy policy"] = "https://chrisdfennell.github.io/Pickets/privacy.html",
            }, links);
        }

        [Fact]
        public void The_tray_menu_follows_the_theme()
        {
            using var menu = new System.Windows.Forms.ContextMenuStrip();
            TrayMenuTheme.Apply(menu, light: false);
            var dark = Colors(menu);
            // APP-104 dark background, as the palette's menu background
            Assert.Equal(Hex(PaletteColor("Dark", "Menu.Background")), menu.BackColor.ToArgb() & 0xFFFFFF);
            // APP-104 dark text
            Assert.Equal(System.Drawing.Color.White.ToArgb(), dark.Text.ToArgb());
            Assert.True(dark.Disabled.ToArgb() != dark.Text.ToArgb(), "APP-104 disabled entries are dimmer");

            TrayMenuTheme.Apply(menu, light: true);
            var light = Colors(menu);
            // APP-104 light background
            Assert.Equal(0xFBFBFD, menu.BackColor.ToArgb() & 0xFFFFFF);
            // APP-104 the palette's light menu background
            Assert.Equal(Hex(PaletteColor("Light", "Menu.Background")), light.Back.ToArgb() & 0xFFFFFF);
            // APP-104 light text
            Assert.Equal(0x1A1D24, light.Text.ToArgb() & 0xFFFFFF);
            Assert.True(light.Disabled.ToArgb() != light.Text.ToArgb(), "APP-104 disabled entries are dimmer");
            Assert.IsAssignableFrom<System.Windows.Forms.ToolStripProfessionalRenderer>(menu.Renderer);
        }

        [Fact]
        public void The_tray_icon_is_the_app_icon_at_small_icon_size()
        {
            var load = typeof(MainWindow).GetMethod("LoadAppIconOrFallback", BindingFlags.NonPublic | BindingFlags.Static)!;
            using var icon = (System.Drawing.Icon)load.Invoke(null, null)!;
            Assert.False(ReferenceEquals(icon, System.Drawing.SystemIcons.Application), "APP-050 the app's own icon, not the generic one");
            // APP-050 Windows' small-icon size
            Assert.Equal(System.Windows.Forms.SystemInformation.SmallIconSize, icon.Size);
        }

        [Fact]
        public void A_message_shows_its_caption_text_and_icon()
        {
            Sta(() =>
            {
                var d = new MessageDialog("Something broke.", "Update", MessageBoxButton.OK, MessageBoxImage.Error, MessageBoxResult.None);
                // APP-090 titled with the caption
                Assert.Equal(("Update", "Update", "Something broke."), (d.Title, d.CaptionText.Text, d.MessageText.Text));
                Assert.True(d.IconGlyph.Visibility == Visibility.Visible, "APP-090 an error shows an icon");
                // APP-090 red for errors
                Assert.Equal(Color.FromRgb(0xE5, 0x48, 0x4D), ((SolidColorBrush)d.IconGlyph.Foreground).Color);

                var w = new MessageDialog("Careful.", "", MessageBoxButton.OK, MessageBoxImage.Warning, MessageBoxResult.None);
                // APP-090 no caption: Pickets
                Assert.Equal("Pickets", w.Title);
                // APP-090 amber for warnings
                Assert.Equal(Color.FromRgb(0xF5, 0xA5, 0x24), ((SolidColorBrush)w.IconGlyph.Foreground).Color);

                var plain = new MessageDialog("Hi.", "Pickets", MessageBoxButton.OK, MessageBoxImage.None, MessageBoxResult.None);
                Assert.True(plain.IconGlyph.Visibility == Visibility.Collapsed, "APP-090 no icon asked for: none shown");
            });
        }

        [Fact]
        public void Message_buttons_their_order_labels_default_and_dismiss()
        {
            Sta(() =>
            {
                var ok = new MessageDialog("m", "c", MessageBoxButton.OK, MessageBoxImage.None, MessageBoxResult.None);
                // APP-091 OK alone
                Assert.Equal(new[] { "OK" }, Labels(ok));
                // APP-092 OK is what closing answers
                Assert.Equal(MessageBoxResult.OK, ok.Result);

                var okCancel = new MessageDialog("m", "c", MessageBoxButton.OKCancel, MessageBoxImage.None, MessageBoxResult.None);
                // APP-091 OK, Cancel
                Assert.Equal(new[] { "OK", "Cancel" }, Labels(okCancel));
                Assert.True(Buttons(okCancel)[0].IsDefault && !Buttons(okCancel)[1].IsDefault, "APP-091 no default given: the first");
                // APP-092 closing answers Cancel
                Assert.Equal(MessageBoxResult.Cancel, okCancel.Result);
                Assert.True(Buttons(okCancel)[1].IsCancel && !Buttons(okCancel)[0].IsCancel, "APP-092 Esc presses Cancel");

                var yesNo = new MessageDialog("m", "c", MessageBoxButton.YesNo, MessageBoxImage.None, MessageBoxResult.No);
                // APP-091 Yes, No
                Assert.Equal(new[] { "Yes", "No" }, Labels(yesNo));
                Assert.True(Buttons(yesNo)[1].IsDefault && !Buttons(yesNo)[0].IsDefault, "APP-091 the default asked for");
                var primary = Buttons(yesNo)[1].Style;
                Assert.True(primary != null && primary == yesNo.FindResource("PrimaryButton") && Buttons(yesNo)[0].Style != primary,
                            "APP-091 the default is highlighted");
                // APP-092 no Cancel: No
                Assert.Equal(MessageBoxResult.No, yesNo.Result);

                var labels = new Dictionary<MessageBoxResult, string> { [MessageBoxResult.Yes] = "Minimize to tray", [MessageBoxResult.No] = "Exit" };
                var close = new MessageDialog("m", "c", MessageBoxButton.YesNoCancel, MessageBoxImage.None, MessageBoxResult.Cancel, labels);
                // APP-091 Yes, No, Cancel with custom labels
                Assert.Equal(new[] { "Minimize to tray", "Exit", "Cancel" }, Labels(close));
                Assert.True(Buttons(close)[2].IsDefault, "APP-091 Cancel as the default");
                // APP-092 Cancel when there is one
                Assert.Equal(MessageBoxResult.Cancel, close.Result);

                var odd = new MessageDialog("m", "c", MessageBoxButton.YesNo, MessageBoxImage.None, MessageBoxResult.OK);
                Assert.True(Buttons(odd)[0].IsDefault, "APP-091 a default that isn't one of the buttons: the first");
            });
        }

        [Fact]
        public void An_input_dialog_shows_title_prompt_and_suggestion()
        {
            Sta(() =>
            {
                var d = new InputDialog("Save Layout", "Name this layout:", "Layout Dec 3");
                // APP-095 the title, also the window's title
                Assert.Equal(("Save Layout", "Save Layout"), (d.Title, d.TitleText.Text));
                // APP-095 the prompt
                Assert.Equal("Name this layout:", d.PromptText.Text);
                // APP-095 the suggestion
                Assert.Equal(("Layout Dec 3", "Layout Dec 3"), (d.InputBox.Text, d.Value));
                var buttons = ShortcutSpecTests.LogicalTree(d).OfType<Button>().ToList();
                // APP-095 Cancel and OK
                Assert.Equal(new[] { "Cancel", "OK" }, buttons.Select(b => (string)b.Content));
                Assert.True(buttons[1].IsDefault, "APP-095 Enter presses OK");
                Assert.True(buttons[0].IsCancel, "APP-097 Esc presses Cancel");
                // APP-095 no suggestion: empty
                Assert.Equal("", new InputDialog("Add Tab", "Name:", null!).Value);
            });
        }

        [Fact]
        public void The_welcome_explains_the_basics_and_offers_two_choices()
        {
            Sta(() =>
            {
                var welcome = new WelcomeDialog();
                // APP-080 its title
                Assert.Equal("Welcome to Pickets", welcome.Title);
                var texts = ShortcutSpecTests.LogicalTree(welcome).OfType<TextBlock>()
                    .Select(t => t.Inlines.Count > 0 ? string.Join(" ", t.Inlines.OfType<System.Windows.Documents.Run>().Select(r => r.Text)) : t.Text).ToList();
                foreach (var tip in new[] { "Nothing changes until you say so.", "Right-drag on empty desktop", "Left-drag selects items across fences",
                                            "Double-click a fence's title", "to roll it up", "Ctrl+Alt+F", "searches every fence", "Ctrl+Alt+H",
                                            "hides or shows all fences" })
                    Assert.True(texts.Any(t => t.Contains(tip)), "APP-081 the welcome explains: " + tip);
                var buttons = ShortcutSpecTests.LogicalTree(welcome).OfType<Button>().ToList();
                // APP-081 the two choices
                Assert.Equal(new[] { "I'll set it up myself", "Organize my desktop for me" }, buttons.Select(b => (string)b.Content));
                Assert.True(buttons[1].IsDefault && !buttons[1].IsCancel, "APP-081 Organize is the default (Enter)");
                Assert.True(buttons[0].IsCancel && !buttons[0].IsDefault, "APP-081 I'll set it up myself is Esc");
                Assert.False(welcome.OrganizeRequested, "APP-082 nothing is organized unless asked");
            });
        }

        [Fact]
        public void The_welcome_names_the_users_own_shortcuts()
        {
            Sta(() =>
            {
                string Tip(WelcomeDialog w) => System.Text.RegularExpressions.Regex.Replace(string.Join(" ", ShortcutSpecTests.LogicalTree(w).OfType<TextBlock>()
                    .SelectMany(t => t.Inlines.OfType<System.Windows.Documents.Run>()).Select(r => r.Text)), @"\s+", " ");

                var changed = new WelcomeDialog(new AppOptions { SearchHotkey = "Ctrl+Shift+Space", ToggleFencesHotkey = "Ctrl+Alt+Q" });
                Assert.True(Tip(changed).Contains("Ctrl+Shift+Space searches every fence."), "APP-081 the user's search shortcut: " + Tip(changed));
                Assert.True(Tip(changed).Contains("Ctrl+Alt+Q hides or shows all fences."), "APP-081 the user's hide-or-show shortcut");
                Assert.False(Tip(changed).Contains("Ctrl+Alt+F"), "APP-081 not the default once changed");

                var off = new WelcomeDialog(new AppOptions { GlobalHotkeys = false });
                Assert.True(Tip(off).Contains("Search fences on the Home page searches every fence.") &&
                            Tip(off).Contains("Hide all fences on the Home page hides or shows them."),
                            "APP-081 with global shortcuts off, Home's buttons: " + Tip(off));
                Assert.False(Tip(off).Contains("Ctrl+Alt"), "APP-081 and no keys that don't work");
            });
        }

        [Fact]
        public void The_window_counts_as_it_was_shown_while_it_is_in_the_tray()
        {
            // APP-010 hidden in the tray (minimized), a window maximized before counts as maximized
            Assert.Equal(WindowState.Maximized, MainWindow.ShownState(WindowState.Minimized, WindowState.Maximized));
            // APP-010 and a normal one as normal
            Assert.Equal(WindowState.Normal, MainWindow.ShownState(WindowState.Minimized, WindowState.Normal));
            // APP-071 an open, maximized window is brought back maximized
            Assert.Equal(WindowState.Maximized, MainWindow.ShownState(WindowState.Maximized, WindowState.Normal));
            // APP-071 an open, normal window stays normal
            Assert.Equal(WindowState.Normal, MainWindow.ShownState(WindowState.Normal, WindowState.Maximized));
        }

        [Fact]
        public void A_start_that_fails_logs_says_so_gives_the_icons_back_and_quits()
        {
            var steps = new List<string>();
            var result = App.OpenMainWindow<object>(() => throw new InvalidOperationException("boom"),
                (tag, ex) => steps.Add($"log {tag}: {ex.Message}"),
                message => steps.Add("tell " + message),
                () => steps.Add("icons"),
                code => steps.Add("shutdown " + code),
                @"C:\Logs\error.log");
            Assert.True(result == null, "APP-112 there is no window");
            // APP-112 logged as Startup, the icons back, the message, then exit code 1
            Assert.Equal(new[]
            {
                "log Startup: boom",
                "icons",
                "tell Pickets couldn't start: boom\n\nThe details are in the error log:\nC:\\Logs\\error.log",
                "shutdown 1",
            }, steps);

            steps.Clear();
            var window = new object();
            var opened = App.OpenMainWindow(() => window, (_, __) => steps.Add("log"), _ => steps.Add("tell"),
                                            () => steps.Add("icons"), _ => steps.Add("shutdown"), "log");
            Assert.True(opened == window && steps.Count == 0, "APP-112 a window that builds is used, and nothing else happens");
        }

        [Fact]
        public void A_window_that_never_read_its_settings_doesnt_save_over_them()
        {
            var dir = CfgSpecKit.TempDir();
            try
            {
                File.WriteAllText(Path.Combine(dir, "config.json"), "the user's settings");
                var w = CfgSpecKit.SettingsWindow(dir); // a fresh config, as when building failed before LoadConfig
                CfgSpecKit.Set(w, "_desktopWatchers", new List<FileSystemWatcher>());
                CfgSpecKit.Call(w, "OnClosed", EventArgs.Empty);
                // APP-112 config.json is left as it was
                Assert.Equal("the user's settings", File.ReadAllText(Path.Combine(dir, "config.json")));
            }
            finally { CfgSpecKit.Delete(dir); }
        }

        // ---------- helpers ----------

        private static List<Button> Buttons(MessageDialog d) => d.ButtonRow.Children.OfType<Button>().ToList();
        private static IEnumerable<string> Labels(MessageDialog d) => Buttons(d).Select(b => (string)b.Content);

        private static (System.Drawing.Color Back, System.Drawing.Color Text, System.Drawing.Color Disabled) Colors(System.Windows.Forms.ContextMenuStrip menu)
        {
            var c = menu.Renderer.GetType().GetField("_c", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(menu.Renderer)!;
            System.Drawing.Color P(string n) => (System.Drawing.Color)c.GetType().GetProperty(n)!.GetValue(c)!;
            return (P("Back"), P("Text"), P("Disabled"));
        }

        private static int Hex(string color) => Convert.ToInt32(color.TrimStart('#')[^6..], 16);

        internal static string RepoRoot()
        {
            var dir = new DirectoryInfo(AppContext.BaseDirectory);
            while (dir != null && !File.Exists(Path.Combine(dir.FullName, "Pickets.sln"))) dir = dir.Parent;
            return dir?.FullName ?? throw new DirectoryNotFoundException("No Pickets.sln above " + AppContext.BaseDirectory);
        }

        private static XDocument Palette(string name) => XDocument.Load(Path.Combine(RepoRoot(), "Pickets", "Themes", $"Palette.{name}.xaml"));

        internal static List<string> PaletteKeys(string name) =>
            Palette(name).Root!.Elements().Select(e => (string?)e.Attribute(XName.Get("Key", "http://schemas.microsoft.com/winfx/2006/xaml")))
                .Where(k => k != null).Select(k => k!).OrderBy(k => k).ToList();

        internal static string PaletteColor(string name, string key) =>
            (string)Palette(name).Root!.Elements().Single(e => (string?)e.Attribute(XName.Get("Key", "http://schemas.microsoft.com/winfx/2006/xaml")) == key)
                .Attribute("Color")!;

        private static void Sta(Action body)
        {
            Exception? error = null;
            var t = new Thread(() =>
            {
                try { body(); }
                catch (Exception e) { error = e; }
                finally { Dispatcher.CurrentDispatcher.InvokeShutdown(); }
            });
            t.SetApartmentState(ApartmentState.STA);
            t.Start();
            t.Join();
            if (error != null) ExceptionDispatchInfo.Capture(error).Throw();
        }
    }
}
