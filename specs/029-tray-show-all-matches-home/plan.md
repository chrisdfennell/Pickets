# Implementation Plan: Show All Fences does the same everywhere

**Branch**: `029-tray-show-all-matches-home` | **Date**: 2026-12-03 | **Spec**: [spec.md](spec.md)

**Input**: Feature specification from `/specs/029-tray-show-all-matches-home/spec.md`

## Summary

`ShowAll_Click` in `Pickets/MainWindow.xaml.cs` reopens fences closed with ✕ before showing all; drop the reopen, so it
is `SetFencesHidden(false)`, the same as Home's button and Ctrl+Alt+H.

## Technical Context

**Language/Version**: C# 12 on .NET 8

**Primary Dependencies**: WPF, WinForms tray menu

**Storage**: `Closed` on each fence (unchanged)

**Testing**: `tests/Pickets.UiTests/Specs/AppSpecUiTests.cs` (the tray's show and hide on real fence windows)

**Target Platform**: Windows 10/11, x64 and arm64

**Project Type**: desktop app

**Performance Goals**: N/A

**Constraints**: none

**Scale/Scope**: one line

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

- **I. Living spec**: APP-052 rewritten first, matching APP-025 and README. Pass.
- **II. Spec Kit flow**: this folder. Pass.
- **III. Test-first, cited**: the APP-052 test expects the closed fence to stay closed and fails first. Pass.
- **IV–VI**: no effect. Pass.
- **VII. Simple**: one line removed. Pass.

## Project Structure

### Documentation (this feature)

```text
specs/029-tray-show-all-matches-home/
├── spec.md
├── checklists/requirements.md
├── plan.md              # This file
└── tasks.md
```

### Source Code (repository root)

```text
Pickets/MainWindow.xaml.cs                         # ShowAll_Click
docs/specs/app.md                                  # APP-052
tests/Pickets.UiTests/Specs/AppSpecUiTests.cs      # APP-052
```

**Structure Decision**: existing files only.

## Complexity Tracking

None.
