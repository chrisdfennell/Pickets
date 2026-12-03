# Implementation Plan: The Search tile's name follows its hint

**Branch**: `026-search-tile-name-follows` | **Date**: 2026-12-03 | **Spec**: [spec.md](spec.md)

**Input**: Feature specification from `/specs/026-search-tile-name-follows/spec.md`

## Summary

`Accessibility.NameControls` names buttons once, at startup, from their words. `RefreshHome` changes the Search tile's
hint later. Add `Accessibility.NameFromWords(ButtonBase)` (the same rule as at startup) and call it on the tile,
now named `SearchTile`, right after its hint changes.

## Technical Context

**Language/Version**: C# 12 on .NET 8

**Primary Dependencies**: WPF UI Automation

**Storage**: N/A

**Testing**: the sandboxed UI test `Settings_apply_right_away` in `tests/Pickets.UiTests/Specs/AppSpecUiTests.cs`
(turn "Use global shortcuts" on, read the tile's name on Home)

**Target Platform**: Windows 10/11, x64 and arm64

**Project Type**: desktop app

**Performance Goals**: N/A

**Constraints**: other buttons' names unchanged

**Scale/Scope**: one helper, one call, one x:Name

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

- **I. Living spec**: A11Y-036 written first. Pass.
- **II. Spec Kit flow**: this folder. Pass.
- **III. Test-first, cited**: the UI test fails first. Pass.
- **IV–V**: no effect. Pass.
- **VI. Accessible and clear**: the fix. Pass.
- **VII. Simple**: reuses the startup rule. Pass.

## Project Structure

### Documentation (this feature)

```text
specs/026-search-tile-name-follows/
├── spec.md
├── checklists/requirements.md
├── plan.md              # This file
└── tasks.md
```

### Source Code (repository root)

```text
Pickets/Services/Accessibility.cs                  # NameFromWords
Pickets/MainWindow.xaml, MainWindow.Hub.cs         # SearchTile, call after the hint changes
docs/specs/access.md                               # A11Y-036
tests/Pickets.UiTests/Specs/AppSpecUiTests.cs      # A11Y-036
```

**Structure Decision**: existing files only.

## Complexity Tracking

None.
