using System;
using System.Linq;
using System.Reflection;
using System.Runtime.ExceptionServices;
using System.Threading;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using Pickets.Services;
using Xunit;
using Button = System.Windows.Controls.Button;
using CheckBox = System.Windows.Controls.CheckBox;

namespace Pickets.Tests.Specs
{
    /// <summary>Names for screen readers and the high-contrast palette (docs/specs/access.md).
    /// Fences and tiles as screen readers see them are in Pickets.UiTests.</summary>
    public class AccessSpecTests
    {
        [Theory]
        [InlineData("", true)]          // icon-font glyph (private use area)
        [InlineData("✎", true)]
        [InlineData("✕", true)]
        [InlineData("–", true)]
        [InlineData("‹ ›", true)]
        [InlineData("+", true)]
        [InlineData("Close", false)]
        [InlineData("✕ Close", false)]
        [InlineData("", false)]
        [InlineData("   ", false)]
        [InlineData(null, false)]
        public void Symbols_and_glyphs_count_as_unreadable(string? text, bool symbolOnly)
        {
            Assert.True(Pickets.Services.Accessibility.IsSymbolOnly(text) == symbolOnly, $"A11Y-030 “{text}” symbol only: {symbolOnly}");
        }

        [Fact]
        public void Icon_buttons_are_read_by_their_tooltip_or_their_words()
        {
            Sta(() =>
            {
                var glyph = new Button { Content = "✕", ToolTip = "Close fence" };
                var glyphNoTip = new Button { Content = "✎" };
                var words = new Button { Content = "Save layout", ToolTip = "Saves it" };
                var panel = new Button { Content = new StackPanel { Children = { new TextBlock { Text = "" }, new TextBlock { Text = "Hide to tray" } } }, ToolTip = "Keep it running" };
                var border = new Button { Content = new Border { Child = new TextBlock { Text = "" } }, ToolTip = "Search" };
                var named = new Button { Content = "✕", ToolTip = "Tooltip" };
                AutomationProperties.SetName(named, "Already named");
                var root = new StackPanel { Children = { glyph, glyphNoTip, words, panel, border, named } };

                Pickets.Services.Accessibility.NameControls(root, null);

                // A11Y-030 a glyph is read by its tooltip
                Assert.Equal("Close fence", AutomationProperties.GetName(glyph));
                // A11Y-030 no tooltip: no made-up name
                Assert.Equal("", AutomationProperties.GetName(glyphNoTip));
                // A11Y-030 a text button keeps reading its text
                Assert.Equal("", AutomationProperties.GetName(words));
                // A11Y-030 words next to a glyph are read without the glyph
                Assert.Equal("Hide to tray", AutomationProperties.GetName(panel));
                // A11Y-030 only a glyph inside: the tooltip
                Assert.Equal("Search", AutomationProperties.GetName(border));
                // A11Y-030 a name already given stays
                Assert.Equal("Already named", AutomationProperties.GetName(named));
            });
        }

