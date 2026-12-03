# Implementation Plan: American English in the app

**Branch**: `015-american-english-in-the-app` | **Date**: 2026-12-03 | **Spec**: [spec.md](spec.md)

**Input**: Feature specification from `/specs/015-american-english-in-the-app/spec.md`

## Summary

Fix the British spellings `american_english.py` finds in the repo's code: two user-facing strings
(`ReportDeleteFailures` in `FenceWindow.xaml.cs`, the "Add a tile" hint in `MainWindow.xaml`), comments in
`FenceWindow.xaml.cs`, `FenceWindow.Monitor.cs`, `MainWindow.Monitor.cs`, `RecycleBin.cs`, and the test code
(`labelled`, the test name `Network_paths_are_recognised`). Then add a CI step after "Spec coverage" that runs the
same script on the tracked source files, and the same scan to `tools/spec-check.ps1`.

## Technical Context

**Language/Version**: C# 12 on .NET 8; bash and PowerShell for the checks

**Primary Dependencies**: DTM-Mods/.github `ci/american_english.py` (already fetched by CI and the local script)

**Storage**: N/A

**Testing**: UI test for ITEM-094 (full message); unit tests reading MainWindow.xaml (MON-177) and build.yml /
tools/spec-check.ps1 (REL-053)

**Target Platform**: Windows 10/11, GitHub Actions windows-latest

**Project Type**: desktop app

**Performance Goals**: the scan takes about a second

**Constraints**: no identifiers stored in config.json change

**Scale/Scope**: about a dozen lines plus one CI step

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

- **I. Living spec**: ITEM-094, MON-177, REL-053 written first. Pass.
- **II. Spec Kit flow**: this folder. Pass.
- **III. Test-first, cited**: the three tests fail first. Pass.
- **IV–V**: no effect. Pass.
- **VI. Accessible and clear**: this is principle VI's American English rule, now enforced in the code too. Pass.
- **VII. Simple**: reuses the existing script. Pass.

## Project Structure

### Documentation (this feature)

```text
specs/015-american-english-in-the-app/
├── spec.md
├── checklists/requirements.md
├── plan.md              # This file
└── tasks.md
```

### Source Code (repository root)

```text
Pickets/FenceWindow.xaml.cs, FenceWindow.Monitor.cs, MainWindow.xaml, MainWindow.Monitor.cs, Services/RecycleBin.cs
tests/Pickets.UiTests/FenceWindowTests.cs, tests/Pickets.Tests/BugHuntTests.cs        # names in tests
.github/workflows/build.yml, tools/spec-check.ps1                                    # the scan
docs/specs/items.md, monitor.md, release.md                                          # ITEM-094, MON-177, REL-053
tests/Pickets.UiTests/Specs/ItemSpecUiTests.cs, tests/Pickets.Tests/Specs/MonitorSpecTests.cs,
tests/Pickets.Tests/Specs/SpecKitSpecTests.cs                                        # the tests
```

**Structure Decision**: existing files only.

## Complexity Tracking

None.
