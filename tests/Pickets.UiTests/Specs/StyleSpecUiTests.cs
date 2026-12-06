using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Pickets.Services;
using Xunit;

namespace Pickets.UiTests.Specs.Fences
{
    public class StyleSpecUiTests
    {
        private static FenceWindow Open(FenceModel m) => SpecUi.Open(m);
        private static void Settle() => SpecUi.Settle();
        private static FenceModel Model() => SpecUi.Fence("Work", 100, 100, 320, 220);

        private static Color C(Brush? b) => ((SolidColorBrush)b!).Color;
        private static Color Res(FenceWindow f, string key) => C((Brush)f.Resources[key]);
        private static Color Rgb(int r, int g, int b, byte a = 255) => Color.FromArgb(a, (byte)r, (byte)g, (byte)b);
        private static Color Opaque(Color c) => Color.FromRgb(c.R, c.G, c.B);

        // The tint the spec states: the given share of the way from the base color to the accent.
        private static Color Mix(Color accent, Color b, double amount) => Color.FromRgb(
            (byte)Math.Round(b.R + (accent.R - b.R) * amount),
            (byte)Math.Round(b.G + (accent.G - b.G) * amount),
            (byte)Math.Round(b.B + (accent.B - b.B) * amount));

        private static void LightTheme(bool light) => typeof(Theme).GetProperty(nameof(Theme.IsLight))!.SetValue(null, light);

        /// <summary>A black picture, written to a temp folder.</summary>
        private static string Picture(int width = 64, int height = 32)
        {
            var path = Path.Combine(Ui.TempFolder(), "picture.png");
            var pixels = new byte[width * height * 4];
            var bmp = BitmapSource.Create(width, height, 96, 96, PixelFormats.Bgr32, null, pixels, width * 4);
            var enc = new PngBitmapEncoder();
            enc.Frames.Add(BitmapFrame.Create(bmp));
            using (var s = File.Create(path)) enc.Save(s);
            return path;
        }

        [Fact]
        public void Each_color_preset_is_saved_and_ticked()
        {
            Ui.Run(() =>
            {
                FenceWindow.Options = new AppOptions();
                var model = Model();
                var fence = Open(model);
                int saves = 0;
                fence.Changed += (_, __) => saves++;
                Settle();
                foreach (var tag in new[] { "#3B82F6", "#14B8A6", "#22C55E", "#F59E0B", "#EF4444", "#EC4899", "#8B5CF6", "" })
                {
                    SpecUi.Click(SpecUi.ByTag(fence.ColorMenu, tag));
                    // STYLE-010 saved as AccentColor (Default: none)
                    Assert.Equal(tag == "" ? null : tag, model.AccentColor);
                    SpecUi.RefreshMenu(fence);
                    // STYLE-010 ticked in the menu
                    Assert.Equal(new[] { tag }, SpecUi.Ticked(fence.ColorMenu));
                }
                Assert.True(saves == 8, "STYLE-010 each choice is saved");
            });
        }

        [Fact]
        public void The_color_menu_ticks_only_the_fences_color_never_custom()
        {
            Ui.Run(() =>
            {
                FenceWindow.Options = new AppOptions();
                var model = Model();
                var fence = Open(model);
                Settle();
                // Every entry, untagged ones (Custom…) included, by its header.
                string[] Ticked() => fence.ColorMenu.Items.OfType<System.Windows.Controls.MenuItem>().Where(m => m.IsChecked)
                                                       .Select(m => Convert.ToString(m.Header) ?? "").ToArray();

                SpecUi.RefreshMenu(fence);
                Assert.True(Ticked().SequenceEqual(new[] { "Default" }), "STYLE-010 no color: only Default is ticked, not Custom… (" + string.Join(", ", Ticked()) + ")");

                SpecUi.Click(SpecUi.ByTag(fence.ColorMenu, "#14B8A6"));
                SpecUi.RefreshMenu(fence);
                Assert.True(Ticked().SequenceEqual(new[] { "Teal" }), "STYLE-010 a preset: only it is ticked (" + string.Join(", ", Ticked()) + ")");

                model.AccentColor = "#123456";
                SpecUi.RefreshMenu(fence);
                Assert.True(Ticked().Length == 0, "STYLE-010 a custom color leaves every entry unticked (" + string.Join(", ", Ticked()) + ")");
            });
        }