        [Fact]
        public void Controls_in_a_settings_row_are_read_by_the_row_title_but_buttons_are_not()
        {
            Sta(() =>
            {
                var rowStyle = new Style(typeof(DockPanel));
                var toggle = new CheckBox();
                var box = new TextBox();
                var button = new Button { Content = "System  ▾" };
                var named = new CheckBox();
                AutomationProperties.SetName(named, "Mine");
                var text = new StackPanel { Children = { new TextBlock { Text = "Use global shortcuts" }, new TextBlock { Text = "They work from any app." } } };
                var row = new DockPanel { Style = rowStyle, Children = { toggle, box, button, named, text } };
                var titleOnly = new CheckBox();
                var row2 = new DockPanel { Style = rowStyle, Children = { titleOnly, new StackPanel { Children = { new TextBlock { Text = "Theme" } } } } };
                var plainToggle = new CheckBox();
                var notARow = new DockPanel { Children = { plainToggle, new StackPanel { Children = { new TextBlock { Text = "Ignored" } } } } };

                Pickets.Services.Accessibility.NameControls(new StackPanel { Children = { row, row2, notARow } }, rowStyle);

                // A11Y-031 a switch is read by the row title
                Assert.Equal("Use global shortcuts", AutomationProperties.GetName(toggle));
                // A11Y-031 with the description as help text
                Assert.Equal("They work from any app.", AutomationProperties.GetHelpText(toggle));
                // A11Y-031 a shortcut box too
                Assert.Equal("Use global shortcuts", AutomationProperties.GetName(box));
                // A11Y-031 buttons in a row keep their own text
                Assert.Equal("", AutomationProperties.GetName(button));
                // A11Y-031 a control with a name keeps it
                Assert.Equal("Mine", AutomationProperties.GetName(named));
                // A11Y-031 a row without description: title only
                Assert.Equal(("Theme", ""), (AutomationProperties.GetName(titleOnly), AutomationProperties.GetHelpText(titleOnly)));
                // A11Y-031 only rows in the settings row style
                Assert.Equal("", AutomationProperties.GetName(plainToggle));
            });
        }

        [Fact]
        public void A_message_is_given_to_screen_readers_with_the_dialog()
        {
            Sta(() =>
            {
                var dialog = new MessageDialog("Delete fence “Work”?", "Delete Fence", MessageBoxButton.OKCancel, MessageBoxImage.Warning, MessageBoxResult.OK);
                var ok = dialog.ButtonRow.Children.OfType<Button>().First();
                // A11Y-034 the dialog carries the message
                Assert.Equal("Delete fence “Work”?", AutomationProperties.GetHelpText(dialog));
                // A11Y-034 so does its default button
                Assert.Equal("Delete fence “Work”?", AutomationProperties.GetHelpText(ok));
                // A11Y-034 the other buttons don't
                Assert.Equal("", AutomationProperties.GetHelpText(dialog.ButtonRow.Children.OfType<Button>().Last()));
            });
        }

        [Theory]
        [InlineData("Hub.OnAccent", ContrastRole.HighlightText)]
        [InlineData("Hub.AccentHover", ContrastRole.Highlight)]
        [InlineData("Dlg.Primary", ContrastRole.Highlight)]
        [InlineData("Dlg.PrimaryEdge", ContrastRole.Highlight)]
        [InlineData("Menu.ItemPress", ContrastRole.Highlight)]
        [InlineData("Dlg.BtnHover", ContrastRole.ButtonFace)]
        [InlineData("Dlg.BtnPress", ContrastRole.ButtonFace)]
        [InlineData("Dlg.BtnBorder", ContrastRole.ButtonText)]
        [InlineData("Dlg.CardEdge", ContrastRole.WindowText)]
        [InlineData("Hub.Border", ContrastRole.WindowText)]
        [InlineData("Menu.Separator", ContrastRole.WindowText)]
        [InlineData("Hub.ToggleThumb", ContrastRole.WindowText)]
        [InlineData("Hub.Text", ContrastRole.WindowText)]
        [InlineData("Dlg.Fg", ContrastRole.WindowText)]
        [InlineData("Menu.Foreground", ContrastRole.WindowText)]
        [InlineData("Dlg.Strong", ContrastRole.WindowText)]
        [InlineData("Dlg.Body", ContrastRole.WindowText)]
        [InlineData("Dlg.Subtle", ContrastRole.WindowText)]
        [InlineData("Search.Hint", ContrastRole.WindowText)]
        [InlineData("Search.Where", ContrastRole.WindowText)]
        [InlineData("QuickLook.Code", ContrastRole.WindowText)]
        [InlineData("Hub.Danger", ContrastRole.WindowText)]
        [InlineData("Hub.Warning", ContrastRole.WindowText)]
        [InlineData("Fence.DefaultSwatch", ContrastRole.WindowText)]
        [InlineData("Hub.Sidebar", ContrastRole.Window)]
        [InlineData("Hub.StateShown", ContrastRole.Window)]
        [InlineData("Dlg.Card", ContrastRole.Window)]
        [InlineData("QuickLook.Bg", ContrastRole.Window)]
        public void Every_kind_of_palette_key_has_its_contrast_role(string key, ContrastRole expected)
        {
            // A11Y-041 the part after the dot decides
            Assert.Equal(expected, Theme.RoleFor(key));
        }

