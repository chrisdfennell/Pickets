using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using Pickets.Services;
using Xunit;

namespace Pickets.Tests.Specs
{
    /// <summary>
    /// Reads .github/workflows/build.yml as text: its jobs ("  name:" under "jobs:") and their steps
    /// ("      - " items), so steps added later don't disturb these checks.
    /// </summary>
    internal static class RelSpecWorkflow
    {
        public static string Text => CfgSpecKit.ReadRepoFile(@".github\workflows\build.yml").Replace("\r\n", "\n");

        public static string Header => Text.Substring(0, Text.IndexOf("\njobs:", StringComparison.Ordinal));

        public static string Job(string id)
        {
            var text = Text;
            var start = Regex.Match(text, $"^  {Regex.Escape(id)}:\\s*$", RegexOptions.Multiline);
            Assert.True(start.Success, "no job " + id);
            var next = Regex.Match(text.Substring(start.Index + start.Length), "^  [A-Za-z][\\w-]*:\\s*$", RegexOptions.Multiline);
            return next.Success ? text.Substring(start.Index, start.Length + next.Index) : text.Substring(start.Index);
        }

        /// <summary>The steps of a job, in order: (name or uses, the step's text).</summary>
        public static List<(string Name, string Text)> Steps(string job)
        {
            var text = Job(job);
            var at = text.IndexOf("\n    steps:\n", StringComparison.Ordinal);
            Assert.True(at >= 0, job + " has no steps");
            // Comment lines between steps would otherwise stick to the step above them.
            var body = Regex.Replace(text.Substring(at + "\n    steps:\n".Length), "^[ \\t]*#.*\\n", "", RegexOptions.Multiline);
            var parts = Regex.Split(body, "^      - ", RegexOptions.Multiline).Skip(1);
            return parts.Select(p =>
            {
                var name = Regex.Match(p, "^(?:name|uses): *(.+)$", RegexOptions.Multiline).Groups[1].Value.Trim();
                return (name, "- " + p);
            }).ToList();
        }

        public static (int Index, string Text) Step(string job, string namePrefix)
        {
            var steps = Steps(job);
            int i = steps.FindIndex(s => s.Name.StartsWith(namePrefix, StringComparison.Ordinal));
            Assert.True(i >= 0, $"no step '{namePrefix}' in {job}");
            return (i, steps[i].Text);
        }

        /// <summary>A folded (&gt;) run: its words joined by single spaces.</summary>
        public static string Command(string stepText)
        {
            var run = stepText.Substring(stepText.IndexOf("run:", StringComparison.Ordinal) + 4);
            return Regex.Replace(run.Replace(">", " ", StringComparison.Ordinal), "\\s+", " ").Trim();
        }
    }

    public class ReleaseSpecTests
    {
        // ----- When CI runs -----

        [Fact]
        public void CI_runs_on_master_v_tags_pull_requests_and_by_hand()
        {
            var on = RelSpecWorkflow.Header.Substring(RelSpecWorkflow.Header.IndexOf("\non:", StringComparison.Ordinal));
            Assert.Matches(@"\n  push:\n    branches: \[ master \]\n    tags: \[ 'v\*' \]", on); // REL-001 pushes to master and v* tags
            Assert.Contains("\n  pull_request:", on); // REL-001 pull requests
            Assert.Contains("\n  workflow_dispatch:", on); // REL-001 by hand
        }

        [Fact]
        public void It_builds_x64_and_arm64_on_windows_with_dotnet_8_independently()
        {
            var build = RelSpecWorkflow.Job("build");
            Assert.Contains("    runs-on: windows-latest\n", build); // REL-002 on Windows
            Assert.Contains("        arch: [ x64, arm64 ]\n", build); // REL-002 x64 and arm64
            Assert.Contains("      fail-fast: false\n", build); // REL-002 one failing doesn't cancel the other
            Assert.Contains("dotnet-version: '8.0.x'", RelSpecWorkflow.Step("build", "actions/setup-dotnet").Text); // REL-002 .NET 8
        }

        // ----- Tests first -----