        [Fact]
        public void Default_colors_follow_the_theme_and_a_color_tints_them()
        {
            Ui.Run(() =>
            {
                FenceWindow.Options = new AppOptions();
                var model = Model();
                var fence = Open(model);
                Settle();
                try
                {
                    // STYLE-012 dark theme: title bar #2B2B2B
                    Assert.Equal(Rgb(0x2B, 0x2B, 0x2B), C(fence.TitleBar.Background));
                    // STYLE-012 dark theme: body #202020 (at the default 0.92)
                    Assert.Equal(Rgb(0x20, 0x20, 0x20, 235), C(fence.RootBorder.Background));

                    var blue = Rgb(0x3B, 0x82, 0xF6);
                    SpecUi.Click(SpecUi.ByTag(fence.ColorMenu, "#3B82F6"));
                    // STYLE-013 the title bar 55 % of the way to the color
                    Assert.Equal(Mix(blue, Rgb(0x2B, 0x2B, 0x2B), 0.55), C(fence.TitleBar.Background));
                    // STYLE-013 the body 16 %
                    Assert.Equal(Mix(blue, Rgb(0x20, 0x20, 0x20), 0.16), Opaque(C(fence.RootBorder.Background)));

                    LightTheme(true);
                    fence.ApplyTheme();
                    // STYLE-013 light theme: the title bar 40 %
                    Assert.Equal(Mix(blue, Rgb(0xE3, 0xE6, 0xEB), 0.40), C(fence.TitleBar.Background));
                    // STYLE-013 light theme: the body 12 %
                    Assert.Equal(Mix(blue, Rgb(0xF4, 0xF5, 0xF7), 0.12), Opaque(C(fence.RootBorder.Background)));

                    SpecUi.Click(SpecUi.ByTag(fence.ColorMenu, ""));
                    // STYLE-012 light theme: title bar #E3E6EB, repainted on a theme switch
                    Assert.Equal(Rgb(0xE3, 0xE6, 0xEB), C(fence.TitleBar.Background));
                    // STYLE-012 light theme: body #F4F5F7
                    Assert.Equal(Rgb(0xF4, 0xF5, 0xF7), Opaque(C(fence.RootBorder.Background)));

                    model.AccentColor = "not a color";
                    fence.ApplyTheme();
                    // STYLE-013 a color that can't be read is ignored
                    Assert.Equal(Rgb(0xE3, 0xE6, 0xEB), C(fence.TitleBar.Background));
                }
                finally { LightTheme(false); }
            });
        }

        [Fact]
        public void Under_a_picture_the_light_theme_keeps_the_dark_base()
        {
            Ui.Run(() =>
            {
                FenceWindow.Options = new AppOptions();
                var model = Model();
                model.BackgroundMedia = Picture();
                var fence = Open(model);
                Settle();
                try
                {
                    LightTheme(true);
                    fence.ApplyTheme();
                    // STYLE-014 the darkening layer keeps the dark body color
                    Assert.Equal(Rgb(0x20, 0x20, 0x20), Opaque(C(fence.TintLayer.Background)));
                    // STYLE-014 the title bar too
                    Assert.Equal(Rgb(0x2B, 0x2B, 0x2B), C(fence.TitleBar.Background));
                }
                finally { LightTheme(false); }
            });
        }