        [Fact]
        public void Each_role_takes_the_current_Windows_color()
        {
            // A11Y-042 window background
            Assert.Equal(SystemColors.WindowColor, Theme.ContrastBrush(ContrastRole.Window).Color);
            // A11Y-042 window text
            Assert.Equal(SystemColors.WindowTextColor, Theme.ContrastBrush(ContrastRole.WindowText).Color);
            // A11Y-042 highlight
            Assert.Equal(SystemColors.HighlightColor, Theme.ContrastBrush(ContrastRole.Highlight).Color);
            // A11Y-042 highlight text
            Assert.Equal(SystemColors.HighlightTextColor, Theme.ContrastBrush(ContrastRole.HighlightText).Color);
            // A11Y-042 button face
            Assert.Equal(SystemColors.ControlColor, Theme.ContrastBrush(ContrastRole.ButtonFace).Color);
            // A11Y-042 button text
            Assert.Equal(SystemColors.ControlTextColor, Theme.ContrastBrush(ContrastRole.ButtonText).Color);
        }

        [Fact]
        public void The_contrast_palette_has_every_palette_key()
        {
            Sta(() =>
            {
                var contrast = (ResourceDictionary)typeof(Theme).GetMethod("ContrastPalette", BindingFlags.NonPublic | BindingFlags.Static)!.Invoke(null, null)!;
                var keys = contrast.Keys.OfType<string>().OrderBy(k => k).ToList();
                // A11Y-043 the same keys as the light palette
                Assert.Equal(AppSpecTests.PaletteKeys("Light"), keys);
                // A11Y-043 the same keys as the dark palette
                Assert.Equal(AppSpecTests.PaletteKeys("Dark"), keys);
                Assert.All(keys, k => Assert.Equal(Theme.ContrastBrush(Theme.RoleFor(k)).Color, ((SolidColorBrush)contrast[k]).Color));
            });
        }

        [Theory]
        [InlineData(255, 255, 255, true)]
        [InlineData(0, 0, 0, false)]
        [InlineData(0, 0, 255, false)]       // 0.114 * 255 = 29
        [InlineData(255, 255, 0, true)]      // 226
        [InlineData(150, 150, 150, false)]   // exactly 150 is not above it
        [InlineData(151, 151, 151, true)]
        public void Under_high_contrast_light_means_a_bright_window_color(byte r, byte g, byte b, bool light)
        {
            var isLight = typeof(Theme).GetMethod("IsLightColor", BindingFlags.NonPublic | BindingFlags.Static)!;
            Assert.True((bool)isLight.Invoke(null, new object[] { Color.FromRgb(r, g, b) })! == light,
                        $"A11Y-044 {r},{g},{b} light: {light}");
        }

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

    public class SettingSwitchXamlSpecTests
    {
        [Fact]
        public void Every_switch_in_the_Pickets_window_is_a_SettingSwitch()
        {
            var xaml = CfgSpecKit.ReadRepoFile(@"Pickets\MainWindow.xaml");
            int plain = System.Text.RegularExpressions.Regex.Matches(xaml, @"<CheckBox\b[^>]*StaticResource Hub\.Toggle").Count;
            int switches = System.Text.RegularExpressions.Regex.Matches(xaml, @"<controls:SettingSwitch\b[^>]*StaticResource Hub\.Toggle").Count;
            Assert.True(plain == 0, $"A11Y-035 no switch is a plain CheckBox ({plain} are)");
            Assert.True(switches == 18, $"A11Y-035 all 18 switches are SettingSwitches ({switches})");
        }
    }
}
