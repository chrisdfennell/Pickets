# Implementation Plan: Fitting a rolled-up fence moves its stack along

**Branch**: `035-fit-rolled-up-in-stack` | **Date**: 2026-12-04 | **Spec**: [spec.md](spec.md)

**Input**: Feature specification from `/specs/035-fit-rolled-up-in-stack/spec.md`

## Summary

Two paths in `Pickets/FenceWindow.xaml.cs` lose the fences stacked below:

- Keep fitted: `AutoHeight_Click` opens the fence with `ToggleCollapsed` (160 ms animation pushing the stack) and
  queues `QueueAutoFit`, which runs during the animation. Its `SetHeightWithStack` → `BeginPushFollowers` replaces
  the animation's followers and `EndPushFollowers` clears them, so the rest of the animation pushes nobody; once
  open, the fit no longer finds the fence below (it is covered, not stacked).
- Fit to contents: `FitToContents_Click` opens with `SetCollapsed(false, animate: false)`: no push, and One open
  fence per stack isn't applied.

Fix: `QueueAutoFit` doesn't fit while a height animation runs (`_heightAnimating`, set by `AnimateHeight`); the
animation's end queues the fit again. `ToggleCollapsed` takes an optional `then` action, run once the fence is
open; Fit to contents on a rolled-up fence opens through `ToggleCollapsed(then: FitToContents)`.

## Technical Context

**Language/Version**: C# 12 on .NET 8

**Primary Dependencies**: WPF

**Storage**: `Collapsed`, `AutoHeight`, `Height` (unchanged)

**Testing**: UI tests in `tests/Pickets.UiTests/Specs/FenceSpecUiTests.cs`: stacks are real windows found by their
screen rectangles, and the bug lives in the animation's timing

**Target Platform**: Windows 10/11, x64 and arm64

**Project Type**: desktop app

**Performance Goals**: N/A

**Constraints**: keep the change local to these methods (other branches edit nearby)

**Scale/Scope**: four methods

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

- **I. Living spec**: FENCE-070 and FENCE-074 sharpened first. Pass.
- **II. Spec Kit flow**: this folder. Pass.
- **III. Test-first, cited**: the UI tests cite FENCE-070, FENCE-074, FENCE-091 and FENCE-093 and fail first. Pass.
- **IV–VI**: no effect. Pass.
- **VII. Simple**: a flag and an optional callback. Pass.

## Project Structure

### Documentation (this feature)

```text
specs/035-fit-rolled-up-in-stack/
├── spec.md
├── checklists/requirements.md
├── plan.md              # This file
└── tasks.md
```

### Source Code (repository root)

```text
Pickets/FenceWindow.xaml.cs                        # AnimateHeight, ToggleCollapsed, FitToContents_Click, QueueAutoFit
docs/specs/fences.md                               # FENCE-070, FENCE-074
tests/Pickets.UiTests/Specs/FenceSpecUiTests.cs    # FENCE-070, FENCE-074, FENCE-091, FENCE-093
```

**Structure Decision**: existing files only.

## Complexity Tracking

None.
