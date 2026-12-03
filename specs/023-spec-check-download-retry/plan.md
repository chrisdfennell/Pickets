# Implementation Plan: The spec check survives a network hiccup

**Branch**: `023-spec-check-download-retry` | **Date**: 2026-12-03 | **Spec**: [spec.md](spec.md)

**Input**: Feature specification from `/specs/023-spec-check-download-retry/spec.md`

## Summary

Add REL-054 to the "Spec-driven gates" section. In the "Spec coverage" step of `.github/workflows/build.yml`, give
the curl that fetches `spec_coverage.py` and `american_english.py` `--retry 5 --retry-delay 5 --retry-all-errors
--ssl-no-revoke`. In `tools/spec-check.ps1`, wrap the `Invoke-WebRequest` in a loop of 3 tries with
`Start-Sleep -Seconds 5` between them; the cached-copy fallback and its messages stay as they are, after the loop.

## Technical Context

**Language/Version**: bash (Git Bash on `windows-latest`) and PowerShell 7; C# 12 on .NET 8 for the tests

**Primary Dependencies**: curl 7.71+ (`--retry-all-errors`); Windows schannel (`--ssl-no-revoke`)

**Storage**: N/A (the downloads land in the git-ignored `.dtm-ci/`)

**Testing**: unit test in `tests/Pickets.Tests/Specs/SpecKitSpecTests.cs` reading build.yml through
`RelSpecWorkflow` and `tools/spec-check.ps1` as text, like the REL-050 test

**Target Platform**: GitHub Actions `windows-latest`; contributors' Windows PCs

**Project Type**: desktop app (this is repo tooling)

**Performance Goals**: no cost when the first try works; at most 25 seconds of waiting per file in CI when it
doesn't

**Constraints**: no network in tests; the REL-050 and REL-053 tests keep passing unchanged

**Scale/Scope**: one curl line, one loop, one requirement, one test

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

- **I. Living spec**: REL-054 written first, word for word from the table. Pass.
- **II. Spec Kit flow**: this folder. Pass.
- **III. Test-first, cited**: the REL-054 test reads the curl line and the script loop and fails on the current
  files; seen failing before the change. Pass.
- **IV. User's files**: not touched. Pass.
- **V. Private and quiet**: same two downloads from the same place, only retried; the app makes no new call. Pass.
- **VI. Accessible and clear**: the local messages stay the same. Pass.
- **VII. Simple**: curl options and a three-line loop; no new tool. Pass.

## Project Structure

### Documentation (this feature)

```text
specs/023-spec-check-download-retry/
├── spec.md
├── checklists/requirements.md
├── plan.md              # This file
└── tasks.md
```

### Source Code (repository root)

```text
.github/workflows/build.yml                      # curl retry options in "Spec coverage"
tools/spec-check.ps1                             # 3 tries before the cached copy
docs/specs/release.md                            # REL-054
tests/Pickets.Tests/Specs/SpecKitSpecTests.cs    # REL-054 test
```

**Structure Decision**: existing files only.

## Complexity Tracking

None.