        [Fact]
        public void The_tests_run_once_before_anything_is_published()
        {
            var unit = RelSpecWorkflow.Step("build", "Test");
            var ui = RelSpecWorkflow.Step("build", "UI tests");
            Assert.Equal("dotnet test tests/Pickets.Tests -c Release", RelSpecWorkflow.Command(unit.Text)); // REL-010 the unit tests
            Assert.Equal("dotnet test tests/Pickets.UiTests -c Release", RelSpecWorkflow.Command(ui.Text)); // REL-010 the UI tests
            Assert.Contains("if: matrix.arch == 'x64'", unit.Text); // REL-010 once per run, in the x64 build
            Assert.Contains("if: matrix.arch == 'x64'", ui.Text); // REL-010
            Assert.DoesNotContain("continue-on-error", unit.Text + ui.Text); // REL-010 a failing test fails the build

            foreach (var later in new[] { "Publish app", "Publish portable", "Sign app", "Build MSI for everyone", "Build MSI just for me", "Stage artifacts", "Upload artifacts" })
                Assert.True(RelSpecWorkflow.Step("build", later).Index > Math.Max(unit.Index, ui.Index), "REL-010 the tests run before: " + later);
            Assert.Contains("    needs: build\n", RelSpecWorkflow.Job("release")); // REL-010 the release only after every build succeeded
        }

        [Fact]
        public void The_version_comes_from_the_tag_or_is_1_0_0_0()
        {
            var ver = RelSpecWorkflow.Step("build", "Compute version").Text;
            Assert.Contains("$v = '1.0.0.0'", ver); // REL-011 1.0.0.0 without a tag
            Assert.Contains("if ('${{ github.ref }}' -like 'refs/tags/v*') { $v = '${{ github.ref_name }}'.TrimStart('v') }", ver); // REL-011 the tag without its v
            Assert.Contains("\"version=$v\" >> $env:GITHUB_OUTPUT", ver); // REL-011

            foreach (var step in new[] { "Publish app", "Publish portable" })
                Assert.Contains("-p:Version=${{ steps.ver.outputs.version }}", RelSpecWorkflow.Command(RelSpecWorkflow.Step("build", step).Text)); // REL-011 both app builds
            foreach (var step in new[] { "Build MSI for everyone", "Build MSI just for me" })
                Assert.Contains("-p:ProductVersion=${{ steps.ver.outputs.version }}", RelSpecWorkflow.Command(RelSpecWorkflow.Step("build", step).Text)); // REL-011 both installers
        }

        [Fact]
        public void Local_builds_use_the_csproj_version_without_a_commit_hash()
        {
            var csproj = XDocument.Parse(CfgSpecKit.ReadRepoFile(@"Pickets\Pickets.csproj"));
            var version = csproj.Descendants("Version").Single().Value;
            Assert.Equal("false", csproj.Descendants("IncludeSourceRevisionInInformationalVersion").Single().Value); // REL-012 no commit hash
            var info = typeof(UpdateService).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()!.InformationalVersion;
            Assert.Equal(version, info); // REL-012 the build uses <Version>, shown without a hash
            Assert.Equal(version, UpdateService.CurrentVersion.ToString(3)); // REL-012 About shows x.y.z
            Assert.Contains("Bump `<Version>` in `Pickets/Pickets.csproj`", CfgSpecKit.ReadRepoFile(@"docs\RELEASING.md")); // REL-012
        }

        // ----- What a release contains -----

        [Fact]
        public void The_installed_app_is_self_contained_and_the_portable_one_is_a_single_file()
        {
            var app = RelSpecWorkflow.Command(RelSpecWorkflow.Step("build", "Publish app").Text);
            // REL-020 self-contained, per architecture, separate files
            Assert.StartsWith("dotnet publish Pickets/Pickets.csproj -c Release -r win-${{ matrix.arch }} --self-contained true -p:PublishSingleFile=false", app);
            Assert.Contains(@"-o ${{ github.workspace }}\publish\${{ matrix.arch }}", app); // REL-020

            var portable = RelSpecWorkflow.Command(RelSpecWorkflow.Step("build", "Publish portable").Text);
            // REL-021 one self-contained file, natives unpacked at start, compressed, no debug files
            foreach (var arg in new[] { "-r win-${{ matrix.arch }}", "--self-contained true", "-p:PublishSingleFile=true",
                                        "-p:IncludeNativeLibrariesForSelfExtract=true", "-p:EnableCompressionInSingleFile=true", "-p:DebugType=none" })
                Assert.Contains(arg, portable);
        }