        [Fact]
        public void Text_is_dark_on_light_and_light_on_dark()
        {
            Ui.Run(() =>
            {
                FenceWindow.Options = new AppOptions();
                var model = Model();
                var fence = Open(model);
                Settle();
                var dark = Rgb(0x1F, 0x23, 0x2B);
                var light = Rgb(0xE0, 0xE0, 0xE0);
                // STYLE-020 dark title bar: light title
                Assert.Equal(light, Res(fence, "Fence.TitleFg"));
                // STYLE-020 dark title bar: light buttons
                Assert.Equal(Rgb(0xC7, 0xCB, 0xD1), Res(fence, "Fence.ButtonFg"));

                model.AccentColor = "#F0F0F0"; // the title bar comes out 151 bright: light
                fence.ApplyTheme();
                // STYLE-020 light title bar: dark title
                Assert.Equal(dark, Res(fence, "Fence.TitleFg"));
                // STYLE-020 light title bar: dark buttons
                Assert.Equal(Rgb(0x4A, 0x51, 0x5E), Res(fence, "Fence.ButtonFg"));

                model.AccentColor = "#EBEBEB"; // 149 bright: dark
                fence.ApplyTheme();
                // STYLE-020 just under 150 counts as dark
                Assert.Equal(light, Res(fence, "Fence.TitleFg"));

                model.AccentColor = null;
                fence.ApplyTheme();
                // STYLE-021 a dark body: light labels
                Assert.Equal(Rgb(0xEA, 0xEA, 0xEA), Res(fence, "Fence.LabelFg"));
                try
                {
                    LightTheme(true);
                    fence.ApplyTheme();
                    // STYLE-021 a light, nearly opaque body: dark labels
                    Assert.Equal(Rgb(0x1A, 0x1D, 0x24), Res(fence, "Fence.LabelFg"));
                    // STYLE-021 and dark hints
                    Assert.Equal(Rgb(0x5C, 0x65, 0x77), Res(fence, "Fence.Hint"));
                    model.BackgroundOpacity = 0.5;
                    fence.ApplyTheme();
                    // STYLE-021 half opaque still counts
                    Assert.Equal(Rgb(0x1A, 0x1D, 0x24), Res(fence, "Fence.LabelFg"));
                    model.BackgroundOpacity = 0.4;
                    fence.ApplyTheme();
                    // STYLE-021 mostly see-through: light labels
                    Assert.Equal(Rgb(0xEA, 0xEA, 0xEA), Res(fence, "Fence.LabelFg"));
                    // STYLE-021 and light hints
                    Assert.Equal(Rgb(0x9A, 0xA3, 0xB5), Res(fence, "Fence.Hint"));
                }
                finally { LightTheme(false); }
            });
        }

        [Fact]
        public void Title_sizes()
        {
            Ui.Run(() =>
            {
                FenceWindow.Options = new AppOptions();
                var model = Model();
                var fence = Open(model);
                Settle();
                // STYLE-030 a new fence's title is 12
                Assert.Equal(12, fence.TitleText.FontSize);
                foreach (var size in new[] { 11, 12, 14, 16 })
                {
                    SpecUi.Click(SpecUi.ByTag(fence.TitleSizeMenu, size.ToString()));
                    // STYLE-030 saved
                    Assert.Equal(size, model.TitleFontSize);
                    // STYLE-030 shown
                    Assert.Equal(size, fence.TitleText.FontSize);
                    SpecUi.RefreshMenu(fence);
                    // STYLE-030 ticked
                    Assert.Equal(new[] { size.ToString() }, SpecUi.Ticked(fence.TitleSizeMenu));
                }
                model.TitleFontSize = 0;
                fence.ApplyTheme();
                // STYLE-030 0 shows as 12
                Assert.Equal(12, fence.TitleText.FontSize);
                model.TitleFontSize = -4;
                fence.ApplyTheme();
                // STYLE-030 below 0 too
                Assert.Equal(12, fence.TitleText.FontSize);
            });
        }

        [Fact]
        public void Transparency_fades_the_body_but_not_the_title_bar()
        {
            Ui.Run(() =>
            {
                FenceWindow.Options = new AppOptions();
                var model = Model();
                var fence = Open(model);
                int saves = 0;
                fence.Changed += (_, __) => saves++;
                Settle();
                foreach (var (tag, alpha) in new[] { ("1.00", 255), ("0.90", 230), ("0.75", 191), ("0.60", 153), ("0.40", 102), ("0.20", 51), ("0.00", 0) })
                {
                    SpecUi.Click(SpecUi.ByTag(fence.TransparencyMenu, tag));
                    // STYLE-040 saved
                    Assert.Equal(double.Parse(tag, System.Globalization.CultureInfo.InvariantCulture), model.BackgroundOpacity);
                    // STYLE-040 the body fades
                    Assert.Equal(alpha, C(fence.RootBorder.Background).A);
                    // STYLE-040 the title bar stays solid
                    Assert.Equal(255, C(fence.TitleBar.Background).A);
                    SpecUi.RefreshMenu(fence);
                    // STYLE-040 ticked
                    Assert.Equal(new[] { tag }, SpecUi.Ticked(fence.TransparencyMenu));
                }
                Assert.True(saves == 7, "STYLE-040 each choice is saved");

                model.BackgroundOpacity = 1.7;
                fence.ApplyTheme();
                // STYLE-040 over 1 counts as 1
                Assert.Equal(255, C(fence.RootBorder.Background).A);
                model.BackgroundOpacity = -0.3;
                fence.ApplyTheme();
                // STYLE-040 under 0 counts as 0
                Assert.Equal(0, C(fence.RootBorder.Background).A);
            });
        }

