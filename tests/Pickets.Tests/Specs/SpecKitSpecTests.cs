using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Xunit;

namespace Pickets.Tests.Specs
{
    /// <summary>
    /// The spec-driven gates (REL-050..052): the strict spec check in CI, complete Spec Kit feature folders,
    /// and no app change without a feature folder.
    /// </summary>
    public class SpecKitSpecTests : IDisposable
    {
        private readonly string _dir = CfgSpecKit.TempDir();
        public void Dispose() => CfgSpecKit.Delete(_dir);

        // ----- The feature folder check -----

        /// <summary>Every requirement ID defined (or retired) in the area files of <paramref name="livingSpecDir"/>.</summary>
        internal static HashSet<string> DefinedIds(string livingSpecDir) =>
            Directory.EnumerateFiles(livingSpecDir, "*.md")
                .Where(f => !Path.GetFileName(f).Equals("README.md", StringComparison.OrdinalIgnoreCase))
                .SelectMany(f => Regex.Matches(File.ReadAllText(f), @"^- (?:~~)?\*\*([A-Z][A-Z0-9]{1,7}-\d{3,})\*\*", RegexOptions.Multiline))
                .Select(m => m.Groups[1].Value)
                .ToHashSet();

        /// <summary>What's wrong with one feature folder (empty when nothing is).</summary>
        internal static List<string> FolderProblems(string folder, ISet<string> definedIds)
        {
            var problems = new List<string>();
            var name = Path.GetFileName(folder);
            if (!Regex.IsMatch(name, @"^\d{3}-[a-z0-9]+(?:-[a-z0-9]+)*$"))
                problems.Add($"{name}: the name isn't three digits, a dash and a lowercase name");

            foreach (var file in new[] { "spec.md", "plan.md", "tasks.md" })
                if (!File.Exists(Path.Combine(folder, file))) problems.Add($"{name}: no {file}");
            var specPath = Path.Combine(folder, "spec.md");
            if (!File.Exists(specPath)) return problems;
            var spec = File.ReadAllText(specPath).Replace("\r\n", "\n");

            var table = Regex.Match(spec, @"^## Living Spec Changes[^\n]*\n(?<body>(?:.*\n?)*?)(?=^## |\z)", RegexOptions.Multiline);
            var ids = table.Success
                ? Regex.Matches(table.Groups["body"].Value, @"^\|\s*(?:~~)?([A-Z][A-Z0-9]{1,7}-\d{3,})(?:~~)?\s*\|", RegexOptions.Multiline)
                      .Select(m => m.Groups[1].Value).ToList()
                : new List<string>();
            if (!table.Success) problems.Add($"{name}: spec.md has no Living Spec Changes table");
            else if (ids.Count == 0) problems.Add($"{name}: the Living Spec Changes table names no requirement");
            foreach (var id in ids.Where(id => !definedIds.Contains(id)))
                problems.Add($"{name}: {id} isn't defined in docs/specs");

            var status = Regex.Match(spec, @"^\*\*Status\*\*:\s*(.*)$", RegexOptions.Multiline).Groups[1].Value;
            var tasksPath = Path.Combine(folder, "tasks.md");
            if (status.StartsWith("Implemented", StringComparison.Ordinal) && File.Exists(tasksPath) &&
                Regex.IsMatch(File.ReadAllText(tasksPath), @"^\s*- \[ \]", RegexOptions.Multiline))
                problems.Add($"{name}: the spec says Implemented but tasks.md has an unticked task");

            // A marker quoted in a code span (`[NEEDS CLARIFICATION`) is talk about markers, not one.
            var prose = Regex.Replace(spec, "`[^`\\n]*`", "");
            if (File.Exists(Path.Combine(folder, "plan.md")) && prose.Contains("[NEEDS CLARIFICATION", StringComparison.Ordinal))
                problems.Add($"{name}: planned, but spec.md still has a [NEEDS CLARIFICATION marker");
            return problems;
        }