        [Fact]
        public void Each_architecture_produces_exactly_two_msis_and_a_portable_exe()
        {
            var stage = RelSpecWorkflow.Step("build", "Stage artifacts").Text;
            // REL-022 the two installers by name, a missing one fails the build
            Assert.Contains("foreach ($name in 'Pickets-${{ matrix.arch }}.msi', 'Pickets-${{ matrix.arch }}-user.msi')", stage);
            Assert.Contains("if (-not $msi) { throw \"No $name produced.\" }", stage); // REL-022
            Assert.Contains("Copy-Item $msi.FullName \"out\\$name\" -Force", stage); // REL-022
            Assert.Contains("Copy-Item \"portable\\${{ matrix.arch }}\\Pickets.exe\" \"out\\Pickets-${{ matrix.arch }}-portable.exe\" -Force", stage); // REL-022
            // REL-022 exactly three files: the two installers of the loop and the portable exe
            Assert.Equal(2, Regex.Matches(stage, "Copy-Item [^\\n]*\"out\\\\").Count);

            var upload = RelSpecWorkflow.Step("build", "Upload artifacts").Text;
            Assert.Contains("name: Pickets-${{ matrix.arch }}", upload); // REL-022 the artifact Pickets-<arch>
            Assert.Contains("path: out/*", upload); // REL-022
            Assert.Contains("if-no-files-found: error", upload); // REL-022

            Assert.Contains("-p:PerUser=true", RelSpecWorkflow.Command(RelSpecWorkflow.Step("build", "Build MSI just for me").Text)); // REL-022
            Assert.DoesNotContain("PerUser", RelSpecWorkflow.Command(RelSpecWorkflow.Step("build", "Build MSI for everyone").Text)); // REL-022
        }

        [Fact]
        public void The_installer_names_match_what_the_updater_looks_for()
        {
            var proj = XDocument.Parse(CfgSpecKit.ReadRepoFile(@"Pickets.Installer\Pickets.Installer.wixproj"));
            var names = proj.Descendants("OutputName").ToDictionary(e => ((string)e.Attribute("Condition")!).Contains("!=") ? "everyone" : "user", e => e.Value);
            Assert.Equal("Pickets-$(Platform)", names["everyone"]); // REL-023
            Assert.Equal("Pickets-$(Platform)-user", names["user"]); // REL-023 with PerUser=true
            foreach (var arch in new[] { "x64", "arm64" })
            {
                Assert.Equal(names["everyone"].Replace("$(Platform)", arch) + ".msi", UpdateService.MsiAssetName(InstallKind.AllUsers, arch)); // REL-023 UPD-031
                Assert.Equal(names["user"].Replace("$(Platform)", arch) + ".msi", UpdateService.MsiAssetName(InstallKind.JustMe, arch)); // REL-023 UPD-031
            }
        }

        // ----- Signing -----

        [Fact]
        public void The_exes_dll_and_both_msis_are_signed_with_the_repository_secrets()
        {
            var build = RelSpecWorkflow.Job("build");
            Assert.Contains("CODESIGN_PFX_BASE64: ${{ secrets.CODESIGN_PFX_BASE64 }}", build); // REL-030
            Assert.Contains("CODESIGN_PFX_PASSWORD: ${{ secrets.CODESIGN_PFX_PASSWORD }}", build); // REL-030
            var sign = RelSpecWorkflow.Command(RelSpecWorkflow.Step("build", "Sign app").Text);
            // REL-030 Pickets.exe and Pickets.dll of the installed app and the portable exe
            Assert.Contains(@"./.github/scripts/sign.ps1 -Files publish\${{ matrix.arch }}\Pickets.exe,publish\${{ matrix.arch }}\Pickets.dll,portable\${{ matrix.arch }}\Pickets.exe", sign);
            Assert.True(RelSpecWorkflow.Step("build", "Sign app").Index < RelSpecWorkflow.Step("build", "Build MSI for everyone").Index,
                        "REL-030 the app is signed before it goes into the installers");
            Assert.Contains("./.github/scripts/sign.ps1 -Files \"out\\$name\"", RelSpecWorkflow.Step("build", "Stage artifacts").Text); // REL-030 both MSIs
        }

