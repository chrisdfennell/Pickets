using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Resources;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using Pickets.Services;
using Xunit;

namespace Pickets.Tests.Specs
{
    public class LocalizationTests
    {
        [Theory]
        [InlineData("{}", "en-US")]
        [InlineData("{\"Language\":null}", "en-US")]
        [InlineData("{\"Language\":\"missing\"}", "en-US")]
        [InlineData("{\"Language\":\"system\"}", "system")]
        [InlineData("{\"Language\":\"zh-Hans\"}", "zh-Hans")]
        public void Saved_settings_keep_only_available_languages(string options, string expected)
        {
            var config = JsonSerializer.Deserialize<AppConfig>("{\"Options\":" + options + "}")!;
            config.FillGaps();
            var saved = JsonSerializer.SerializeToElement(config.Options);
            Assert.True(saved.TryGetProperty("Language", out var language) && language.GetString() == expected,
                        "CFG-023 expected " + expected);
        }

        [Theory]
        [InlineData("zh-CN", "zh-Hans")]
        [InlineData("zh-SG", "zh-Hans")]
        [InlineData("zh-Hans", "zh-Hans")]
        [InlineData("en-US", "en-US")]
        [InlineData("", "en-US")]
        public void Font_fallback_uses_the_available_catalog(string requested, string expected)
        {
            // APP-124 resolve the display language without changing regional formats
            Assert.Equal(expected, Loc.CatalogFor(CultureInfo.GetCultureInfo(requested)).Name);
        }

        [Fact]
        public void Regional_Chinese_uses_the_Simplified_catalog_and_English_is_neutral()
        {
            var strings = new ResourceManager("Pickets.Resources.Strings", typeof(AppConfig).Assembly);
            // APP-121 the neutral catalog is US English
            Assert.Equal("Settings", strings.GetString("Nav_Settings", CultureInfo.InvariantCulture));
            // APP-121 APP-122 zh-CN inherits zh-Hans
            Assert.Equal("设置", strings.GetString("Nav_Settings", CultureInfo.GetCultureInfo("zh-CN")));
            // APP-122 the tray uses the same catalog
            Assert.Equal("打开 Pickets", strings.GetString("Tray_Restore", CultureInfo.GetCultureInfo("zh-Hans")));
        }

        [Fact]
        public void Each_catalog_is_discoverable_and_preserves_the_English_placeholders()
        {
            var folder = Path.Combine(CfgSpecKit.RepoRoot(), "Pickets", "Resources");
            var declared = Loc.Languages;
            // APP-120 the first translation ships with the app
            Assert.Contains("zh-Hans", declared);
            var files = Directory.GetFiles(folder, "Strings.*.resx").ToDictionary(f =>
                Path.GetFileNameWithoutExtension(f)["Strings.".Length..]);
            // APP-120 adding a catalog makes it available without editing a list
            Assert.Equal(new[] { "system", "en-US" }.Concat(files.Keys.Order(StringComparer.Ordinal)), declared);

            var english = Read(Path.Combine(folder, "Strings.resx"));
            foreach (var (culture, file) in files)
            {
                var entries = Read(file);
                Assert.True(entries.ContainsKey("Language_Name"), "APP-123 missing language name in " + file);
                Assert.True(Loc.LanguageName(culture) == entries["Language_Name"], "APP-120 menu name for " + culture);
                foreach (var (key, value) in entries)
                {
                    Assert.True(english.TryGetValue(key, out var source), $"APP-123 unknown key {key} in {file}");
                    Assert.True(Arguments(source!).SequenceEqual(Arguments(value)), $"APP-123 placeholders in {file} for {key}");
                }
            }

            static Dictionary<string, string> Read(string file)
            {
                var entries = new Dictionary<string, string>();
                foreach (var data in XDocument.Load(file).Root!.Elements("data"))
                {
                    var key = (string)data.Attribute("name")!;
                    var value = (string?)data.Element("value");
                    Assert.False(string.IsNullOrWhiteSpace(value), $"APP-123 empty {key} in {file}");
                    Assert.True(entries.TryAdd(key, value), $"APP-123 duplicate {key} in {file}");
                }
                return entries;
            }

            static int[] Arguments(string text)
            {
                CompositeFormat.Parse(text);
                // Skip escaped braces in pairs. "{{{0}}}" still has one argument.
                return Regex.Matches(text.Replace("{{", ""), @"\{(\d+)").Select(m => int.Parse(m.Groups[1].Value)).Order().ToArray();
            }
        }
    }
}