        [Fact]
        public void Frosted_glass_turns_on_and_off_and_lowers_a_nearly_opaque_fence()
        {
            Ui.Run(() =>
            {
                FenceWindow.Options = new AppOptions();
                var model = Model();
                var fence = Open(model);
                int saves = 0;
                fence.Changed += (_, __) => saves++;
                Settle();

                SpecUi.Click(fence.MiGlass);
                Assert.True(model.Glass, "STYLE-041 on");
                // STYLE-041 0.92 is brought down to 0.6
                Assert.Equal(0.6, model.BackgroundOpacity);
                SpecUi.RefreshMenu(fence);
                Assert.True(fence.MiGlass.IsChecked, "STYLE-041 ticked while on");

                SpecUi.Click(fence.MiGlass);
                Assert.False(model.Glass, "STYLE-041 off");
                // STYLE-041 turning it off leaves the transparency
                Assert.Equal(0.6, model.BackgroundOpacity);
                Assert.True(saves == 2, "STYLE-041 saved");

                model.BackgroundOpacity = 0.7;
                SpecUi.Click(fence.MiGlass);
                // STYLE-041 70 % stays 70 %
                Assert.Equal(0.7, model.BackgroundOpacity);
                SpecUi.Click(fence.MiGlass);
                model.BackgroundOpacity = 0.75;
                SpecUi.Click(fence.MiGlass);
                // STYLE-041 more than 70 % comes down to 60 %
                Assert.Equal(0.6, model.BackgroundOpacity);
            });
        }

        [Fact]
        public void A_missing_background_shows_the_normal_color()
        {
            Ui.Run(() =>
            {
                FenceWindow.Options = new AppOptions();
                var model = Model();
                model.BackgroundMedia = Path.Combine(Ui.TempFolder(), "gone.jpg");
                var fence = Open(model);
                Settle();
                Assert.True(fence.MediaLayer.Background == Brushes.Transparent, "STYLE-052 no picture");
                // STYLE-052 the normal body color
                Assert.Equal(Rgb(0x20, 0x20, 0x20, 235), C(fence.RootBorder.Background));
            });
        }

        private static void HighContrast(bool on) => typeof(Theme).GetProperty(nameof(Theme.IsHighContrast))!.SetValue(null, on);

        [Fact]
        public void A_background_chosen_under_high_contrast_is_kept_and_shows_once_contrast_is_off()
        {
            Ui.Run(() =>
            {
                FenceWindow.Options = new AppOptions();
                var model = Model();
                var fence = Open(model);
                Settle();
                var picture = Picture();
                var broken = Path.Combine(Ui.TempFolder(), "broken.png");
                File.WriteAllText(broken, "not a picture");
                using var answers = new Answers();
                HighContrast(true);
                try
                {
                    fence.ApplyTheme();
                    Assert.False((bool)SpecUi.Call(fence, "UseBackground", broken)!, "STYLE-080 a file that can't be shown is refused");
                    Ui.Pump(200);
                    Assert.True(answers.Seen.Any(s => s.Text == "That file couldn't be used as a background."), "STYLE-080 refused with the message, as in STYLE-050");
                    Assert.True(model.BackgroundMedia == null, "STYLE-080 nothing is saved for a refused file");

                    int seen = answers.Seen.Count;
                    Assert.True((bool)SpecUi.Call(fence, "UseBackground", picture)!, "STYLE-080 under high contrast a picture can still be chosen");
                    Ui.Pump(200);
                    Assert.True(answers.Seen.Count == seen, "STYLE-080 no message for a file that can be shown");
                    // STYLE-080 saved as BackgroundMedia
                    Assert.Equal(picture, model.BackgroundMedia);
                    Assert.True(fence.MediaLayer.Background == Brushes.Transparent, "STYLE-080 no picture shows under high contrast");
                }
                finally { HighContrast(false); }

                fence.ApplyTheme();
                Assert.True(fence.MediaLayer.Background is ImageBrush, "STYLE-080 the picture shows once contrast is off");
            });
        }