        [Fact]
        public void Without_a_certificate_signing_is_skipped_and_with_one_every_file_is_signed()
        {
            var ps = CfgSpecKit.ReadRepoFile(@".github\scripts\sign.ps1").Replace("\r\n", "\n");
            // REL-031 without the secret: a message and success
            Assert.Matches(@"if \(-not \$env:CODESIGN_PFX_BASE64\) \{\n\s*Write-Host 'No code-signing certificate configured \(CODESIGN_PFX_BASE64\); leaving files unsigned\.'\n\s*exit 0\n\s*\}", ps);
            Assert.Contains("$ErrorActionPreference = 'Stop'", ps); // REL-031 a failure stops the build
            // REL-031 SHA-256, a DigiCert timestamp and the name Pickets, for every file
            Assert.Contains("sign /f $pfx /p $env:CODESIGN_PFX_PASSWORD `\n            /fd SHA256 /tr http://timestamp.digicert.com /td SHA256 /d Pickets $file", ps);
            Assert.Contains("foreach ($file in $Files)", ps); // REL-031
            Assert.Contains("if ($LASTEXITCODE -ne 0) { throw \"signtool failed for $file\" }", ps); // REL-031
            Assert.Matches(@"finally \{\n\s*Remove-Item \$pfx", ps); // REL-031 the certificate file is deleted afterwards
        }

        // ----- Publishing -----

        [Fact]
        public void A_release_is_published_only_for_v_tags_with_every_file()
        {
            var release = RelSpecWorkflow.Job("release");
            Assert.Contains("    if: startsWith(github.ref, 'refs/tags/v')\n", release); // REL-040 only for v tags
            Assert.Contains("    needs: build\n", release); // REL-040 after both architectures built
            Assert.Contains("path: artifacts", RelSpecWorkflow.Step("release", "actions/download-artifact").Text); // REL-040 every artifact
            var publish = RelSpecWorkflow.Step("release", "Publish GitHub Release").Text;
            Assert.Contains("uses: softprops/action-gh-release", publish); // REL-040
            Assert.Contains("files: artifacts/**/*", publish); // REL-040 every file both builds produced
            Assert.Contains("generate_release_notes: true", publish); // REL-040
            Assert.Contains("\n  contents: write", RelSpecWorkflow.Header); // REL-040 CI may write releases
        }

        [Fact]
        public void Winget_gets_the_tags_version_with_the_for_everyone_msis_only_with_a_token()
        {
            var winget = RelSpecWorkflow.Job("winget");
            Assert.Contains("    needs: release\n", winget); // REL-041 after the release
            Assert.Contains("    if: startsWith(github.ref, 'refs/tags/v')\n", winget); // REL-041
            Assert.Contains("    runs-on: windows-latest\n", winget); // REL-041 on Windows
            Assert.Contains("WINGET_TOKEN: ${{ secrets.WINGET_TOKEN }}", winget); // REL-041

            // REL-041 without the token only the skip message runs; every other step needs the token
            var steps = RelSpecWorkflow.Steps("winget");
            var skip = RelSpecWorkflow.Step("winget", "Skip");
            Assert.Contains("if: env.WINGET_TOKEN == ''", skip.Text); // REL-041 skipped without the token
            foreach (var step in steps.Where((_, i) => i != skip.Index))
                Assert.True(step.Text.Contains("if: env.WINGET_TOKEN != ''"), "REL-041 only runs with the token: " + step.Name);

            // REL-041 Microsoft's wingetcreate, not the winget-releaser action
            Assert.DoesNotContain("winget-releaser", winget);
            var submit = RelSpecWorkflow.Step("winget", "Submit to winget").Text;
            Assert.Contains("shell: pwsh", submit); // REL-041

            // REL-041 one pinned release of wingetcreate, its SHA-256 checked before it runs
            var download = Regex.Match(submit, @"'https://github\.com/microsoft/winget-create/releases/download/v\d+(?:\.\d+)+/wingetcreate\.exe'");
            Assert.True(download.Success, "REL-041 wingetcreate comes from one pinned release: " + submit);
            var hash = Regex.Match(submit, @"if \(\$sha -ne '[0-9A-F]{64}'\) \{ throw");
            Assert.True(hash.Success, "REL-041 the download's SHA-256 is checked: " + submit);
            var run = Regex.Match(submit, @"& \$exe update (?<args>[^\n]*)");
            Assert.True(run.Success && download.Index < hash.Index && hash.Index < run.Index, "REL-041 download, check, then run: " + submit);

            // REL-041 the tag's version without the v, from the tag's release
            Assert.Contains("$version = '${{ github.ref_name }}'.TrimStart('v')", submit);
            Assert.Contains("$base = 'https://github.com/${{ github.repository }}/releases/download/${{ github.ref_name }}'", submit); // REL-041
            var args = run.Groups["args"].Value;
            Assert.StartsWith("chrisdfennell.Pickets --version $version --urls ", args); // REL-041 the package and the version
            Assert.EndsWith(" --submit", args); // REL-041 submitted

            // REL-041 exactly the two for-everyone MSIs (the names the updater uses, REL-023), each with its architecture
            var urls = Regex.Matches(args, "\"([^\"]*)\"").Select(m => m.Groups[1].Value).ToList();
            var expected = new[] { "x64", "arm64" }.Select(a => $"$base/{UpdateService.MsiAssetName(InstallKind.AllUsers, a)}|{a}").ToList();
            Assert.True(urls.SequenceEqual(expected), "REL-041 winget gets Pickets-x64.msi and Pickets-arm64.msi only: " + args);
            Assert.True(run.Index < submit.IndexOf("if ($LASTEXITCODE -ne 0) { throw", StringComparison.Ordinal),
                        "REL-041 a failed submission fails the job");

            // REL-041 the token reaches wingetcreate only through the environment, never on the command line
            Assert.Contains("WINGET_CREATE_GITHUB_TOKEN: ${{ secrets.WINGET_TOKEN }}", submit);
            var script = submit.Substring(submit.IndexOf("run: |", StringComparison.Ordinal));
            Assert.True(!script.Contains("TOKEN") && !Regex.IsMatch(args, @"(^|\s)(--token|-t)\s"), "REL-041 no token in the script or on the command line");
            foreach (Match use in Regex.Matches(winget, @"^.*secrets\.WINGET_TOKEN.*$", RegexOptions.Multiline))
                Assert.True(Regex.IsMatch(use.Value, @"^\s+[A-Z_]+: \$\{\{ secrets\.WINGET_TOKEN \}\}$"), "REL-041 the secret only goes into environment variables: " + use.Value);
        }

