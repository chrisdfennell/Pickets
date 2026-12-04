# Implementation Plan: The desktop lasso selects only tiles you can see

**Branch**: `032-lasso-visible-tiles` | **Date**: 2026-12-04 | **Spec**: [spec.md](spec.md)

**Input**: Feature specification from `/specs/032-lasso-visible-tiles/spec.md`

## Summary

`SelectItemsInScreenRectPx` in `Pickets/FenceWindow.xaml.cs` tests each tile's whole screen rectangle against the
lasso, with no clipping: tiles scrolled out of view, and the tiles of a rolled-up fence (whose scroll area is
collapsed but keeps its old layout), are selected. Cut each tile's rectangle to the scroll area's viewport on
screen (and the window), in a static `LassoTouchesTile` that unit tests can call, and treat every tile as untouched
while the scroll area isn't visible.

## Technical Context

**Language/Version**: C# 12 on .NET 8

**Primary Dependencies**: WPF

**Storage**: none

**Testing**: unit test of `LassoTouchesTile` in `tests/Pickets.Tests/Specs/DesktopSpecTests.cs`; a UI test on a real
fence (scrolled and rolled up) in `tests/Pickets.UiTests/Specs/DesktopSpecUiTests.cs`

**Target Platform**: Windows 10/11, x64 and arm64

**Project Type**: desktop app

**Performance Goals**: N/A (one extra rectangle per fence per mouse move)

**Constraints**: none

**Scale/Scope**: one method and a helper

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

- **I. Living spec**: DESK-082 sharpened first. Pass.
- **II. Spec Kit flow**: this folder. Pass.
- **III. Test-first, cited**: the unit and UI tests cite DESK-082 and fail first. Pass.
- **IV. The user's files come first**: the fix keeps hidden files out of Delete. Pass.
- **V–VI**: no effect. Pass.
- **VII. Simple**: one helper. Pass.

## Project Structure

### Documentation (this feature)

```text
specs/032-lasso-visible-tiles/
├── spec.md
├── checklists/requirements.md
├── plan.md              # This file
└── tasks.md
```

### Source Code (repository root)

```text
Pickets/FenceWindow.xaml.cs                         # SelectItemsInScreenRectPx, LassoTouchesTile
docs/specs/desktop.md                               # DESK-082
tests/Pickets.Tests/Specs/DesktopSpecTests.cs       # DESK-082
tests/Pickets.UiTests/Specs/DesktopSpecUiTests.cs   # DESK-082
```

**Structure Decision**: existing files only.

## Complexity Tracking

None.
