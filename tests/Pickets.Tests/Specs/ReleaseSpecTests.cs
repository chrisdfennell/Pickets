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
            var expected = new[] { "site/**", "Pickets/Docs/**", "Pickets/Assets/open-fence.png", "site-text/**", "tools/build-site.ps1", "tools/download-stats.ps1", ".github/workflows/pages.yml" };
            Assert.True(expected.All(list.Contains), "REL-060 site/, Pickets/Docs/, the icon, the translations, the scripts and the workflow: " + string.Join(", ", list));
            Assert.Contains("workflow_dispatch", on); // REL-060 and by hand
            Assert.Contains("uses: actions/upload-pages-artifact", pages); // REL-060 to GitHub Pages
            Assert.Contains("path: site\n", pages); // REL-060 the site/ folder
            Assert.Contains("uses: actions/deploy-pages", pages); // REL-060
            Assert.Contains("https://pickets.win/", pages); // REL-060 the address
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
                var run = RunTool("download-stats.ps1", "-Releases", json, "-Html", html, "-Now", now);
                return (run.Exit, File.ReadAllText(html), run.Output);
            }
            finally { CfgSpecKit.Delete(dir); }
        }

        private static (int Exit, string Output) RunTool(string script, params string[] args)
        {
            var psi = new ProcessStartInfo("pwsh")
            {
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true,
            };
            foreach (var arg in new[] { "-NoProfile", "-NonInteractive", "-File", Path.Combine(CfgSpecKit.RepoRoot(), "tools", script) }.Concat(args))
                psi.ArgumentList.Add(arg);
            using var p = Process.Start(psi)!;
            var output = p.StandardOutput.ReadToEndAsync();
            var errors = p.StandardError.ReadToEndAsync();
            Assert.True(p.WaitForExit(120_000), script + " finishes");
            return (p.ExitCode, output.Result + errors.Result);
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
            int translate = pages.IndexOf("run: pwsh tools/build-site.ps1 -Site site\n", StringComparison.Ordinal);
            Assert.True(assemble < translate && translate < count, "REL-070 the translated pages are written before the counts");
            var step = pages.Substring(count, upload - count);
            Assert.Contains("GH_TOKEN: ${{ github.token }}", step); // REL-064 the workflow's own token
            Assert.Contains("gh api --paginate --slurp \"repos/${{ github.repository }}/releases?per_page=100\"", step); // REL-064 every release
            Assert.Contains("pwsh tools/download-stats.ps1 -Releases ", step); // REL-064
            Assert.Contains("for page in site/index.html site/*/index.html; do\n", step); // REL-064 on every page
            Assert.Contains(" -Html \"$page\"", step); // REL-064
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

        // ---- The website's languages (site-text/, tools/build-site.ps1, run by pages.yml) ----

        private const string SiteAddress = "https://pickets.win/";

        /// <summary>The app's languages by culture, "en" for the neutral texts: every value of its text file.</summary>
        private static readonly Dictionary<string, Dictionary<string, string>> AppTexts =
            Directory.GetFiles(Path.Combine(CfgSpecKit.RepoRoot(), "Pickets", "Resources"), "Strings*.resx").ToDictionary(
                f => Path.GetFileNameWithoutExtension(f) is var name && name == "Strings" ? "en" : name.Substring("Strings.".Length),
                f => XDocument.Load(f).Root!.Elements("data").ToDictionary(d => d.Attribute("name")!.Value, d => d.Element("value")!.Value));

        private static IEnumerable<string> Translations => AppTexts.Keys.Where(c => c != "en").OrderBy(c => c, StringComparer.Ordinal);

        private static Dictionary<string, string> SiteText(string culture) =>
            System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, string>>(CfgSpecKit.ReadRepoFile($@"site-text\{culture}.json"))!;

        /// <summary>A copy of site/ in a temp folder, with the translated pages written by the real script.</summary>
        private static (int Exit, string Output, Dictionary<string, string> Pages) BuildSite(string? textFolder = null)
        {
            var dir = CfgSpecKit.TempDir();
            try
            {
                foreach (var file in Directory.GetFiles(Path.Combine(CfgSpecKit.RepoRoot(), "site")))
                    File.Copy(file, Path.Combine(dir, Path.GetFileName(file)));
                var run = textFolder == null ? RunTool("build-site.ps1", "-Site", dir) : RunTool("build-site.ps1", "-Site", dir, "-TextFolder", textFolder);
                var pages = Directory.GetFiles(dir, "*.html", SearchOption.AllDirectories)
                    .ToDictionary(f => Path.GetRelativePath(dir, f).Replace('\\', '/'), f => File.ReadAllText(f).Replace("\r\n", "\n"));
                return (run.Exit, run.Output, pages);
            }
            finally { CfgSpecKit.Delete(dir); }
        }

        private static readonly Lazy<Dictionary<string, string>> BuiltSite = new(() =>
        {
            var run = BuildSite();
            Assert.True(run.Exit == 0, "REL-070 the script succeeds: " + run.Output);
            return run.Pages;
        });

        private static string PageOf(string culture) => culture == "en" ? "index.html" : culture + "/index.html";

        private static string[] Attributes(string html, string name) =>
            Regex.Matches(html, $"(?<= {name}=\")[^\"]*").Select(m => System.Net.WebUtility.HtmlDecode(m.Value)).ToArray();

        /// <summary>Where a relative address on a page leads: a path below the site's root, "" for the root itself.</summary>
        private static string Resolve(string page, string address) =>
            Uri.UnescapeDataString(new Uri(new Uri("https://site/" + page), address).AbsolutePath.TrimStart('/'));

        /// <summary>The addresses in every srcset, without their widths.</summary>
        private static IEnumerable<string> Sources(string html) =>
            Attributes(html, "srcset").SelectMany(set => set.Split(',')).Select(entry => entry.Trim().Split(' ')[0]);

        private static string LanguageList(string html, string start) =>
            Regex.Match(html, Regex.Escape(start) + ".*?<ul[^>]*>(.*?)</ul>", RegexOptions.Singleline).Groups[1].Value;

        [Fact]
        public void The_website_names_every_language_of_the_app()
        {
            int at = SiteHtml.IndexOf("<section id=\"languages\"", StringComparison.Ordinal);
            Assert.True(at >= 0, "REL-068 the website has a Languages section");
            var section = SiteHtml.Substring(at, SiteHtml.IndexOf("</section>", at, StringComparison.Ordinal) - at);
            Assert.Contains($"Pickets speaks {AppTexts.Count} languages", Visible(section)); // REL-068 as many as the app has
            var names = Regex.Matches(section, "<li>(.*?)</li>").Select(m => Visible(m.Groups[1].Value)).OrderBy(n => n, StringComparer.Ordinal);
            var expected = AppTexts.Values.Select(t => t["Language_Name"]).OrderBy(n => n, StringComparer.Ordinal);
            Assert.True(names.SequenceEqual(expected), "REL-068 each language by its Language_Name, once: " + string.Join(", ", names));
            Assert.Contains("starts in your Windows display language when it's one of them", Visible(section)); // REL-068
            Assert.Contains("Settings → General → Language, then quit and reopen Pickets", Visible(section)); // REL-068 how to switch

            // REL-068 the translated pages give the same number, and the path as the app shows it in that language
            foreach (var culture in Translations)
            {
                var text = SiteText(culture)["lang_p"];
                var app = AppTexts[culture];
                Assert.True(text.Contains(AppTexts.Count.ToString()), $"REL-068 {culture} says {AppTexts.Count} languages: {text}");
                var path = string.Join(" → ", new[] { app["Nav_Settings"], app["Settings_General"], app["Language_Label"] }).Replace("_", "");
                Assert.True(text.Contains($"<0>{path}</0>"), $"REL-068 {culture} gives the path {path}: {text}");
            }
        }

        [Fact]
        public void There_is_one_complete_page_per_translation()
        {
            var files = Directory.GetFiles(Path.Combine(CfgSpecKit.RepoRoot(), "site-text")).Select(f => Path.GetFileName(f).Replace(".json", "")).OrderBy(f => f, StringComparer.Ordinal);
            Assert.True(files.SequenceEqual(Translations), "REL-070 one text file per bundled translation: " + string.Join(", ", files));
            var pages = BuiltSite.Value;
            Assert.True(pages.Keys.OrderBy(k => k).SequenceEqual(Translations.Append("en").Select(PageOf).Append("privacy.html").OrderBy(k => k)),
                "REL-070 one page per bundled translation: " + string.Join(", ", pages.Keys));

            var english = pages["index.html"];
            foreach (var culture in Translations)
            {
                var page = pages[PageOf(culture)];
                Assert.True(!page.Contains("data-t"), $"REL-070 {culture} has no marks left");
                foreach (var tag in new[] { "code", "kbd" })
                    Assert.True(Elements(page, tag).SequenceEqual(Elements(english, tag)), $"REL-070 {culture} has the English page's {tag} texts");
                foreach (var tag in new[] { "section", "h2", "h3", "p", "img", "video", "li" })
                    Assert.True(Regex.Matches(page, $@"<{tag}\b").Count == Regex.Matches(english, $@"<{tag}\b").Count, $"REL-070 {culture} has every <{tag}>");
                Assert.True(Attributes(page, "id").SequenceEqual(Attributes(english, "id")), $"REL-070 {culture} has the same sections");
                Assert.True(Links(PageOf(culture), page).SequenceEqual(Links("index.html", english)), $"REL-070 {culture} has the same links and pictures");
            }

            static string[] Elements(string html, string tag) =>
                Regex.Matches(html, $"<{tag}>(.*?)</{tag}>").Select(m => m.Groups[1].Value).OrderBy(t => t, StringComparer.Ordinal).ToArray();

            // Everything but the addresses of the pages themselves, which REL-071 and REL-072 look at.
            static string[] Links(string page, string html) =>
                Attributes(html, "href").Concat(Attributes(html, "src")).Concat(Attributes(html, "poster")).Concat(Sources(html))
                    .Where(a => !a.StartsWith(SiteAddress, StringComparison.Ordinal))
                    .Select(a => a.StartsWith("http", StringComparison.Ordinal) || a.StartsWith("#", StringComparison.Ordinal) ? a : Resolve(page, a))
                    .Where(a => a != "" && !a.EndsWith("/", StringComparison.Ordinal)).OrderBy(a => a, StringComparer.Ordinal).ToArray();
        }

        [Fact]
        public void Every_text_of_the_page_is_translated()
        {
            // REL-070 what isn't marked is a name: of a product, a person's language or a place in the page's own markup
            var body = SiteHtml.Substring(SiteHtml.IndexOf("<body>", StringComparison.Ordinal));
            var unmarked = Regex.Replace(Regex.Replace(body, "<!--.*?-->", "", RegexOptions.Singleline), "(?s)<([a-z][a-z0-9]*)\\b[^>]* data-t=\"[^>]*>.*?</\\1>", " ");
            unmarked = Regex.Replace(unmarked, "(?s)<ul.*?</ul>|<kbd>.*?</kbd>|<code>.*?</code>", " ");
            var words = Regex.Matches(unmarked, ">([^<]+)<").Select(m => Visible(m.Groups[1].Value)).Where(t => t != "").Distinct().ToList();
            words.RemoveAll(w => w.All(c => !char.IsLetter(c))); // the pictures of the feature cards
            Assert.True(words.All(new[] { "Pickets", "GitHub", "winget", "English (US)", "github.com/chrisdfennell/Pickets" }.Contains), "REL-070 texts without a mark: " + string.Join(" | ", words));
            foreach (Match tag in Regex.Matches(body, "<[a-z][^>]*>"))
                foreach (var name in new[] { "alt", "aria-label", "title" })
                    Assert.True(!Regex.IsMatch(tag.Value, $" {name}=\"[^\"]") || tag.Value.Contains($" data-t-{name}=\""), "REL-070 no mark: " + tag.Value);

            // REL-070 and no sentence was left in English
            var english = Regex.Matches(SiteHtml, "(?s)<([a-z][a-z0-9]*)\\b[^>]* data-t=\"(\\w+)\"[^>]*>(.*?)</\\1>")
                .GroupBy(m => m.Groups[2].Value).ToDictionary(g => g.Key, g => Visible(g.First().Groups[3].Value));
            foreach (var culture in Translations)
                foreach (var (id, text) in SiteText(culture))
                    Assert.True(!english.TryGetValue(id, out var source) || source.Length < 25 || source != Regex.Replace(text, "</?\\d>", ""), $"REL-070 {culture} '{id}' is still in English");
        }

        [Fact]
        public void A_wrong_translation_stops_publishing()
        {
            foreach (var (what, change, says) in new (string, Action<Dictionary<string, string>>, string)[]
            {
                ("a missing text", t => t.Remove("lead"), "de has no text 'lead'"),
                ("an empty text", t => t["stats"] = " ", "de has no text 'stats'"),
                ("an unknown text", t => t["leed"] = "?", "de has texts the page doesn't use: leed"),
                ("a missing shortcut", t => t["search_p"] = t["search_p"].Replace("{1}", "Strg+Alt+H"), "'search_p' needs {1} once"),
                ("a repeated shortcut", t => t["find_p"] += "{0}", "'find_p' needs {0} once"),
                ("a missing link", t => t["dl_p"] = Regex.Replace(t["dl_p"], "</?0>", ""), "'dl_p' needs <0>words</0> once"),
                ("an unknown placeholder", t => t["lead"] += " {0}", "'lead' has a placeholder the English text doesn't have"),
            })
            {
                var dir = CfgSpecKit.TempDir();
                try
                {
                    var texts = SiteText("de");
                    change(texts);
                    File.WriteAllText(Path.Combine(dir, "de.json"), System.Text.Json.JsonSerializer.Serialize(texts));
                    var run = BuildSite(dir);
                    var output = Regex.Replace(Regex.Replace(run.Output, "\u001b\\[[0-9;]*m", ""), @"[\s|]+", " ");
                    Assert.True(run.Exit != 0 && output.Contains(says), $"REL-070 {what} stops with an error that names it: {output}");
                    Assert.True(!run.Pages.ContainsKey("de/index.html"), $"REL-070 {what} writes no page");
                }
                finally { CfgSpecKit.Delete(dir); }
            }
        }

        [Fact]
        public void Every_page_has_a_language_picker_of_plain_links()
        {
            foreach (var (page, html) in BuiltSite.Value)
            {
                var header = html.Substring(0, html.IndexOf("</header>", StringComparison.Ordinal));
                Assert.Contains("<details class=\"lang-picker\">", header); // REL-071 opens and closes without JavaScript, closed at first
                var lists = new List<string> { LanguageList(header, "<details class=\"lang-picker\">") };
                if (page != "privacy.html") lists.Add(LanguageList(html, "<section id=\"languages\""));
                foreach (var list in lists)
                {
                    var links = Regex.Matches(list, "<li><a href=\"([^\"]*)\" lang=\"([^\"]*)\" hreflang=\"([^\"]*)\"( aria-current=\"page\")?>([^<]*)</a></li>").ToList();
                    Assert.True(links.Count == AppTexts.Count, $"REL-071 {page} links to every language: {links.Count}");
                    foreach (var link in links)
                    {
                        var (address, culture) = (link.Groups[1].Value, link.Groups[2].Value);
                        Assert.Equal(culture, link.Groups[3].Value); // REL-071
                        Assert.Equal(AppTexts[culture]["Language_Name"], System.Net.WebUtility.HtmlDecode(link.Groups[5].Value)); // REL-071 its own name
                        Assert.True(Resolve(page, address) == (culture == "en" ? "" : culture + "/"), $"REL-071 {page} links to {culture}: {address}");
                        // REL-071 the page's own language is marked; the privacy policy is none of the pages
                        Assert.True(link.Groups[4].Success == (page == PageOf(culture)), $"REL-071 {page} marks its own language: {culture}");
                    }
                }
                var current = Regex.Match(header, "<span class=\"lang-now\">([^<]*)</span>").Groups[1].Value;
                Assert.Equal(AppTexts[page.Contains('/') ? page.Split('/')[0] : "en"]["Language_Name"], System.Net.WebUtility.HtmlDecode(current)); // REL-071
                Assert.True(!Regex.IsMatch(html, "http-equiv", RegexOptions.IgnoreCase), $"REL-071 {page} sends nobody elsewhere");
            }
        }

        [Fact]
        public void Every_page_states_its_language_and_its_other_versions()
        {
            var alternates = AppTexts.Keys.Select(c => $"{c} {SiteAddress}{(c == "en" ? "" : c + "/")}").Append("x-default " + SiteAddress).OrderBy(a => a, StringComparer.Ordinal).ToList();
            foreach (var culture in AppTexts.Keys)
            {
                var html = BuiltSite.Value[PageOf(culture)];
                Assert.True(html.Contains($"<html lang=\"{culture}\">"), $"REL-072 {culture} states its language");
                Assert.True(html.Contains($"<link rel=\"canonical\" href=\"{SiteAddress}{(culture == "en" ? "" : culture + "/")}\">"), $"REL-072 {culture} is the canonical address");
                var listed = Regex.Matches(html, "<link rel=\"alternate\" hreflang=\"([^\"]*)\" href=\"([^\"]*)\">").Select(m => m.Groups[1].Value + " " + m.Groups[2].Value).OrderBy(a => a, StringComparer.Ordinal);
                Assert.True(listed.SequenceEqual(alternates), $"REL-072 {culture} lists every version: " + string.Join(", ", listed));
                if (culture == "en") continue;
                var title = Visible(Regex.Match(html, "<title>(.*?)</title>").Groups[1].Value);
                var description = Regex.Match(html, "<meta name=\"description\" content=\"([^\"]*)\">").Groups[1].Value;
                Assert.Equal(Visible(SiteText(culture)["title"]), title); // REL-072 title and description in the page's language
                Assert.Equal(SiteText(culture)["description"], System.Net.WebUtility.HtmlDecode(description)); // REL-072
            }
        }

        [Fact]
        public void Every_page_has_the_counts_in_its_language()
        {
            var dir = CfgSpecKit.TempDir();
            try
            {
                var json = Path.Combine(dir, "releases.json");
                File.WriteAllText(json, StatsReleases);
                foreach (var (culture, total, day, time) in new[]
                {
                    ("de", "1.655", "3. Dezember 2026", "4. Dezember 2026"), ("ja", "1,655", "2026年12月3日", "2026年12月4日"),
                    ("pl", "1 655", "3 grudnia 2026", "4 grudnia 2026"), ("pt-BR", "1.655", "3 de dezembro de 2026", "4 de dezembro de 2026"),
                    ("en", "1,655 downloads in total", "Dec 3, 2026", "Counted on Dec 4, 2026 at 23:30 UTC"),
                })
                {
                    var file = Path.Combine(dir, culture + ".html");
                    File.WriteAllText(file, BuiltSite.Value[PageOf(culture)]);
                    var run = RunTool("download-stats.ps1", "-Releases", json, "-Html", file, "-Now", "2026-12-04T23:30:00Z");
                    Assert.True(run.Exit == 0, $"REL-073 {culture}: {run.Output}");
                    var block = Block(File.ReadAllText(file));
                    var seen = Visible(block);
                    Assert.True(seen.Contains(total), $"REL-073 {culture} total {total}: {seen}");
                    Assert.True(block.Contains($"<td>{day}</td>"), $"REL-073 {culture} day {day}: {seen}");
                    Assert.True(seen.Contains(time) && seen.Contains("23:30") && seen.Contains("UTC"), $"REL-073 {culture} time {time}: {seen}");
                    Assert.Equal(5, Regex.Matches(block, "<tr>").Count); // REL-065 on every page: the head and four releases
                    if (culture == "en") continue;
                    var text = SiteText(culture);
                    foreach (var id in new[] { "stats_table", "stats_version", "stats_released", "stats_downloads" })
                        Assert.True(seen.Contains(text[id]), $"REL-073 {culture} {id}: {seen}");
                    Assert.True(!seen.Contains("Counted on") && !Regex.IsMatch(seen, @"[{}<>]"), $"REL-073 {culture} nothing left over: {seen}");
                }

                // REL-073 every language's sentence and date formats work
                foreach (var culture in Translations)
                {
                    var text = SiteText(culture);
                    Assert.True(Regex.IsMatch(text["stats"], @"<0>[^<]*\{0\}[^<]*</0>") && Regex.Matches(text["stats"], @"\{1\}").Count == 1, $"REL-073 {culture} has the total and the time: {text["stats"]}");
                    Assert.True(text["stats"].Contains("GitHub") && text["stats"].Contains("Pickets") && text["stats"].Contains("winget"), $"REL-066 {culture} says what the counts include: {text["stats"]}");
                    var moment = new DateTime(2026, 12, 4, 23, 30, 0).ToString(text["time_format"], System.Globalization.CultureInfo.GetCultureInfo(culture));
                    Assert.True(moment.Contains("2026") && moment.Contains("4") && Regex.IsMatch(moment, @"23(\sh\s|[:.])30") && moment.Contains("UTC"), $"REL-073 {culture} time: {moment}");
                }

                // REL-073 a language without texts fails instead of falling back to English
                var other = Path.Combine(dir, "other.html");
                File.WriteAllText(other, StatsPage.Replace("<html>", "<html lang=\"xx\">"));
                Assert.True(RunTool("download-stats.ps1", "-Releases", json, "-Html", other).Exit != 0 && Block(File.ReadAllText(other)).Contains("old"), "REL-073 a language without texts fails");
            }
            finally { CfgSpecKit.Delete(dir); }
        }

        [Fact]
        public void Links_to_the_privacy_policy_say_it_is_in_english()
        {
            Assert.Contains("<html lang=\"en\">", BuiltSite.Value["privacy.html"]); // REL-074
            foreach (var culture in Translations)
            {
                var links = Regex.Matches(BuiltSite.Value[PageOf(culture)], "<a\\b[^>]*privacy\\.html[^>]*>[^<]*</a>").Select(m => m.Value).ToList();
                var note = SiteText(culture)["in_english"];
                Assert.True(links.Count == 3 && links.All(l => l.Contains("hreflang=\"en\"") && l.Contains(note)), $"REL-074 {culture}: " + string.Join(" ", links));
            }
        }

        [Fact]
        public void No_page_loads_anything_from_elsewhere()
        {
            foreach (var (page, html) in BuiltSite.Value)
            {
                Assert.True(!Regex.IsMatch(html, @"<script|<iframe|javascript:|document\.cookie|\son[a-z]+=""", RegexOptions.IgnoreCase), $"REL-075 {page} has no script");
                var loaded = Attributes(html, "src").Concat(Attributes(html, "poster")).Concat(Sources(html))
                    .Concat(Regex.Matches(html, "<link rel=\"(?:stylesheet|icon|preload|preconnect)\"[^>]*>").SelectMany(m => Attributes(m.Value, "href")));
                Assert.True(loaded.All(a => !a.Contains("//")), $"REL-075 {page} loads only its own files: " + string.Join(", ", loaded));

                // Every link inside the site leads somewhere; what pages.yml copies into assets/ lives with the app.
                foreach (var address in Attributes(html, "href").Concat(loaded).Where(a => !a.Contains("//")))
                {
                    var parts = address.Split('#');
                    var target = parts[0] == "" ? page : Resolve(page, parts[0]);
                    if (target == "" || target.EndsWith("/", StringComparison.Ordinal)) target += "index.html";
                    var file = Path.GetFileName(target);
                    bool exists = target.StartsWith("assets/", StringComparison.Ordinal)
                        ? File.Exists(Path.Combine(CfgSpecKit.RepoRoot(), "Pickets", "Docs", file)) || file == "open-fence.png"
                        : BuiltSite.Value.ContainsKey(target) || File.Exists(Path.Combine(CfgSpecKit.RepoRoot(), "site", target));
                    Assert.True(exists, $"REL-070 {page} links to {address}, which isn't there");
                    if (parts.Length > 1)
                        Assert.True(BuiltSite.Value[target].Contains($" id=\"{parts[1]}\""), $"REL-070 {page} links to {address}, which isn't there");
                }
            }
            var css = CfgSpecKit.ReadRepoFile(@"site\styles.css");
            Assert.True(!css.Contains("@import"), "REL-075 the stylesheet loads no other stylesheet");
            foreach (Match url in Regex.Matches(css, @"url\(""?([^)""]*)""?\)", RegexOptions.IgnoreCase))
                Assert.True(File.Exists(Path.Combine(CfgSpecKit.RepoRoot(), "site", url.Groups[1].Value)), "REL-075 the stylesheet loads only the site's own files: " + url.Value);
        }

        [Fact]
        public void Asian_pages_use_fonts_made_for_their_language()
        {
            var css = CfgSpecKit.ReadRepoFile(@"site\styles.css");
            foreach (var (culture, fonts) in new[]
            {
                ("ja", new[] { "Yu Gothic UI", "Hiragino Sans", "Noto Sans CJK JP" }), ("ko", new[] { "Malgun Gothic", "Apple SD Gothic Neo", "Noto Sans CJK KR" }),
                ("zh-Hans", new[] { "Microsoft YaHei UI", "PingFang SC", "Noto Sans CJK SC" }), ("zh-Hant", new[] { "Microsoft JhengHei UI", "PingFang TC", "Noto Sans CJK TC" }),
            })
            {
                var rule = Regex.Match(css, $@":lang\({culture}\) \{{([^}}]*--font:[^}}]*)\}}").Groups[1].Value;
                Assert.True(fonts.All(rule.Contains), $"REL-076 {culture} has its own fonts on Windows, Apple devices and Linux: {rule}");
            }
        }

        // ---- The website's look ----

        private static string SiteCss => CfgSpecKit.ReadRepoFile(@"site\styles.css").Replace("\r\n", "\n");

        [Fact]
        public void The_pens_of_the_first_picture_are_labeled_in_the_pages_language()
        {
            foreach (var (page, html) in BuiltSite.Value.Where(p => p.Key != "privacy.html"))
            {
                var hero = Regex.Match(html, "<div class=\"hero\">.*?<h1", RegexOptions.Singleline).Value;
                var labels = Regex.Matches(hero, "<span class=\"sign [^\"]*\"><b>([^<]*)</b>").Select(m => System.Net.WebUtility.HtmlDecode(m.Groups[1].Value)).ToArray();
                var expected = new[] { "Documents", "Pictures", "Folders" };
                if (page != "index.html")
                {
                    var text = SiteText(page.Split('/')[0]);
                    expected = new[] { text["pen_documents"], text["pen_pictures"], text["pen_folders"] };
                }
                else labels = Regex.Matches(hero, "<b data-t=\"pen_\\w+\">([^<]*)</b>").Select(m => m.Groups[1].Value).ToArray();
                Assert.True(labels.SequenceEqual(expected), $"REL-080 {page} labels its pens: " + string.Join(", ", labels));
                Assert.True(Regex.IsMatch(hero, "<source media=\"\\(max-width: 1179px\\)\" srcset=\"[^\"]*hero-phone-day"), $"REL-080 {page} has an upright picture below 1180 px");
            }
        }

        [Fact]
        public void The_orange_document_is_in_four_places_and_home_at_the_end()
        {
            foreach (var (page, html) in BuiltSite.Value)
            {
                var found = Regex.Matches(html, "srcset=\"[^\"]*yard/runaway-(?<dusk>\\d)-dusk\\.webp\"><img class=\"stray stray-(\\d)\" src=\"[^\"]*yard/runaway-(\\d)\\.webp\"[^>]* alt=\"([^\"]*)\"").ToList();
                if (page == "privacy.html") { Assert.True(found.Count == 0, "REL-081 not on the privacy policy"); continue; }
                Assert.True(string.Concat(found.Select(m => m.Groups[2].Value)) == "1234" && Regex.Matches(html, "runaway-").Count == 8, $"REL-081 {page} shows it four times, in order");
                Assert.True(found.All(m => m.Groups["dusk"].Value == m.Groups[2].Value), $"REL-083 {page}: at dusk the same picture by lamp light");
                Assert.True(found.Select(m => m.Groups[3].Value).Where(a => a.Length > 5).Distinct().Count() == 4, $"REL-081 {page} says what is seen each time");
                var sections = found.Select(m => Regex.Matches(html.Substring(0, m.Index), "<section id=\"(\\w+)\"").Last().Groups[1].Value);
                Assert.True(sections.SequenceEqual(new[] { "features", "search", "languages", "download" }), $"REL-081 {page}: " + string.Join(", ", sections));
            }
        }

        [Fact]
        public void The_smaller_features_are_running_text_in_four_groups()
        {
            var list = Regex.Match(SiteHtml, "<section id=\"more\".*?</section>", RegexOptions.Singleline).Value;
            var groups = Regex.Matches(list, "<div><h3 [^>]*>([^<]*)</h3>(.*?)</div>", RegexOptions.Singleline)
                .Select(g => g.Groups[1].Value + ": " + string.Join(", ", Regex.Matches(g.Groups[2].Value, "<p><b data-t=\"(\\w+)_h\">[^<]+</b> <span data-t=\"\\1_p\">").Select(m => m.Groups[1].Value)));
            Assert.Equal("Where fences stay: snap, stacks, screens | While you work: front, showdesktop, openall | " +
                         "Keeping and undoing: layouts, profiles, undo | Looks and accessibility: theme, access, windows", string.Join(" | ", groups)); // REL-082
            Assert.True(!Regex.IsMatch(list, "<svg|aria-hidden"), "REL-082 plain text, without icons");
        }

        [Fact]
        public void The_website_has_a_day_and_a_dusk_version()
        {
            const string dark = "(prefers-color-scheme: dark)";
            foreach (var name in new[] { "hero-dusk-1440.webp", "hero-phone-dusk.webp", "screenshot-app.webp" })
                Assert.True(Regex.IsMatch(SiteHtml, "<source media=\"[^\"]*" + Regex.Escape(dark) + "\" srcset=\"[^\"]*" + Regex.Escape(name)), "REL-083 at dusk: " + name);
            foreach (var name in new[] { "hero-day-1440.webp", "screenshot-app-light.webp" })
                Assert.True(Regex.IsMatch(SiteHtml, "<img [^>]*src=\"[^\"]*" + Regex.Escape(name)), "REL-083 by day: " + name);
            foreach (Match day in Regex.Matches(SiteCss, @"url\(""(yard/[\w-]+)-day\.webp""\)"))
                Assert.True(SiteCss.Contains($"url(\"{day.Groups[1].Value}-dusk.webp\")"), "REL-083 has a dusk version: " + day.Value);
            var root = CfgSpecKit.RepoRoot();
            var fences = Regex.Matches(SiteHtml, "<source media=\"([^\"]*)\" srcset=\"assets/(fence-[\\w-]+)-dark\\.webp\"><img [^>]*src=\"assets/(fence-[\\w-]+)-light\\.webp\"").ToList();
            Assert.True(fences.Count > 10 && fences.All(f => f.Groups[1].Value == dark && f.Groups[2].Value == f.Groups[3].Value), "REL-083 the app's fences are in the light or dark theme");
            Assert.True(fences.All(f => new[] { "dark", "light" }.All(t => File.Exists(Path.Combine(root, "Pickets", "Docs", $"{f.Groups[2].Value}-{t}.webp")))), "REL-083 both pictures of every fence are there");
            Assert.True(Regex.Matches(SiteHtml, "assets/fence-").Count == 2 * fences.Count, "REL-083 no fence in one theme only");
            foreach (Match piece in Regex.Matches(SiteHtml + SiteCss, @"yard/[\w-]+\.webp"))
                Assert.True(File.Exists(Path.Combine(root, "site", piece.Value)), "REL-083 the picture is there: " + piece.Value);
            Assert.True(SiteCss.Contains("@media " + dark), "REL-083 the colors follow the setting");
        }

        [Fact]
        public void Text_on_the_website_has_enough_contrast_by_day_and_at_dusk()
        {
            var roots = Regex.Matches(SiteCss, @":root \{(?<vars>[^}]*--ink:[^}]*)\}").Select(m =>
                Regex.Matches(m.Groups["vars"].Value, @"--([\w-]+): (#[0-9a-f]{6});").ToDictionary(v => v.Groups[1].Value, v => v.Groups[2].Value)).ToList();
            Assert.True(roots.Count == 2, "REL-084 colors by day and at dusk");
            foreach (var colors in roots)
                foreach (var (text, ground) in new[] { ("ink", "paint"), ("ink", "lawn"), ("ink", "key"), ("soft", "paint"), ("hedge", "paint"), ("hedge", "lawn"), ("hedge-ink", "hedge") })
                {
                    double a = Light(colors[text]), b = Light(colors[ground]);
                    double contrast = (Math.Max(a, b) + 0.05) / (Math.Min(a, b) + 0.05);
                    Assert.True(contrast >= 4.5, $"REL-084 {text} {colors[text]} on {ground} {colors[ground]}: {contrast:0.0}");
                }

            static double Light(string hex)
            {
                double Part(int at)
                {
                    double c = Convert.ToInt32(hex.Substring(at, 2), 16) / 255.0;
                    return c <= 0.04045 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4);
                }
                return 0.2126 * Part(1) + 0.7152 * Part(3) + 0.0722 * Part(5);
            }
        }

        [Fact]
        public void Nothing_on_the_website_moves_by_itself()
        {
            var videos = Regex.Matches(SiteHtml, "<video [^>]*>").Select(m => m.Value).ToList();
            Assert.True(videos.Count == 2 && videos.All(v => v.Contains(" controls ") && !v.Contains("autoplay") && v.Contains(" poster=\"")), "REL-085 both videos wait for the visitor: " + string.Join(" ", videos));
            Assert.True(!Regex.IsMatch(SiteCss, @"@keyframes|animation"), "REL-085 no animation");
            Assert.True(Regex.IsMatch(SiteCss, @"@media \(prefers-reduced-motion: reduce\) \{ html \{ scroll-behavior: auto;"), "REL-085 links jump when less motion is asked for");
        }

        [Fact]
        public void The_websites_fonts_are_its_own_and_come_with_their_license()
        {
            var faces = Regex.Matches(SiteCss, @"@font-face \{ font-family: ""([^""]+)"";[^}]*url\(""(fonts/[^""]+)""\)").Select(m => (Family: m.Groups[1].Value, File: m.Groups[2].Value)).ToList();
            Assert.True(faces.Count(f => f.Family == "National Park") == 2 && faces.Any(f => f.Family == "Nunito Cyrillic"), "REL-086 National Park, and Nunito for Cyrillic");
            var folder = Path.Combine(CfgSpecKit.RepoRoot(), "site");
            Assert.True(faces.All(f => File.Exists(Path.Combine(folder, f.File))), "REL-086 the files are there");
            foreach (var name in new[] { "NationalPark", "Nunito" })
                Assert.Contains("SIL OPEN FONT LICENSE Version 1.1", File.ReadAllText(Path.Combine(folder, "fonts", $"OFL-{name}.txt"))); // REL-086
        }

        [Fact]
        public void The_pictures_of_the_app_stand_on_the_websites_lawn()
        {
            foreach (var tool in new[] { "Screenshots", "DemoVideo" })
            {
                var code = CfgSpecKit.ReadRepoFile($@"tools\{tool}\Program.cs");
                Assert.True(code.Contains("Path.Combine(\"art\", \"yard\", \"wallpaper-day.webp\")"), $"REL-087 {tool} uses the website's lawn");
                if (tool == "Screenshots") Assert.True(code.Contains("SaveAlone(fences, monitors, \"light\")") && code.Contains("PixelFormats.Pbgra32"), "REL-087 every fence also by itself, with nothing behind it");
                Assert.True(!Regex.IsMatch(code, "gdigrab|CopyFromScreen|ddagrab"), $"REL-087 {tool} doesn't record the screen");
            }
            Assert.True(File.Exists(Path.Combine(CfgSpecKit.RepoRoot(), "art", "yard", "wallpaper-day.webp")), "REL-087 the lawn is there");
        }

        [Fact]
        public void A_shared_link_shows_the_lawn_and_the_pages_own_words()
        {
            var picture = File.ReadAllBytes(Path.Combine(CfgSpecKit.RepoRoot(), "site", "share.jpg"));
            Assert.True(JpegSize(picture) == (1200, 630) && picture.Length < 1_000_000, $"REL-089 the picture is 1200 x 630 and light: {JpegSize(picture)}, {picture.Length} bytes");
            foreach (var culture in Translations.Append("en"))
            {
                var page = BuiltSite.Value[PageOf(culture)];
                string Meta(string name) => System.Net.WebUtility.HtmlDecode(Regex.Match(page, $"<meta (?:property|name)=\"{name}\" content=\"([^\"]*)\">|<meta (?:property|name)=\"{name}\" content=\"([^\"]*)\" data-t").Groups.Cast<Group>().Skip(1).First(g => g.Success).Value);
                Assert.True(Meta("og:image") == SiteAddress + "share.jpg" && Meta("og:image:width") == "1200" && Meta("og:image:height") == "630", $"REL-089 {culture} names the picture");
                Assert.True(Meta("twitter:card") == "summary_large_image", $"REL-089 {culture} asks for the large picture");
                Assert.True(Meta("og:url") == SiteAddress + (culture == "en" ? "" : culture + "/"), $"REL-089 {culture} gives its own address: {Meta("og:url")}");
                Assert.True(Meta("og:title") == System.Net.WebUtility.HtmlDecode(Regex.Match(page, "<title[^>]*>(.*?)</title>").Groups[1].Value), $"REL-089 {culture} has its own title");
                var lead = System.Net.WebUtility.HtmlDecode(Regex.Match(page, "<p class=\"lead\"[^>]*>(.*?)</p>").Groups[1].Value);
                Assert.True(lead.Length > 20 && Meta("og:description") == lead, $"REL-089 {culture} has its own first sentence: {Meta("og:description")}");
            }

            static (int, int) JpegSize(byte[] b)
            {
                for (int i = 2; i + 9 < b.Length; i += 2 + (b[i + 2] << 8 | b[i + 3]))
                    if (b[i + 1] is 0xC0 or 0xC2) return (b[i + 7] << 8 | b[i + 8], b[i + 5] << 8 | b[i + 6]);
                return (0, 0);
            }
        }
    }
}