        [Fact]
        public void Releasing_says_which_scopes_the_winget_token_needs()
        {
            var doc = CfgSpecKit.ReadRepoFile(@"docs\RELEASING.md").Replace("\r\n", "\n");
            var at = doc.IndexOf("## winget", StringComparison.Ordinal);
            Assert.True(at >= 0, "REL-043 docs/RELEASING.md has a winget section");
            var winget = Regex.Replace(doc.Substring(at), @"\s+", " ");
            // REL-043 a classic token with public_repo and workflow, as the WINGET_TOKEN secret
            Assert.Contains("classic personal access token with the `public_repo` and `workflow` scopes", winget);
            Assert.Contains("`WINGET_TOKEN`", winget); // REL-043
            // REL-043 why: the fork sync is refused without workflow
            Assert.Contains("without `workflow` scope", winget);
            Assert.DoesNotContain("winget-releaser", winget); // REL-043 the doc describes the job as it is
        }

        // ---- The website (site/index.html) and README's Install section ----

        private static string SiteHtml => CfgSpecKit.ReadRepoFile(@"site\index.html").Replace("\r\n", "\n");

        /// <summary>What a reader sees: tags removed, entities decoded, whitespace collapsed.</summary>
        private static string Visible(string html) =>
            Regex.Replace(System.Net.WebUtility.HtmlDecode(Regex.Replace(html, "<[^>]+>", "")), @"\s+", " ").Trim();

        private static string SiteDownload()
        {
            var html = SiteHtml;
            int at = html.IndexOf("<section id=\"download\">", StringComparison.Ordinal);
            Assert.True(at >= 0, "REL-061 the website has a Download section");
            return html.Substring(at, html.IndexOf("</section>", at, StringComparison.Ordinal) - at);
        }

        private static string ReadmeInstall()
        {
            var readme = CfgSpecKit.ReadRepoFile("README.md").Replace("\r\n", "\n");
            int at = readme.IndexOf("## 📦 Install", StringComparison.Ordinal);
            Assert.True(at >= 0, "REL-061 README has an Install section");
            int end = readme.IndexOf("\n---", at, StringComparison.Ordinal);
            return readme.Substring(at, (end < 0 ? readme.Length : end) - at);
        }

        private static string WingetId()
        {
            var run = Regex.Match(RelSpecWorkflow.Step("winget", "Submit to winget").Text, @"& \$exe update (\S+) ");
            Assert.True(run.Success, "REL-062 the winget job names its package");
            return run.Groups[1].Value;
        }

