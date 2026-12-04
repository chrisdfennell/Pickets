# Implementation Plan: Clicking a fence's scrollbar keeps the selection

**Branch**: `033-scrollbar-click-keeps-selection` | **Date**: 2026-12-04 | **Spec**: [spec.md](spec.md)

**Input**: Feature specification from `/specs/033-scrollbar-click-keeps-selection/spec.md`

## Summary

`Scroller_PreviewMouseLeftButtonDown` in `Pickets/FenceWindow.xaml.cs` tunnels through the scroll area before its
scrollbar gets the press. It finds no tile under the press, so it clears every fence's selection (`SelectOnly(null)`),
starts the rubber band and captures the mouse. Return early when the press lands on the scrollbar (a `ScrollBar`
among the press target's visual ancestors).

## Technical Context

**Language/Version**: C# 12 on .NET 8

**Primary Dependencies**: WPF

**Storage**: none

**Testing**: a UI test in `tests/Pickets.UiTests/Specs/ItemSpecUiTests.cs`: the scrollbar exists only in a real
fence's template, so the press is raised on the real thumb of a shown fence

**Target Platform**: Windows 10/11, x64 and arm64

**Project Type**: desktop app

**Performance Goals**: N/A

**Constraints**: none

**Scale/Scope**: one check in one handler

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

- **I. Living spec**: ITEM-037 added first. Pass.
- **II. Spec Kit flow**: this folder. Pass.
- **III. Test-first, cited**: the UI test cites ITEM-037 and fails first; a real window is needed for the template's
  scrollbar. Pass.
- **IV. The user's files come first**: no stray selection for Delete to act on. Pass.
- **V–VI**: no effect. Pass.
- **VII. Simple**: one check. Pass.

## Project Structure

### Documentation (this feature)

```text
specs/033-scrollbar-click-keeps-selection/
├── spec.md
├── checklists/requirements.md
├── plan.md              # This file
└── tasks.md
```

### Source Code (repository root)

```text
Pickets/FenceWindow.xaml.cs                       # Scroller_PreviewMouseLeftButtonDown
docs/specs/items.md                               # ITEM-037 (Selection)
tests/Pickets.UiTests/Specs/ItemSpecUiTests.cs    # ITEM-037
```

**Structure Decision**: existing files only.

## Complexity Tracking

None.