        private string Folder(string name, string? spec = null, string? tasks = "- [x] T001 Done\n", bool plan = true)
        {
            var dir = Directory.CreateDirectory(Path.Combine(_dir, "specs", name)).FullName;
            File.WriteAllText(Path.Combine(dir, "spec.md"), spec ?? Spec("Implemented", "FENCE-070"));
            if (plan) File.WriteAllText(Path.Combine(dir, "plan.md"), "# Plan\n");
            if (tasks != null) File.WriteAllText(Path.Combine(dir, "tasks.md"), tasks);
            return dir;
        }

        private static string Spec(string status, params string[] ids) =>
            $"# Feature Specification: X\n\n**Status**: {status}\n\n## Requirements\n\n- **FR-001**: thing\n\n" +
            "## Living Spec Changes *(mandatory)*\n\n| Requirement | Area file | Change | Text in docs/specs |\n|---|---|---|---|\n" +
            string.Concat(ids.Select(id => $"| {id} | docs/specs/x.md | new | text |\n")) +
            "\n## Success Criteria\n\n- **SC-001**: x\n";

        private static readonly HashSet<string> Known = new() { "FENCE-070", "DESK-095", "ORG-012" };

        [Fact]
        public void A_complete_folder_has_no_problems()
        {
            var dir = Folder("007-monitor-empty-hint");
            Assert.True(FolderProblems(dir, Known).Count == 0, "REL-051 a complete folder passes: " + string.Join("; ", FolderProblems(dir, Known)));
        }

        [Fact]
        public void A_folder_needs_its_three_files()
        {
            var noPlan = Folder("010-no-plan", plan: false);
            Assert.True(FolderProblems(noPlan, Known).Contains("010-no-plan: no plan.md"), "REL-051 plan.md is required");
            var noTasks = Folder("011-no-tasks", tasks: null);
            Assert.True(FolderProblems(noTasks, Known).Contains("011-no-tasks: no tasks.md"), "REL-051 tasks.md is required");
            var noSpec = Folder("012-no-spec");
            File.Delete(Path.Combine(noSpec, "spec.md"));
            Assert.True(FolderProblems(noSpec, Known).Contains("012-no-spec: no spec.md"), "REL-051 spec.md is required");
        }

        [Theory]
        [InlineData("7-short")]
        [InlineData("007_underscore")]
        [InlineData("007-Upper-Case")]
        [InlineData("notes")]
        public void A_folder_name_is_three_digits_and_a_lowercase_name(string name)
        {
            var dir = Folder(name);
            Assert.True(FolderProblems(dir, Known).Any(p => p.Contains("isn't three digits")), $"REL-051 '{name}' is no feature folder name");
        }

        [Fact]
        public void The_living_spec_table_must_name_real_requirements()
        {
            var none = Folder("013-no-table", spec: "# Feature Specification: X\n\n**Status**: Draft\n\n## Requirements\n");
            Assert.True(FolderProblems(none, Known).Contains("013-no-table: spec.md has no Living Spec Changes table"), "REL-051 the table is required");

            var empty = Folder("014-empty-table", spec: Spec("Draft"));
            Assert.True(FolderProblems(empty, Known).Contains("014-empty-table: the Living Spec Changes table names no requirement"),
                        "REL-051 the table names at least one requirement");

            var unknown = Folder("015-unknown-id", spec: Spec("Draft", "FENCE-070", "XYZQ-999"));
            Assert.True(FolderProblems(unknown, Known).SequenceEqual(new[] { "015-unknown-id: XYZQ-999 isn't defined in docs/specs" }),
                        "REL-051 every requirement in the table is defined in docs/specs");
        }

        [Fact]
        public void An_implemented_spec_has_every_task_ticked()
        {
            var open = Folder("016-open-task", tasks: "- [x] T001 Done\n- [ ] T002 Not done\n");
            Assert.True(FolderProblems(open, Known).Contains("016-open-task: the spec says Implemented but tasks.md has an unticked task"),
                        "REL-051 an implemented spec has no unticked task");
            var draft = Folder("017-draft", spec: Spec("Draft", "ORG-012"), tasks: "- [ ] T001 To do\n");
            Assert.True(FolderProblems(draft, Known).Count == 0, "REL-051 a draft may have open tasks");
        }