        [Fact]
        public void A_picture_background_fits_fades_and_darkens()
        {
            Ui.Run(() =>
            {
                FenceWindow.Options = new AppOptions();
                var model = Model();
                model.BackgroundMedia = Picture(3000, 10);
                var fence = Open(model);
                int saves = 0;
                fence.Changed += (_, __) => saves++;
                Settle();

                var brush = (ImageBrush)fence.MediaLayer.Background;
                int expected = (int)Math.Min(2560, 1600 * VisualTreeHelper.GetDpi(fence).DpiScaleX);
                // STYLE-056 decoded at most 1600 px wide times the scale
                Assert.Equal(expected, ((BitmapSource)brush.ImageSource).PixelWidth);
                // STYLE-055 the picture fades with the transparency
                Assert.Equal(0.92, brush.Opacity, 3);
                // STYLE-053 Fill crops to cover by default
                Assert.Equal(Stretch.UniformToFill, brush.Stretch);
                Assert.True(fence.RootBorder.Background == Brushes.Transparent, "STYLE-053 nothing under a picture that covers the fence");

                foreach (var (tag, stretch) in new[] { ("Fit", Stretch.Uniform), ("Stretch", Stretch.Fill), ("Fill", Stretch.UniformToFill) })
                {
                    SpecUi.Click(SpecUi.ByTag(fence.BgFitMenu, tag));
                    // STYLE-053 saved
                    Assert.Equal(Enum.Parse<FenceBackgroundFit>(tag), model.BackgroundFit);
                    // STYLE-053 how the picture fills the fence
                    Assert.Equal(stretch, ((ImageBrush)fence.MediaLayer.Background).Stretch);
                    if (tag == "Fit")
                    {
                        // STYLE-053 the bands around a fitted picture show the body color
                        Assert.Equal(Rgb(0x20, 0x20, 0x20, 235), C(fence.RootBorder.Background));
                    }
                    SpecUi.RefreshMenu(fence);
                    // STYLE-053 ticked
                    Assert.Equal(new[] { tag }, SpecUi.Ticked(fence.BgFitMenu));
                }

                foreach (var (tag, alpha) in new[] { ("0.00", 0), ("0.20", 47), ("0.55", 129), ("0.35", 82) })
                {
                    SpecUi.Click(SpecUi.ByTag(fence.BgDimMenu, tag));
                    // STYLE-054 saved
                    Assert.Equal(double.Parse(tag, System.Globalization.CultureInfo.InvariantCulture), model.BackgroundDim);
                    // STYLE-054 the layer's strength times the opacity
                    Assert.Equal(alpha, C(fence.TintLayer.Background).A);
                    // STYLE-054 in the body's color
                    Assert.Equal(Rgb(0x20, 0x20, 0x20), Opaque(C(fence.TintLayer.Background)));
                    SpecUi.RefreshMenu(fence);
                    // STYLE-054 ticked
                    Assert.Equal(new[] { tag }, SpecUi.Ticked(fence.BgDimMenu));
                }

                SpecUi.Click(SpecUi.ByTag(fence.TransparencyMenu, "0.60"));
                // STYLE-055 fades along with a new transparency
                Assert.Equal(0.6, ((ImageBrush)fence.MediaLayer.Background).Opacity, 3);
                Assert.True(saves == 8, $"STYLE-053 and STYLE-054 each choice is saved ({saves})");
            });
        }

        [Fact]
        public void Background_menu_entries_are_grayed_out_without_a_background()
        {
            Ui.Run(() =>
            {
                FenceWindow.Options = new AppOptions();
                var model = Model();
                var fence = Open(model);
                int saves = 0;
                fence.Changed += (_, __) => saves++;
                Settle();
                (bool, bool, bool, bool) Enabled()
                {
                    SpecUi.RefreshMenu(fence);
                    return (fence.MiRemoveBackground.IsEnabled, fence.BgFitMenu.IsEnabled, fence.BgDimMenu.IsEnabled, fence.MiMuteBackground.IsEnabled);
                }
                // STYLE-057 no background: all grayed out
                Assert.Equal((false, false, false, false), Enabled());
                model.BackgroundMedia = Picture();
                // STYLE-057 a picture: everything but Mute
                Assert.Equal((true, true, true, false), Enabled());
                model.BackgroundMedia = @"C:\Videos\clip.MP4";
                // STYLE-057 a video: Mute too
                Assert.Equal((true, true, true, true), Enabled());

                SpecUi.Click(fence.MiRemoveBackground);
                Assert.True(model.BackgroundMedia == null, "STYLE-057 removed");
                Assert.True(saves == 1, "STYLE-057 saved");
            });
        }

