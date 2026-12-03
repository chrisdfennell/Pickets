# Implementation Plan: Folders in the drop menu

**Branch**: `011-drop-menu-folders` | **Date**: 2026-12-03 | **Spec**: [spec.md](spec.md)

**Input**: Feature specification from `/specs/011-drop-menu-folders/spec.md`

## Summary

`PromptOffDesktopDrop` in `Pickets/FenceWindow.xaml.cs` splits the dropped paths into files and folders. The Move
entry is built from the files only (and left out when there are none) and moves only them; a disabled entry with the
folder note follows it when there are folders. `CompleteOffDesktopDrop` keeps skipping folders for Move, so a direct
call stays safe.

## Technical Context

**Language/Version**: C# 12 on .NET 8

**Primary Dependencies**: WPF; no third-party packages

**Storage**: N/A

**Testing**: xUnit UI tests in `tests/Pickets.UiTests/Specs/ItemSpecUiTests.cs` (the drop menu is read from the
fence's `_dropMenu`)

**Target Platform**: Windows 10/11, x64 and arm64

**Project Type**: desktop app

**Performance Goals**: N/A

**Constraints**: Create a shortcut and Cancel unchanged

**Scale/Scope**: one method

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

- **I. Living spec**: ITEM-044 changed, ITEM-049 new, written first. Pass.
- **II. Spec Kit flow**: this folder. Pass.
- **III. Test-first, cited**: a test for mixed and folder-only drops fails before the change. Pass.
- **IV. User's files**: folders still never move; files move only when the user picks Move. Pass.
- **V**: no effect. Pass.
- **VI. Accessible and clear**: the user is told before choosing; a disabled menu entry is read by screen readers.
  Pass.
- **VII. Simple**: no new types. Pass.

## Project Structure

### Documentation (this feature)

```text
specs/011-drop-menu-folders/
├── spec.md
├── checklists/requirements.md
├── plan.md              # This file
└── tasks.md
```

### Source Code (repository root)

```text
Pickets/FenceWindow.xaml.cs                       # PromptOffDesktopDrop
docs/specs/items.md                               # ITEM-044, ITEM-049
tests/Pickets.UiTests/Specs/ItemSpecUiTests.cs    # ITEM-044, ITEM-049
```

**Structure Decision**: existing files only.

## Complexity Tracking

None.