        [Fact]
        public void A_planned_spec_has_nothing_left_to_clarify()
        {
            var spec = Spec("Draft", "DESK-095").Replace("- **FR-001**: thing", "- **FR-001**: thing [NEEDS CLARIFICATION: which?]");
            var planned = Folder("018-unclear", spec: spec);
            Assert.True(FolderProblems(planned, Known).Contains("018-unclear: planned, but spec.md still has a [NEEDS CLARIFICATION marker"),
                        "REL-051 a planned spec has no [NEEDS CLARIFICATION marker");
            var quoted = Folder("019-quoted", spec: Spec("Draft", "DESK-095").Replace("- **FR-001**: thing", "- **FR-001**: no `[NEEDS CLARIFICATION` marker survives"));
            Assert.True(FolderProblems(quoted, Known).Count == 0, "REL-051 a marker quoted in a code span doesn't count");
        }

        [Fact]
        public void A_retired_requirement_still_counts_as_defined()
        {
            var living = Directory.CreateDirectory(Path.Combine(_dir, "living")).FullName;
            File.WriteAllText(Path.Combine(living, "README.md"), "- **NOT-001** the index isn't an area\n");
            File.WriteAllText(Path.Combine(living, "fences.md"),
                "# Fences (FENCE)\n\n## A\n- **FENCE-001** Live.\n- ~~**FENCE-002**~~ Retired in 1.18.0, replaced by FENCE-001.\n");
            var ids = DefinedIds(living);
            Assert.True(ids.SetEquals(new[] { "FENCE-001", "FENCE-002" }), "REL-051 defined and retired IDs count, the index doesn't: " + string.Join(",", ids));
        }

        [Fact]
        public void Every_feature_folder_in_the_repo_is_complete()
        {
            var root = CfgSpecKit.RepoRoot();
            var defined = DefinedIds(Path.Combine(root, "docs", "specs"));
            var specs = Path.Combine(root, "specs");
            var folders = Directory.Exists(specs) ? Directory.GetDirectories(specs) : Array.Empty<string>();
            Assert.True(folders.Length > 0, "REL-051 the repo has feature folders");
            var problems = folders.SelectMany(f => FolderProblems(f, defined)).ToList();
            Assert.True(problems.Count == 0, "REL-051 every feature folder is complete:\n" + string.Join("\n", problems));
        }

        // ----- The CI gates -----

        [Fact]
        public void CI_runs_the_strict_spec_check_before_building()
        {
            var steps = RelSpecWorkflow.Steps("build");
            int check = steps.FindIndex(s => s.Name == "Spec coverage");
            int restore = steps.FindIndex(s => s.Name == "Restore");
            Assert.True(check >= 0 && check < restore, "REL-050 the spec check runs before anything is built");
            var text = steps[check].Text;
            Assert.True(text.Contains("if: matrix.arch == 'x64'"), "REL-050 in the x64 build");
            Assert.True(text.Contains("https://raw.githubusercontent.com/DTM-Mods/.github/main/ci/$f") &&
                        text.Contains("spec_coverage.py american_english.py"), "REL-050 both scripts come from DTM-Mods/.github");
            Assert.True(text.Contains("spec_coverage.py --strict"), "REL-050 strict, so anything untested fails the build");
            var local = CfgSpecKit.ReadRepoFile(@"tools\spec-check.ps1");
            Assert.True(local.Contains("raw.githubusercontent.com/DTM-Mods/.github/main/ci/$f") && local.Contains("'--strict'"),
                        "REL-050 tools/spec-check.ps1 runs the same strict check");
        }

