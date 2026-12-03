# Implementation Plan: Spec Kit gates in CI

**Branch**: `008-spec-kit-gates` | **Date**: 2026-12-03 | **Spec**: [spec.md](spec.md)

**Input**: Feature specification from `/specs/008-spec-kit-gates/spec.md`

## Summary

Put every spec-driven gate into the living spec (REL-050 for the existing strict spec check) and add two new ones:
a unit test that checks every `specs/NNN-name/` folder (REL-051), and a CI step that fails a pull request changing
`Pickets/` or `Pickets.Installer/` without touching a feature folder (REL-052).

## Technical Context

**Language/Version**: C# 12 on .NET 8 (tests); bash in GitHub Actions (the pull request step)

**Primary Dependencies**: xUnit; `actions/checkout` (needs `fetch-depth: 2` so a pull request's merge commit has its
base as first parent)

**Storage**: N/A

**Testing**: unit tests in `tests/Pickets.Tests/Specs/ReleaseSpecTests.cs` style: read repo files as text (the
`CfgSpecKit.RepoRoot()` helper finds the repo)

**Target Platform**: GitHub Actions `windows-latest`

**Project Type**: desktop app (the gates are repo tooling)

**Performance Goals**: the checks add seconds, not minutes

**Constraints**: no new tools or packages; no network beyond what CI already fetches

**Scale/Scope**: one test file, one workflow step, one checkout option, three requirements

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

- **I. Living spec**: REL-050, REL-051, REL-052 written first. Pass.
- **II. Spec Kit flow**: this folder; the feature enforces principle II itself. Pass.
- **III. Test-first, cited**: REL-051 is the test itself and is shown failing on a broken folder; REL-050 and REL-052
  get tests that read build.yml and fail when the step is missing or changed. Pass.
- **IV. User's files**: not touched. Pass.
- **V. Private and quiet**: no new network calls. Pass.
- **VI. Accessible and clear**: the CI error says what's missing and where the rules are. Pass.
- **VII. Simple**: no new project or dependency. Pass.

## Project Structure

### Documentation (this feature)

```text
specs/008-spec-kit-gates/
├── spec.md
├── checklists/requirements.md
├── plan.md              # This file
└── tasks.md
```

### Source Code (repository root)

```text
.github/workflows/build.yml                      # checkout fetch-depth 2; pull request feature-folder step
docs/specs/release.md                            # REL-050..052
tests/Pickets.Tests/Specs/SpecKitSpecTests.cs    # REL-050..052 tests
```

**Structure Decision**: existing layout; one new test file.

## Complexity Tracking

None.