        [Fact]
        public void The_website_is_published_to_github_pages_when_its_sources_change()
        {
            var pages = CfgSpecKit.ReadRepoFile(@".github\workflows\pages.yml").Replace("\r\n", "\n");
            var on = pages.Substring(0, pages.IndexOf("\npermissions:", StringComparison.Ordinal));
            Assert.Contains("branches: [ master ]", on); // REL-060 pushes to master
            var paths = Regex.Match(on, @"paths: \[(?<list>[^\]]*)\]");
            Assert.True(paths.Success, "REL-060 only pushes that change the site's sources");
            var list = Regex.Matches(paths.Groups["list"].Value, "'([^']*)'").Select(m => m.Groups[1].Value).ToList();
            var expected = new[] { "site/**", "Pickets/Docs/**", "Pickets/Assets/open-fence.png", "tools/download-stats.ps1", ".github/workflows/pages.yml" };
            Assert.True(expected.All(list.Contains), "REL-060 site/, Pickets/Docs/, the icon, the counting script and the workflow: " + string.Join(", ", list));
            Assert.Contains("workflow_dispatch", on); // REL-060 and by hand
            Assert.Contains("uses: actions/upload-pages-artifact", pages); // REL-060 to GitHub Pages
            Assert.Contains("path: site\n", pages); // REL-060 the site/ folder
            Assert.Contains("uses: actions/deploy-pages", pages); // REL-060
            Assert.Contains("https://chrisdfennell.github.io/Pickets/", pages); // REL-060 the address
        }

        [Fact]
        public void The_website_and_readme_name_every_file_a_release_ships()
        {
            var files = new[] { "x64", "arm64" }
                .SelectMany(a => new[] { UpdateService.MsiAssetName(InstallKind.JustMe, a), UpdateService.MsiAssetName(InstallKind.AllUsers, a), $"Pickets-{a}-portable.exe" })
                .ToList();
            Assert.Equal(6, files.Count);
            var site = Visible(SiteDownload());
            var readme = ReadmeInstall();
            foreach (var file in files)
            {
                Assert.True(site.Contains(file), "REL-061 the website's Download section names " + file);
                Assert.True(readme.Contains(file), "REL-061 README's Install section names " + file);
            }
        }

        [Fact]
        public void The_website_and_readme_offer_winget_as_it_is()
        {
            var id = WingetId();
            Assert.Equal("chrisdfennell.Pickets", id); // REL-062 the package the winget job submits

            // The site: the Download step that holds the command; README: its winget item.
            var download = SiteDownload();
            var steps = Regex.Matches(download, "<div class=\"step\">(.*?)</div>", RegexOptions.Singleline).Select(m => Visible(m.Groups[1].Value));
            var site = steps.FirstOrDefault(s => s.Contains("winget install")) ?? "";
            var readme = ReadmeInstall().Split('\n').FirstOrDefault(l => l.Contains("winget install")) ?? "";

            foreach (var (where, text) in new[] { ("website", site), ("README", readme) })
            {
                Assert.True(text.Contains($"winget install {id}"), $"REL-062 the {where} gives winget install {id}: {text}");
                Assert.True(text.Contains($"winget upgrade {id}"), $"REL-062 the {where} says winget upgrade {id} updates it: {text}");
                Assert.True(text.Contains("everyone") && text.Contains("admin"), $"REL-062 the {where} says it installs for everyone, with an admin prompt: {text}");
                Assert.True(!Regex.IsMatch(text, @"approv|submitted", RegexOptions.IgnoreCase), $"REL-062 the {where} doesn't say it waits for approval: {text}");
            }
        }

        [Fact]
        public void The_website_names_the_apps_default_shortcuts_and_undo_limit()
        {
            var site = Visible(SiteHtml);
            var defaults = new Pickets.AppOptions();
            foreach (var (name, keys) in new[] { ("search", defaults.SearchHotkey), ("hide or show all", defaults.ToggleFencesHotkey),
                                                 ("fences in front", defaults.FrontHotkey), ("next profile", defaults.ProfileHotkey) })
                Assert.True(site.Contains(keys), $"REL-063 the website names the {name} shortcut {keys}");
            Assert.True(site.Contains($"up to {UndoHistory.Limit} steps"), $"REL-063 the website says undo keeps up to {UndoHistory.Limit} steps");
        }

        // ---- Download counts (tools/download-stats.ps1, run by pages.yml) ----

        private const string StatsPage =
            "<html><body>\n<section id=\"download\">\n<h2>Download</h2>\n<!-- downloads:start -->\n<p>old</p>\n<!-- downloads:end -->\n<p>after</p>\n</section>\n</body></html>\n";

