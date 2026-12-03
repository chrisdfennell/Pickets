# Implementation Plan: Curly quotes in the drop menu

**Branch**: `010-drop-menu-curly-quotes` | **Date**: 2026-12-03 | **Spec**: [spec.md](spec.md)

**Input**: Feature specification from `/specs/010-drop-menu-curly-quotes/spec.md`

## Summary

`PromptOffDesktopDrop` in `Pickets/FenceWindow.xaml.cs` builds `\"name\"`; use “name” like the rest of the app.

## Technical Context

**Language/Version**: C# 12 on .NET 8

**Primary Dependencies**: WPF; no third-party packages

**Storage**: N/A

**Testing**: xUnit UI test `Files_from_elsewhere_ask_whether_to_move_them_or_link_them` in
`tests/Pickets.UiTests/Specs/ItemSpecUiTests.cs`

**Target Platform**: Windows 10/11, x64 and arm64

**Project Type**: desktop app

**Performance Goals**: N/A

**Constraints**: none

**Scale/Scope**: one string

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

- **I. Living spec**: ITEM-044 rewritten first. Pass.
- **II. Spec Kit flow**: this folder. Pass.
- **III. Test-first, cited**: the ITEM-044 assertion expects curly quotes and fails before the change. Pass.
- **IV–V**: no effect. Pass.
- **VI. Accessible and clear**: consistent text. Pass.
- **VII. Simple**: one string. Pass.

## Project Structure

### Documentation (this feature)

```text
specs/010-drop-menu-curly-quotes/
├── spec.md
├── checklists/requirements.md
├── plan.md              # This file
└── tasks.md
```

### Source Code (repository root)

```text
Pickets/FenceWindow.xaml.cs                       # PromptOffDesktopDrop
docs/specs/items.md                               # ITEM-044
tests/Pickets.UiTests/Specs/ItemSpecUiTests.cs    # ITEM-044
```

**Structure Decision**: existing files only.

## Complexity Tracking

None.
