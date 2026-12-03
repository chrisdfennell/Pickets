# Implementation Plan: Layout details say "1 fence", not "1 fences"

**Branch**: `fix/spec-bugs` | **Date**: 2026-12-03 | **Spec**: [spec.md](spec.md)

**Input**: Feature specification from `/specs/006-layout-fence-count-wording/spec.md`

**Note**: Written after the fact. The change was made and committed as a1217dc before Pickets adopted Spec Kit.

## Summary

`MainWindow.RefreshLayouts` built the details with `$"{s.Fences.Count} fences"`. A new
`LayoutSnapshots.FenceCount(n)` returns "1 fence" for one and "<n> fences" otherwise, and the list uses it. The UI
test's expected text for a one-fence automatic layout changes from "1 fences" to "1 fence".

## Technical Context

**Language/Version**: C# 12 on .NET 8 (`net8.0-windows`)

**Primary Dependencies**: WPF with a little WinForms; no third-party packages in the app

**Storage**: `config.json` in `%AppData%\Pickets` with `config.json.bak`; saved layouts in the layouts folder are
read, not changed

**Testing**: xUnit: `tests/Pickets.Tests` (unit) and `tests/Pickets.UiTests` (real windows)

**Target Platform**: Windows 10 and 11, x64 and arm64

**Project Type**: desktop app

**Performance Goals**: none new

**Constraints**: the layouts list's UI test runs in the sandbox, never in `%AppData%\Pickets`

**Scale/Scope**: 2 source files, 1 living spec area (LAYOUT), 2 test files

## Constitution Check

| Principle | Check | Result |
|-----------|-------|--------|
| I. Living spec is the source of truth | LAYOUT-004 changed in `docs/specs/layouts.md` | Pass |
| II. Every change goes through Spec Kit | Made before Spec Kit was adopted; this folder is its record | Recorded after the fact |
| III. Test-first, tests name what they check | `LayoutSpecTests.The_layout_details_count_fences_in_plain_english` (1, 2, 0) cites LAYOUT-004 above its `Assert.Equal`; `LayoutSpecUiTests.Saving_listing_restoring_and_deleting_layouts` now expects "1 fence" | Pass |
| IV. The user's files and desktop come first | Text only; no file touched | Pass |
| V. Private and quiet | No network, nothing new runs | Pass |
| VI. Accessible and clear | Correct English in text people read (and screen readers announce) | Pass |
| VII. Simple | One static helper in the existing `LayoutSnapshots` | Pass |

## Project Structure

### Documentation (this feature)

```text
specs/006-layout-fence-count-wording/
├── spec.md
├── checklists/
│   └── requirements.md
├── plan.md              # This file
└── tasks.md
```

No research.md, data-model.md, quickstart.md or contracts/: a small fix with no open questions and no new data.

### Source Code (repository root)

```text
Pickets/
├── MainWindow.Hub.cs             # RefreshLayouts
└── Services/
    └── LayoutSnapshots.cs        # FenceCount
docs/specs/layouts.md             # LAYOUT-004
tests/Pickets.Tests/Specs/LayoutSpecTests.cs
tests/Pickets.UiTests/Specs/LayoutSpecUiTests.cs
```

**Structure Decision**: The existing single WPF app; the wording moves into `LayoutSnapshots.FenceCount` so a unit
test checks it without opening the Settings window.

## Complexity Tracking

No Constitution Check violations to justify.