        [Fact]
        public void A_pull_request_that_changes_the_app_needs_a_feature_folder()
        {
            var steps = RelSpecWorkflow.Steps("build");
            var checkout = steps.First(s => s.Name.StartsWith("actions/checkout", StringComparison.Ordinal)).Text;
            Assert.True(Regex.IsMatch(checkout, @"fetch-depth:\s*2"), "REL-052 the checkout has the pull request's base as parent");

            var gate = steps.FirstOrDefault(s => s.Name == "Spec Kit feature folder").Text;
            Assert.True(gate != null, "REL-052 the build has a Spec Kit feature folder step");
            Assert.True(gate!.Contains("github.event_name == 'pull_request'"), "REL-052 it runs on pull requests");
            Assert.True(gate.Contains("git diff --name-only HEAD^1 HEAD"), "REL-052 it looks at what the pull request changes");
            Assert.True(gate.Contains("'^(Pickets|Pickets\\.Installer)/'"), "REL-052 app changes are files under Pickets/ or Pickets.Installer/");
            Assert.True(gate.Contains("'^specs/[0-9]{3}-[^/]+/'"), "REL-052 a feature folder is specs/NNN-name/");
            Assert.True(gate.Contains("This pull request changes the app but has no Spec Kit feature folder"), "REL-052 the message");
            Assert.True(gate.Contains("exit 1"), "REL-052 and the build fails");
        }
        [Fact]
        public void CI_and_the_local_check_scan_the_app_for_British_English()
        {
            var steps = RelSpecWorkflow.Steps("build");
            int spec = steps.FindIndex(s => s.Name == "Spec coverage");
            int scan = steps.FindIndex(s => s.Name == "American English in the app");
            Assert.True(scan > spec && spec >= 0, "REL-053 the scan runs after the spec check fetched the script");
            var text = steps[scan].Text;
            Assert.True(text.Contains("if: matrix.arch == 'x64'"), "REL-053 in the x64 build");
            const string files = "python .dtm-ci/american_english.py $(git ls-files 'Pickets/*.cs' 'Pickets/*.xaml' 'Pickets.Installer/*.wxs' 'site/*.html' 'tests/*.cs')";
            Assert.True(text.Contains(files), "REL-053 over the app's C# and XAML, the installer, the website and the tests");
            var local = CfgSpecKit.ReadRepoFile(@"tools\spec-check.ps1");
            Assert.True(local.Contains("american_english.py") && local.Contains("git ls-files -- 'Pickets/*.cs' 'Pickets/*.xaml' 'Pickets.Installer/*.wxs' 'site/*.html' 'tests/*.cs'"),
                        "REL-053 tools/spec-check.ps1 runs the same scan");
        }

        [Fact]
        public void The_script_downloads_are_tried_again_before_the_check_fails()
        {
            var step = RelSpecWorkflow.Steps("build").First(s => s.Name == "Spec coverage").Text;
            var curl = Regex.Match(step, @"^\s*curl [^\n]*$", RegexOptions.Multiline).Value;
            Assert.True(curl.Contains("raw.githubusercontent.com"), "REL-054 the curl line that downloads the scripts: " + step);
            Assert.True(Regex.IsMatch(curl, @"--retry 5\b") && Regex.IsMatch(curl, @"--retry-delay 5\b") && curl.Contains("--retry-all-errors"),
                        "REL-054 CI's curl retries on any error, 5 times, 5 seconds apart: " + curl);
            Assert.True(curl.Contains("--ssl-no-revoke"), "REL-054 CI's curl skips the Windows certificate revocation lookup: " + curl);

            var local = CfgSpecKit.ReadRepoFile(@"tools\spec-check.ps1").Replace("\r\n", "\n");
            var tries = Regex.Match(local, @"for \(\$attempt = 1; \$attempt -le 3\b");
            Assert.True(tries.Success, "REL-054 tools/spec-check.ps1 tries each script 3 times");
            int pause = local.IndexOf("Start-Sleep -Seconds 5", StringComparison.Ordinal);
            int download = local.IndexOf("Invoke-WebRequest", StringComparison.Ordinal);
            int cached = local.IndexOf("Offline: using the cached $f", StringComparison.Ordinal);
            Assert.True(tries.Index < pause && pause < cached, "REL-054 the tries are 5 seconds apart");
            Assert.True(tries.Index < download && download < cached, "REL-054 the cached copy only comes in after the tries");
        }
    }
}
