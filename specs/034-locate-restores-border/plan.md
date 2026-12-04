# Implementation Plan: Locate gives the fence its own border back

**Branch**: `034-locate-restores-border` | **Date**: 2026-12-04 | **Spec**: [spec.md](spec.md)

**Input**: Feature specification from `/specs/034-locate-restores-border/spec.md`

## Summary

`Locate` in `Pickets/FenceWindow.xaml.cs` remembers `RootBorder.BorderBrush` and puts it back as a local value. A
second Locate within 2 seconds remembers the first pulse's blue brush and puts that back for good, and either way
the local value replaces the XAML's `{DynamicResource Fence.Edge}`, so the border stops following the theme
(`ApplyTextColors`, `ApplyContrastColors` set `Fence.Edge` on the window). Ignore Locate while a pulse runs (just
show the fence if it was hidden), and restore with `SetResourceReference(Border.BorderBrushProperty, "Fence.Edge")`.

## Technical Context

**Language/Version**: C# 12 on .NET 8

**Primary Dependencies**: WPF

**Storage**: none

**Testing**: the UI test `Locate_lifts_the_fence_and_pulses_its_border_for_two_seconds` and a new one in
`tests/Pickets.UiTests/Specs/FenceSpecUiTests.cs` (the pulse runs on a shown fence window with real timers)

**Target Platform**: Windows 10/11, x64 and arm64

**Project Type**: desktop app

**Performance Goals**: N/A

**Constraints**: none

**Scale/Scope**: one method

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

- **I. Living spec**: FENCE-086 sharpened first. Pass.
- **II. Spec Kit flow**: this folder. Pass.
- **III. Test-first, cited**: the new UI test cites FENCE-086 and fails first. Pass.
- **IV–V**: no effect. Pass.
- **VI. Accessible and clear**: the border follows high contrast again. Pass.
- **VII. Simple**: a flag and a resource reference. Pass.

## Project Structure

### Documentation (this feature)

```text
specs/034-locate-restores-border/
├── spec.md
├── checklists/requirements.md
├── plan.md              # This file
└── tasks.md
```

### Source Code (repository root)

```text
Pickets/FenceWindow.xaml.cs                        # Locate
docs/specs/fences.md                               # FENCE-086
tests/Pickets.UiTests/Specs/FenceSpecUiTests.cs    # FENCE-086
```

**Structure Decision**: existing files only.

## Complexity Tracking

None.
