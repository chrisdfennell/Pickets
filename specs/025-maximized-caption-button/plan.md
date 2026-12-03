# Implementation Plan: The caption button is right when the window opens maximized

**Branch**: `025-maximized-caption-button` | **Date**: 2026-12-03 | **Spec**: [spec.md](spec.md)

**Input**: Feature specification from `/specs/025-maximized-caption-button/spec.md`

## Summary

`InitHub` in `Pickets/MainWindow.Hub.cs` updates the caption button and margin in a `StateChanged` handler, which
doesn't run for the state the window opens in (set by `RestoreWindowPlacement`). Move the update into
`ApplyWindowStateLook()`, call it from the handler and once after `RestoreWindowPlacement()`.

## Technical Context

**Language/Version**: C# 12 on .NET 8

**Primary Dependencies**: WPF

**Storage**: `MainMaximized` (unchanged)

**Testing**: the sandboxed UI test `Hiding_to_the_tray_and_starting_again_brings_the_window_back` in
`tests/Pickets.UiTests/Specs/AppSpecUiTests.cs`, which already opens maximized

**Target Platform**: Windows 10/11, x64 and arm64

**Project Type**: desktop app

**Performance Goals**: N/A

**Constraints**: none

**Scale/Scope**: one method

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

- **I. Living spec**: APP-002 rewritten first. Pass.
- **II. Spec Kit flow**: this folder. Pass.
- **III. Test-first, cited**: the UI test checks `Restore` right after opening maximized and fails first. Pass.
- **IV–V**: no effect. Pass.
- **VI. Accessible and clear**: the screen-reader name is right. Pass.
- **VII. Simple**: one method. Pass.

## Project Structure

### Documentation (this feature)

```text
specs/025-maximized-caption-button/
├── spec.md
├── checklists/requirements.md
├── plan.md              # This file
└── tasks.md
```

### Source Code (repository root)

```text
Pickets/MainWindow.Hub.cs                          # ApplyWindowStateLook
docs/specs/app.md                                  # APP-002
tests/Pickets.UiTests/Specs/AppSpecUiTests.cs      # APP-002
```

**Structure Decision**: existing files only.

## Complexity Tracking

None.
