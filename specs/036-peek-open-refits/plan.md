# Implementation Plan: A Keep-fitted fence opened from a peek is refitted

**Branch**: `036-peek-open-refits` | **Date**: 2026-12-04 | **Spec**: [spec.md](spec.md)

**Input**: Feature specification from `/specs/036-peek-open-refits/spec.md`

## Summary

`ToggleCollapsed` in `Pickets/FenceWindow.xaml.cs` refits (`QueueAutoFit`) at the end of the opening animation, but
its peek branch (`_tempExpanded`: the fence is already open, it only stops being saved as rolled up) returns
without it, and every earlier refit was skipped while the fence was rolled up. Call `QueueAutoFit()` in that branch.

## Technical Context

**Language/Version**: C# 12 on .NET 8

**Primary Dependencies**: WPF

**Storage**: `Collapsed`, `AutoHeight`, `Height` (unchanged)

**Testing**: a UI test in `tests/Pickets.UiTests/Specs/FenceSpecUiTests.cs` (peeking is a real window's height
animation)

**Target Platform**: Windows 10/11, x64 and arm64

**Project Type**: desktop app

**Performance Goals**: N/A

**Constraints**: none

**Scale/Scope**: one line

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

- **I. Living spec**: FENCE-072 sharpened first. Pass.
- **II. Spec Kit flow**: this folder. Pass.
- **III. Test-first, cited**: the UI test cites FENCE-072 and fails first. Pass.
- **IV–VI**: no effect. Pass.
- **VII. Simple**: one line. Pass.

## Project Structure

### Documentation (this feature)

```text
specs/036-peek-open-refits/
├── spec.md
├── checklists/requirements.md
├── plan.md              # This file
└── tasks.md
```

### Source Code (repository root)

```text
Pickets/FenceWindow.xaml.cs                        # ToggleCollapsed (peek branch)
docs/specs/fences.md                               # FENCE-072
tests/Pickets.UiTests/Specs/FenceSpecUiTests.cs    # FENCE-072
```

**Structure Decision**: existing files only.

## Complexity Tracking

None.
