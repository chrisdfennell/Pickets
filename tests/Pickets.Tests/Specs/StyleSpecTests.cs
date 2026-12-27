using System.IO;
using System.Linq;
using System.Reflection;
using System.Xml.Linq;
using Pickets;
using Xunit;

namespace Pickets.Tests.Specs.Fences
{
    public class StyleSpecTests
    {
        [Fact]
        public void A_new_fence_has_the_default_look()
        {
            var m = new FenceModel();
            Assert.True(m.AccentColor == null, "STYLE-001 no color");
            // STYLE-001 title size 12
            Assert.Equal(12, m.TitleFontSize);
            // STYLE-001 transparency 0.92
            Assert.Equal(0.92, m.BackgroundOpacity);
            Assert.False(m.Glass, "STYLE-001 no frosted glass");
            Assert.True(m.BackgroundMedia == null, "STYLE-001 no background");
            // STYLE-001 fit Fill
            Assert.Equal(FenceBackgroundFit.Fill, m.BackgroundFit);
            // STYLE-001 darkening 0.35
            Assert.Equal(0.35, m.BackgroundDim);
            Assert.True(m.BackgroundMuted, "STYLE-001 video sound off");
            // STYLE-001 Medium icons
            Assert.Equal(FenceIconSize.Medium, m.IconSize);
            // STYLE-001 Icons view
            Assert.Equal(FenceView.Icons, m.View);
            // STYLE-001 Left alignment
            Assert.Equal(FenceAlignment.Left, m.Alignment);
        }

        private static XElement Menu(string name) => ShippedXaml.Named(ShippedXaml.FenceWindow(), name);

        [Fact]
        public void The_color_menu_offers_default_and_seven_presets_with_swatches()
        {
            var menu = Menu("ColorMenu");
            var presets = ShippedXaml.Items(menu).Where(i => i.Tag != null).Select(i => (i.Header, i.Tag!, i.Click!)).ToList();
            // STYLE-010 Default and the seven presets, with their colors, in this order
            Assert.Equal(new[]
            {
                ("Default", "", "Color_Click"), ("Blue", "#3B82F6", "Color_Click"), ("Teal", "#14B8A6", "Color_Click"),
                ("Green", "#22C55E", "Color_Click"), ("Amber", "#F59E0B", "Color_Click"), ("Red", "#EF4444", "Color_Click"),
                ("Pink", "#EC4899", "Color_Click"), ("Purple", "#8B5CF6", "Color_Click"),
            }, presets);
            foreach (var item in menu.Elements(ShippedXaml.Wpf + "MenuItem").Where(m => (string?)m.Attribute("Tag") is { Length: > 0 }))
            {
                var swatch = item.Descendants(ShippedXaml.Wpf + "Rectangle").Single();
                Assert.True((string?)swatch.Attribute("Fill") == (string?)item.Attribute("Tag"),
                            $"STYLE-010 the {(string?)item.Attribute("Header")} swatch shows its color");
            }
            Assert.True(ShippedXaml.Items(menu).Any(i => i.Header == "Custom…" && i.Click == "CustomColor_Click"),
                        "STYLE-011 the Color menu has Custom…");
        }

        [Fact]
        public void The_default_swatch_shows_the_themes_title_color()
        {
            string Swatch(string palette) => ShippedXaml.Load(Path.Combine("Pickets", "Themes", palette)).Descendants()
                .Single(e => (string?)e.Attribute(ShippedXaml.X + "Key") == "Fence.DefaultSwatch").Attribute("Color")!.Value;
            // STYLE-012 dark theme: the default title color #2B2B2B
            Assert.Equal("#2B2B2B", Swatch("Palette.Dark.xaml"));
            // STYLE-012 light theme: the default title color #E3E6EB
            Assert.Equal("#E3E6EB", Swatch("Palette.Light.xaml"));
            var item = Menu("ColorMenu").Elements(ShippedXaml.Wpf + "MenuItem").Single(m => (string?)m.Attribute("Header") == "Default");
            Assert.True((string?)item.Descendants(ShippedXaml.Wpf + "Rectangle").Single().Attribute("Fill") == "{DynamicResource Fence.DefaultSwatch}",
                        "STYLE-012 the Default item shows the theme's swatch");
        }

        [Fact]
        public void The_title_size_menu_offers_four_sizes()
        {
            // STYLE-030 Small 11, Normal 12, Large 14, Extra large 16
            Assert.Equal(new[] { ("Small", "11"), ("Normal", "12"), ("Large", "14"), ("Extra large", "16") },
                         ShippedXaml.Items(Menu("TitleSizeMenu")).Select(i => (i.Header, i.Tag!)));
        }