        [Fact]
        public void Mute_video_sound_is_per_fence()
        {
            Ui.Run(() =>
            {
                FenceWindow.Options = new AppOptions();
                var model = Model();
                model.BackgroundMedia = @"C:\Videos\clip.mp4";
                var fence = Open(model);
                var other = Open(SpecUi.Fence("Other", 500, 100, 320, 220));
                int saves = 0;
                fence.Changed += (_, __) => saves++;
                Settle();
                SpecUi.RefreshMenu(fence);
                Assert.True(fence.MiMuteBackground.IsChecked, "STYLE-058 ticked while muted");

                SpecUi.Click(fence.MiMuteBackground);
                Assert.False(model.BackgroundMuted, "STYLE-058 sound on");
                Assert.True(saves == 1, "STYLE-058 saved");
                Assert.True(other.Model.BackgroundMuted, "STYLE-058 only for that fence");
                SpecUi.RefreshMenu(fence);
                Assert.False(fence.MiMuteBackground.IsChecked, "STYLE-058 not ticked with sound on");
                SpecUi.Click(fence.MiMuteBackground);
                Assert.True(model.BackgroundMuted, "STYLE-058 muted again");
            });
        }

        [Fact]
        public void Icon_sizes_set_the_icon_tile_and_row_sizes()
        {
            Ui.Run(() =>
            {
                FenceWindow.Options = new AppOptions();
                var model = Model();
                var fence = Open(model);
                Settle();
                foreach (var (tag, icon, row) in new[] { ("Small", 32, 16), ("Large", 64, 24), ("Medium", 48, 20) })
                {
                    SpecUi.Click(SpecUi.ByTag(fence.IconSizeMenu, tag));
                    // STYLE-060 saved
                    Assert.Equal(Enum.Parse<FenceIconSize>(tag), model.IconSize);
                    // STYLE-060 the icon size and the tile around it
                    Assert.Equal((icon, icon + 44.0, icon + 55.0, row), (fence.IconPx, fence.TileWidth, fence.TileHeight, fence.RowIconPx));
                    SpecUi.RefreshMenu(fence);
                    // STYLE-060 ticked
                    Assert.Equal(new[] { tag }, SpecUi.Ticked(fence.IconSizeMenu));
                }
            });
        }

        [Fact]
        public void Tile_labels_show_two_full_lines_inside_the_tile()
        {
            Ui.Run(() =>
            {
                FenceWindow.Options = new AppOptions();
                var model = SpecUi.Fence("Work", 100, 100, 420, 320);
                var fence = Open(model);
                const string name = "a folder name long enough to need three or more lines on any tile";
                var folder = Path.Combine(Ui.TempFolder(), name);
                Directory.CreateDirectory(folder);
                fence.AddItems(new[] { folder });
                Settle();
                foreach (var tag in new[] { "Small", "Medium", "Large" })
                {
                    SpecUi.Click(SpecUi.ByTag(fence.IconSizeMenu, tag));
                    Settle();
                    var label = SpecUi.FindVisual<System.Windows.Controls.TextBlock>(fence).Single(t => t.Text == name);

                    // The label's own line height, for Latin text and for text a fallback font draws.
                    double Lines(string text)
                    {
                        var probe = new System.Windows.Controls.TextBlock
                        {
                            Text = text,
                            FontFamily = label.FontFamily,
                            FontSize = label.FontSize,
                            LineHeight = label.LineHeight,
                            LineStackingStrategy = label.LineStackingStrategy,
                        };
                        probe.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
                        return probe.DesiredSize.Height;
                    }
                    foreach (var line in new[] { "Ag", "日本語" })
                    {
                        Assert.True(Math.Abs(Lines(line) - 15) < 0.01, $"ITEM-008 {tag}: a line of '{line}' is 15 px ({Lines(line)})");
                        Assert.True(Lines(line + "\n" + line) <= label.MaxHeight, $"ITEM-008 {tag}: two lines of '{line}' fit ({Lines(line + "\n" + line)} > {label.MaxHeight})");
                        Assert.True(Lines(line + "\n" + line + "\n" + line) > label.MaxHeight, $"ITEM-008 {tag}: a third line of '{line}' is cut");
                    }
                    Assert.True(label.TextWrapping == TextWrapping.Wrap && label.TextTrimming == TextTrimming.CharacterEllipsis,
                        $"ITEM-008 {tag}: the label wraps and ends with an ellipsis when cut");

                    // The tile's card, with the label at its full two lines, fits in the tile.
                    var card = (FrameworkElement)VisualTreeHelper.GetParent(VisualTreeHelper.GetParent(label));
                    card.Measure(new Size(fence.TileWidth, double.PositiveInfinity));
                    Assert.True(card.DesiredSize.Height <= fence.TileHeight + 0.5,
                        $"STYLE-060 {tag}: a two-line label fits in the tile ({card.DesiredSize.Height} > {fence.TileHeight})");
                    card.InvalidateMeasure();
                }
            });
        }

