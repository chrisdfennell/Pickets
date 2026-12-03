# Implementation Plan: Fit to contents shrinks a fence, not only grows it

**Branch**: `fix/spec-bugs` | **Date**: 2026-12-03 | **Spec**: [spec.md](spec.md)

**Input**: Feature specification from `/specs/004-fit-to-contents-shrinks/spec.md`

**Note**: Written after the fact. The change was made and committed as 6619fb9 before Pickets adopted Spec Kit.

## Summary

`FenceWindow.FittedHeight()`, used by both Fit to contents and Keep fitted to contents, measured the tiles with
`Items.ActualHeight` (and `MonitorItems.ActualHeight` for system monitors). The scroll area stretches that panel to
fill the fence, so the wanted height was never less than the current one. It now uses `DesiredSize.Height`, the
tiles' own height measured without a height limit. The same commit re-indents the whole `FenceSpecUiTests` class
inside its namespace block (whitespace only, about 900 lines) while adding the two new UI tests.

## Technical Context

**Language/Version**: C# 12 on .NET 8 (`net8.0-windows`)

**Primary Dependencies**: WPF with a little WinForms; no third-party packages in the app

**Storage**: `config.json` in `%AppData%\Pickets` with `config.json.bak`; the fitted height is saved as the fence's
height, as before; `AutoHeight` is unchanged

**Testing**: xUnit: `tests/Pickets.Tests` (unit) and `tests/Pickets.UiTests` (real windows)

**Target Platform**: Windows 10 and 11, x64 and arm64

**Project Type**: desktop app

**Performance Goals**: none new; one layout pass per fit, as before

**Constraints**: the measurement needs real WPF layout, so the tests are UI tests with real fence windows (no desktop
access, temp folders only)

**Scale/Scope**: 1 source file (2 lines), 1 living spec area (FENCE), 1 UI test file

## Constitution Check

| Principle | Check | Result |
|-----------|-------|--------|
| I. Living spec is the source of truth | FENCE-070 and FENCE-072 changed in `docs/specs/fences.md` | Pass |
| II. Every change goes through Spec Kit | Made before Spec Kit was adopted; this folder is its record | Recorded after the fact |
| III. Test-first, tests name what they check | `FenceSpecUiTests.Fit_to_contents_shrinks_a_fence_with_room_to_spare_and_fitting_twice_changes_nothing` (FENCE-070) and `Keep_fitted_shrinks_when_the_tiles_need_less_room` (FENCE-072) cite the IDs at real assertions; UI tests because only real layout shows the bug | Pass |
| IV. The user's files and desktop come first | Only a fence's height changes; tests use temp files | Pass |
| V. Private and quiet | No network, nothing new runs | Pass |
| VI. Accessible and clear | No UI text changed | Pass |
| VII. Simple | Two expressions changed in an existing method | Pass |

## Project Structure

### Documentation (this feature)

```text
specs/004-fit-to-contents-shrinks/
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
└── FenceWindow.xaml.cs           # FittedHeight
docs/specs/fences.md              # FENCE-070, FENCE-072
tests/Pickets.UiTests/Specs/FenceSpecUiTests.cs
```

**Structure Decision**: The existing single WPF app; the fix stays in `FittedHeight`, which both menu items share.

## Complexity Tracking

No Constitution Check violations to justify.
