using System;
using System.Collections.Generic;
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
        public void Winget_gets_the_for_everyone_msis_only_with_a_token()
        {
            var winget = RelSpecWorkflow.Job("winget");
            Assert.Contains("    needs: release\n", winget); // REL-041 after the release
            Assert.Contains("    if: startsWith(github.ref, 'refs/tags/v')\n", winget); // REL-041
            Assert.Contains("WINGET_TOKEN: ${{ secrets.WINGET_TOKEN }}", winget); // REL-041
            var skip = RelSpecWorkflow.Step("winget", "Skip");
            Assert.Contains("if: env.WINGET_TOKEN == ''", skip.Text); // REL-041 skipped without the token
            var send = RelSpecWorkflow.Step("winget", "vedantmgoyal9/winget-releaser").Text;
            Assert.Contains("if: env.WINGET_TOKEN != ''", send); // REL-041
            Assert.Contains("identifier: chrisdfennell.Pickets", send); // REL-041

            var regex = new Regex(Regex.Match(send, "installers-regex: '([^']+)'").Groups[1].Value);
            foreach (var name in new[] { "Pickets-x64.msi", "Pickets-arm64.msi" })
                Assert.True(regex.IsMatch(name), "REL-041 winget gets " + name);
            foreach (var name in new[] { "Pickets-x64-user.msi", "Pickets-arm64-user.msi", "Pickets-x64-portable.exe" })
                Assert.False(regex.IsMatch(name), "REL-041 winget doesn't get " + name);
        }
    }
}
