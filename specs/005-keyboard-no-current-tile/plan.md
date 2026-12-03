# Implementation Plan: Activating a fence with nothing selected makes no tile current

**Branch**: `fix/spec-bugs` | **Date**: 2026-12-03 | **Spec**: [spec.md](spec.md)

**Input**: Feature specification from `/specs/005-keyboard-no-current-tile/spec.md`

**Note**: Written after the fact. The change was made and committed as 80c1622 before Pickets adopted Spec Kit.

## Summary

`FenceWindow.FocusCurrentTile()` runs when a fence is activated (the `Activated` handler, F6's `FocusNextFence`, and
`MainWindow.Undo`). With no current tile it set `_cursorIndex` to the first selected tile or, with none, to 0, so tile
0 became current: the first Down moved a row from it and Space's Quick Look fell back to it. Now it focuses the
selected tile (or the first tile's element, so a screen reader has something to read) and sets `_cursorIndex` to the
selected index, which stays -1 when nothing is selected.

## Technical Context

**Language/Version**: C# 12 on .NET 8 (`net8.0-windows`)

**Primary Dependencies**: WPF with a little WinForms; no third-party packages in the app

**Storage**: `config.json` in `%AppData%\Pickets` with `config.json.bak`; not touched (the current tile isn't saved)

**Testing**: xUnit: `tests/Pickets.Tests` (unit) and `tests/Pickets.UiTests` (real windows)

**Target Platform**: Windows 10 and 11, x64 and arm64

**Project Type**: desktop app

**Performance Goals**: none new

**Constraints**: keyboard focus needs a real window, so the test is a UI test (temp folder, no desktop)

**Scale/Scope**: 1 source file, 1 living spec area (ITEM), 1 UI test file

## Constitution Check

| Principle | Check | Result |
|-----------|-------|--------|
| I. Living spec is the source of truth | ITEM-118 added in `docs/specs/items.md` | Pass |
| II. Every change goes through Spec Kit | Made before Spec Kit was adopted; this folder is its record | Recorded after the fact |
| III. Test-first, tests name what they check | `ItemSpecUiTests.Activating_a_fence_with_nothing_selected_makes_no_tile_current` cites ITEM-118 at real assertions; the Space part got its own ITEM-118 assertion afterwards (Space after activating opens no Quick Look; seen failing with the fix undone) | Pass |
| IV. The user's files and desktop come first | Focus only; no file touched | Pass |
| V. Private and quiet | No network, nothing new runs | Pass |
| VI. Accessible and clear | Keyboard focus still lands on a tile element so screen readers read something; the keyboard does what the user asks | Pass |
| VII. Simple | A few lines in an existing method | Pass |

## Project Structure

### Documentation (this feature)

```text
specs/005-keyboard-no-current-tile/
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
└── FenceWindow.xaml.cs           # FocusCurrentTile
docs/specs/items.md               # ITEM-118
tests/Pickets.UiTests/Specs/ItemSpecUiTests.cs
```

**Structure Decision**: The existing single WPF app; the fix stays in `FocusCurrentTile`, which every activation path
already calls.

## Complexity Tracking

No Constitution Check violations to justify.