        private static string Release(string tag, string? published, bool draft = false, params int[] counts) =>
            "{\"tag_name\":\"" + tag + "\",\"draft\":" + (draft ? "true" : "false") + ",\"published_at\":" +
            (published == null ? "null" : "\"" + published + "\"") + ",\"assets\":[" +
            string.Join(",", counts.Select((c, i) => "{\"name\":\"f" + i + "\",\"download_count\":" + c + "}")) + "]}";

        /// <summary>Runs the real script on a releases file and a page in a temp folder (offline: files only).</summary>
        private static (int Exit, string Page, string Output) RunDownloadStats(string releasesJson, string page = StatsPage,
                                                                               string now = "2026-12-04T10:00:00Z")
        {
            var dir = CfgSpecKit.TempDir();
            try
            {
                var json = Path.Combine(dir, "releases.json");
                var html = Path.Combine(dir, "index.html");
                File.WriteAllText(json, releasesJson);
                File.WriteAllText(html, page);
                var psi = new ProcessStartInfo("pwsh")
                {
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    UseShellExecute = false,
                    CreateNoWindow = true,
                };
                foreach (var arg in new[] { "-NoProfile", "-NonInteractive", "-File", Path.Combine(CfgSpecKit.RepoRoot(), "tools", "download-stats.ps1"),
                                            "-Releases", json, "-Html", html, "-Now", now })
                    psi.ArgumentList.Add(arg);
                using var p = Process.Start(psi)!;
                var output = p.StandardOutput.ReadToEndAsync();
                var errors = p.StandardError.ReadToEndAsync();
                Assert.True(p.WaitForExit(60_000), "download-stats.ps1 finishes");
                return (p.ExitCode, File.ReadAllText(html), output.Result + errors.Result);
            }
            finally { CfgSpecKit.Delete(dir); }
        }

        private static string Block(string page)
        {
            var m = Regex.Match(page, "<!-- downloads:start -->(.*?)<!-- downloads:end -->", RegexOptions.Singleline);
            Assert.True(m.Success, "REL-064 the counts sit between the markers");
            return m.Groups[1].Value;
        }

        // Two --slurp pages: a draft, two releases on Dec 3 and an old one without files.
        private static readonly string StatsReleases =
            "[[" + Release("v1.18.1", "2026-12-03T23:08:04Z", false, 50, 37) + "," + Release("v9.9.9", null, true, 999) + "," +
            Release("v1.18.0", "2026-12-03T21:31:23Z", false, 29) + "],[" + Release("v1.0.0", "2026-08-01T12:00:00Z", false, 1000, 539) + "," +
            Release("v0.9", "2026-07-01T00:00:00Z") + "]]";

        [Fact]
        public void Publishing_writes_the_total_downloads_into_the_page()
        {
            var run = RunDownloadStats(StatsReleases);
            Assert.True(run.Exit == 0, "REL-064 the script succeeds: " + run.Output);
            var block = Visible(Block(run.Page));
            // REL-064 every non-draft release's files: 87 + 29 + 1,539 + 0 (the draft's 999 left out)
            Assert.Contains("1,655 downloads in total", block);
            Assert.DoesNotContain("v9.9.9", block); // REL-064 drafts aren't counted or listed
            Assert.Contains("<p>after</p>", run.Page); // REL-064 only the block changes
            Assert.DoesNotContain("<p>old</p>", run.Page); // REL-064 the block is replaced

            var one = RunDownloadStats("[" + Release("v1.0", "2026-07-01T00:00:00Z", false, 1) + "]");
            Assert.True(Visible(Block(one.Page)).Contains("1 download in total"), "REL-064 one download in the singular: " + one.Page);
        }