        [Fact]
        public void The_transparency_menu_offers_seven_levels_and_frosted_glass()
        {
            var items = ShippedXaml.Items(Menu("TransparencyMenu"));
            // STYLE-040 the levels and their values
            Assert.Equal(new[]
            {
                ("Opaque", "1.00"), ("Slight (90%)", "0.90"), ("Medium (75%)", "0.75"), ("High (60%)", "0.60"),
                ("Very High (40%)", "0.40"), ("Glass (20%)", "0.20"), ("Invisible (0%)", "0.00"),
            }, items.Where(i => i.Tag != null).Select(i => (i.Header, i.Tag!)));
            Assert.True(items.Any(i => i.Header == "Frosted glass" && i.Click == "Glass_Click"), "STYLE-041 Frosted glass is in the Transparency menu");
        }

        [Fact]
        public void The_background_menu_offers_fit_and_darken()
        {
            var bg = ShippedXaml.Items(Menu("BackgroundMenu"));
            Assert.True(bg.Any(i => i.Header == "Choose image or video…"), "STYLE-050 Choose image or video…");
            Assert.True(bg.Any(i => i.Header == "Remove background"), "STYLE-057 Remove background");
            Assert.True(bg.Any(i => i.Header == "Mute video sound"), "STYLE-058 Mute video sound");
            // STYLE-053 Fill (crop to cover), Fit (show all), Stretch
            Assert.Equal(new[] { ("Fill (crop to cover)", "Fill"), ("Fit (show all)", "Fit"), ("Stretch", "Stretch") },
                         ShippedXaml.Items(Menu("BgFitMenu")).Select(i => (i.Header, i.Tag!)));
            // STYLE-054 None 0, Light 0.20, Medium 0.35, Strong 0.55
            Assert.Equal(new[] { ("None", "0.00"), ("Light", "0.20"), ("Medium", "0.35"), ("Strong", "0.55") },
                         ShippedXaml.Items(Menu("BgDimMenu")).Select(i => (i.Header, i.Tag!)));
        }

        [Fact]
        public void The_icon_size_and_view_menus()
        {
            // STYLE-060 Small, Medium, Large
            Assert.Equal(new[] { ("Small", "Small"), ("Medium", "Medium"), ("Large", "Large") },
                         ShippedXaml.Items(Menu("IconSizeMenu")).Select(i => (i.Header, i.Tag!)));
            // STYLE-062 Icons or List
            Assert.Equal(new[] { ("Icons", "Icons"), ("List", "List") },
                         ShippedXaml.Items(Menu("ViewMenu")).Select(i => (i.Header, i.Tag!)));
            // STYLE-063 Left or Centered
            Assert.Equal(new[] { ("Left", "Left"), ("Centered", "Centered") },
                         ShippedXaml.Items(Menu("AlignmentMenu")).Select(i => (i.Header, i.Tag!)));
        }

        [Theory]
        [InlineData(@"C:\v\clip.mp4", true)]
        [InlineData(@"C:\v\CLIP.MOV", true)]
        [InlineData(@"C:\v\a.m4v", true)]
        [InlineData(@"C:\v\a.wmv", true)]
        [InlineData(@"C:\v\a.avi", true)]
        [InlineData(@"C:\v\a.mkv", true)]
        [InlineData(@"C:\v\a.WebM", true)]
        [InlineData(@"C:\p\beach.jpg", false)]
        [InlineData(@"C:\p\anim.gif", false)]
        [InlineData(@"C:\p\mp4", false)]
        public void Video_backgrounds_are_known_by_their_extension(string path, bool video)
        {
            var isVideo = typeof(FenceWindow).GetMethod("IsVideo", BindingFlags.NonPublic | BindingFlags.Static)!;
            Assert.True((bool)isVideo.Invoke(null, new object[] { path })! == video,
                        $"STYLE-051 {path} is {(video ? "" : "not ")}a video");
        }

        [Fact]
        public void A_background_file_is_judged_by_the_file_not_by_what_shows_now()
        {
            var dir = Path.Combine(Path.GetTempPath(), "Pickets.StyleSpec." + System.Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            try
            {
                var picture = Path.Combine(dir, "picture.png");
                var bmp = System.Windows.Media.Imaging.BitmapSource.Create(4, 4, 96, 96, System.Windows.Media.PixelFormats.Bgr32, null, new byte[4 * 4 * 4], 16);
                var enc = new System.Windows.Media.Imaging.PngBitmapEncoder();
                enc.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(bmp));
                using (var s = File.Create(picture)) enc.Save(s);
                var broken = Path.Combine(dir, "broken.png");
                File.WriteAllText(broken, "not a picture");
                var video = Path.Combine(dir, "clip.mp4");
                File.WriteAllText(video, "x");

                Assert.True(FenceWindow.CanShowAsBackground(picture), "STYLE-080 a picture that decodes can be shown");
                Assert.True(FenceWindow.CanShowAsBackground(video), "STYLE-080 a video is taken as it is");
                Assert.False(FenceWindow.CanShowAsBackground(broken), "STYLE-080 a picture that doesn't decode can't be shown");
                Assert.False(FenceWindow.CanShowAsBackground(Path.Combine(dir, "gone.jpg")), "STYLE-080 a file that is gone can't be shown");
            }
            finally { try { Directory.Delete(dir, recursive: true); } catch { /* the OS cleans temp */ } }
        }
    }
}
