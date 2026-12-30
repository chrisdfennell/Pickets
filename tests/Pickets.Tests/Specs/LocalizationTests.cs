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
        private static readonly string[] Bundled = ["cs", "da", "de", "es", "es-419", "fi", "fr", "fr-CA", "hu", "id",
            "it", "ja", "ko", "nb", "nl", "pl", "pt", "pt-BR", "ro", "ru", "sv", "tr", "uk", "vi", "zh-Hans", "zh-Hant"];

        [Fact]
        public void Translated_dates_follow_the_regional_settings()
        {
            var when = new DateTime(2026, 3, 9, 15, 5, 0);
            foreach (var region in new[] { "de-DE", "en-US", "ja-JP" }.Select(CultureInfo.GetCultureInfo))
                foreach (var language in Bundled.Where(c => c != "zh-Hans").Select(CultureInfo.GetCultureInfo))
                    foreach (var (key, args) in new (string, object[])[]
                    {
                        ("Preview_Modified", ["PNG", "1 KB", when, "C:"]),
                        ("Preview_FolderModified", [when, "C:"]),
                        ("Layout_Details", [when, "2"]),
                    })
                        Assert.True(string.Format(region, Loc.Get(key, language), args).Contains(when.ToString("g", region)),
                                    $"APP-133 {language} {key} in {region}");
            // APP-133 English keeps its own format
            Assert.Equal("Mar 9, 2026 3:05 PM · 2",
                         string.Format(CultureInfo.InvariantCulture, Loc.Get("Layout_Details", CultureInfo.InvariantCulture), when, "2"));
        }

        [Theory]
        [InlineData("StartupSilent_Label", "Start silently", "自启动时静默启动", "APP-125")]
        [InlineData("Settings_Layouts", "Layouts", "布局", "APP-125")]
        [InlineData("Settings_Organizing", "Organizing", "整理", "APP-125")]
        [InlineData("Hub_RolledUp", "Rolled up", "已折叠", "APP-125")]
        [InlineData("Tray_Exit", "Exit", "退出", "APP-125")]
        [InlineData("Desktop_Label", "Desktop", "桌面", "DESK-042")]
        [InlineData("Import_Apps", "Apps", "应用", "ORG-069")]
        [InlineData("Import_Documents", "Documents", "文档", "ORG-069")]
        [InlineData("Import_System", "System", "系统", "ORG-069")]
        [InlineData("Welcome_Title", "Welcome to Pickets", "欢迎使用 Pickets", "APP-126")]
        [InlineData("Keyboard_Title", "Keyboard shortcuts", "键盘快捷键", "APP-126")]
        [InlineData("Preview_Title", "Quick Look", "快速查看", "APP-126")]
        [InlineData("Fence_Rename", "Rename Fence", "重命名分区", "APP-127")]
        [InlineData("Fence_RolledUp", "Rolled up, {0}", "已折叠，{0}", "APP-127")]
        [InlineData("Monitor_Battery", "Battery", "电池", "APP-128")]
        [InlineData("Monitor_Graph", "Graph", "折线图", "APP-128")]
        [InlineData("Monitor_ShowGraph", "Show graph", "显示折线图", "APP-128")]
        [InlineData("Updates_Install", "Installing closes Pickets, updates it, and starts it again. Your fences are kept.",
                    "安装时会关闭 Pickets，完成更新后自动重启。现有分区会保留。", "APP-126")]
        public void Both_catalogs_ship_the_expected_caption(string key, string english, string chinese, string requirement)
        {
            Assert.True(Loc.Get(key, CultureInfo.InvariantCulture) == english, requirement + " English " + key);
            Assert.True(Loc.Get(key, CultureInfo.GetCultureInfo("zh-CN")) == chinese, requirement + " Chinese " + key);
        }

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
        [InlineData("zh-TW", "zh-Hant")]
        [InlineData("nb-NO", "nb")]
        [InlineData("fr-FR", "fr")]
        [InlineData("fr-CA", "fr-CA")]
        [InlineData("pt-PT", "pt")]
        [InlineData("es", "es")]
        [InlineData("es-ES", "es")]
        [InlineData("es-MX", "es-419")] // APP-132
        [InlineData("es-US", "es-419")] // APP-132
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
            // APP-130 every promised translation is there
            Assert.Empty(Bundled.Except(declared));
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
                if (Bundled.Contains(culture))
                {
                    var missing = english.Keys.Except(entries.Keys).ToList();
                    Assert.True(missing.Count == 0, $"APP-131 {culture} lacks {string.Join(", ", missing)}");
                }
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