        [Fact]
        public void Publishing_writes_downloads_per_version_newest_first()
        {
            var run = RunDownloadStats(StatsReleases);
            Assert.True(run.Exit == 0, "REL-065 the script succeeds: " + run.Output);
            var block = Block(run.Page);
            var details = Regex.Match(block, "<details>(.*?)</details>", RegexOptions.Singleline);
            Assert.True(details.Success && !Regex.IsMatch(block, @"<details[^>]*\bopen\b"), "REL-065 the table is collapsed until clicked");
            Assert.Contains("Downloads per version", Visible(Regex.Match(details.Value, "<summary>(.*?)</summary>", RegexOptions.Singleline).Value)); // REL-065

            var rows = Regex.Matches(details.Value, "<tr>(.*?)</tr>", RegexOptions.Singleline)
                .Select(m => Regex.Matches(m.Groups[1].Value, "<t[dh][^>]*>(.*?)</t[dh]>", RegexOptions.Singleline).Select(c => Visible(c.Groups[1].Value)).ToArray())
                .Where(cells => cells.Length == 3 && cells[0] != "Version").Select(cells => string.Join(" | ", cells)).ToList();
            var expected = new[] { "v1.18.1 | Dec 3, 2026 | 87", "v1.18.0 | Dec 3, 2026 | 29", "v1.0.0 | Aug 1, 2026 | 1,539", "v0.9 | Jul 1, 2026 | 0" };
            Assert.True(rows.SequenceEqual(expected), "REL-065 tag, day, downloads, newest first, 0 without files: " + string.Join("; ", rows));

            // REL-065 a plain array (one page) reads the same, and tags are HTML-encoded
            var plain = RunDownloadStats("[" + Release("v<b>2", "2026-12-01T00:00:00Z", false, 3) + "]");
            Assert.True(plain.Exit == 0, "REL-065 a plain array is read: " + plain.Output);
            Assert.True(Block(plain.Page).Contains("v&lt;b&gt;2") && !Block(plain.Page).Contains("v<b>2"), "REL-065 tags are HTML-encoded: " + plain.Page);
        }

        [Fact]
        public void The_counts_say_when_and_what_and_load_nothing()
        {
            var run = RunDownloadStats(StatsReleases, now: "2026-12-04T23:30:00Z");
            Assert.True(run.Exit == 0, "REL-066 the script succeeds: " + run.Output);
            var raw = Block(run.Page);
            var block = Visible(raw);
            Assert.Contains("Counted on Dec 4, 2026 at 23:30 UTC", block); // REL-066 when: day and time, in UTC
            // REL-066 what the counts are and include
            Assert.Contains("GitHub's counts of release downloads, which include updates Pickets installs itself and installs through winget", block);
            Assert.True(!Regex.IsMatch(raw, @"<script|\ssrc=|https?://|<link|<img", RegexOptions.IgnoreCase), "REL-066 the block loads nothing: " + raw);
        }

        [Fact]
        public void The_counts_refresh_hourly_and_a_failure_publishes_nothing()
        {
            var pages = CfgSpecKit.ReadRepoFile(@".github\workflows\pages.yml").Replace("\r\n", "\n");
            var on = pages.Substring(0, pages.IndexOf("\npermissions:", StringComparison.Ordinal));
            Assert.Contains("schedule:\n    - cron: '17 * * * *'", on); // REL-067 every hour, at 17 minutes past

            // REL-067 the counting step reads the releases with the workflow's own token, after the site is assembled
            // and before it is uploaded
            int assemble = pages.IndexOf("- name: Assemble site", StringComparison.Ordinal);
            int count = pages.IndexOf("- name: Download counts", StringComparison.Ordinal);
            int upload = pages.IndexOf("uses: actions/upload-pages-artifact", StringComparison.Ordinal);
            Assert.True(assemble >= 0 && assemble < count && count < upload, "REL-067 assemble, count, then upload");
            var step = pages.Substring(count, upload - count);
            Assert.Contains("GH_TOKEN: ${{ github.token }}", step); // REL-064 the workflow's own token
            Assert.Contains("gh api --paginate --slurp \"repos/${{ github.repository }}/releases?per_page=100\"", step); // REL-064 every release
            Assert.Contains("pwsh tools/download-stats.ps1 -Releases ", step); // REL-064
            Assert.Contains(" -Html site/index.html", step); // REL-064
            Assert.DoesNotContain("continue-on-error", step); // REL-067 a failure stops publishing

            // REL-067 unreadable releases or a page without markers fail and leave the page as it was
            var bad = RunDownloadStats("{\"message\":\"Bad credentials\"}");
            Assert.True(bad.Exit != 0 && bad.Page == StatsPage, "REL-067 a release list that can't be read fails: " + bad.Output);
            var broken = RunDownloadStats("not json");
            Assert.True(broken.Exit != 0 && broken.Page == StatsPage, "REL-067 broken JSON fails: " + broken.Output);
            var unmarked = "<html><body><p>no markers</p></body></html>";
            var none = RunDownloadStats(StatsReleases, page: unmarked);
            Assert.True(none.Exit != 0 && none.Page == unmarked, "REL-067 a page without markers fails: " + none.Output);

            // REL-067 the checked-in page (never published) shows the placeholder
            Assert.Equal("Download counts are added when the site is published.", Visible(Block(SiteDownload())));
        }
    }
}