        [Fact]
        public void Ctrl_and_the_mouse_wheel_change_the_icon_size_within_its_limits()
        {
            Ui.Run(() =>
            {
                FenceWindow.Options = new AppOptions();
                var model = Model();
                var fence = Open(model);
                int saves = 0;
                fence.Changed += (_, __) => saves++;
                Settle();
                bool Wheel(int delta)
                {
                    var e = new MouseWheelEventArgs(Mouse.PrimaryDevice, 0, delta) { RoutedEvent = UIElement.PreviewMouseWheelEvent };
                    SpecUi.Call(fence, "FenceWindow_PreviewMouseWheel", fence, e);
                    return e.Handled;
                }

                Assert.False(Wheel(120), "STYLE-061 without Ctrl the wheel is left to scroll");
                // STYLE-061 without Ctrl the size stays
                Assert.Equal(FenceIconSize.Medium, model.IconSize);
                using (SpecUi.Hold(SpecUi.VK_CONTROL))
                {
                    Wheel(120);
                    // STYLE-061 wheel up: one size larger
                    Assert.Equal(FenceIconSize.Large, model.IconSize);
                    // STYLE-061 shown at once
                    Assert.Equal(64, fence.IconPx);
                    Wheel(120);
                    // STYLE-061 stops at Large
                    Assert.Equal(FenceIconSize.Large, model.IconSize);
                    Assert.True(saves == 1, "STYLE-061 saved once: nothing changed at the limit");
                    Wheel(-120);
                    // STYLE-061 wheel down: one size smaller
                    Assert.Equal(FenceIconSize.Medium, model.IconSize);
                    Wheel(-120);
                    Wheel(-120);
                    // STYLE-061 stops at Small
                    Assert.Equal(FenceIconSize.Small, model.IconSize);
                    Assert.True(saves == 3, "STYLE-061 each step is saved");
                }
            });
        }

        [Fact]
        public void View_switches_between_tiles_and_rows()
        {
            Ui.Run(() =>
            {
                FenceWindow.Options = new AppOptions();
                var model = Model();
                var fence = Open(model);
                int saves = 0;
                fence.Changed += (_, __) => saves++;
                Settle();
                Assert.True(ReferenceEquals(fence.FindResource("TilePanel"), fence.Items.ItemsPanel), "STYLE-062 Icons: tiles");

                SpecUi.Click(SpecUi.ByTag(fence.ViewMenu, "List"));
                // STYLE-062 saved
                Assert.Equal(FenceView.List, model.View);
                Assert.True(ReferenceEquals(fence.FindResource("RowPanel"), fence.Items.ItemsPanel), "STYLE-062 List: rows");
                Assert.True(ReferenceEquals(fence.FindResource("RowTemplate"), fence.Items.ItemTemplate), "STYLE-062 one row per item");
                SpecUi.RefreshMenu(fence);
                // STYLE-062 ticked
                Assert.Equal(new[] { "List" }, SpecUi.Ticked(fence.ViewMenu));

                SpecUi.Click(SpecUi.ByTag(fence.ViewMenu, "Icons"));
                Assert.True(ReferenceEquals(fence.FindResource("TilePanel"), fence.Items.ItemsPanel), "STYLE-062 back to tiles");
                Assert.True(saves == 2, "STYLE-062 saved");
            });
        }
    }
}
