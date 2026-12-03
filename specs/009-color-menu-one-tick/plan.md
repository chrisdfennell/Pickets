# Implementation Plan: One tick in the Color menu

**Branch**: `009-color-menu-one-tick` | **Date**: 2026-12-03 | **Spec**: [spec.md](spec.md)

**Input**: Feature specification from `/specs/009-color-menu-one-tick/spec.md`

## Summary

`CheckByTag` in `Pickets/FenceWindow.xaml.cs` ticks every menu entry whose tag equals the active value, and reads a
missing tag as "". Default's tag is "" and Custom… has no tag, so a fence without a color ticks both. Entries without
a tag are actions, never values: `CheckByTag` must leave them unticked. The same helper serves the Sort, View, Icon
size, Title size, Transparency, Fit and Darken menus; none of them has an untagged entry that should be ticked, so
the change is safe for all of them.

## Technical Context

**Language/Version**: C# 12 on .NET 8

**Primary Dependencies**: WPF; no third-party packages

**Storage**: N/A (AccentColor unchanged)

**Testing**: xUnit UI test with a real fence window in `tests/Pickets.UiTests/Specs/StyleSpecUiTests.cs`

**Target Platform**: Windows 10/11, x64 and arm64

**Project Type**: desktop app

**Performance Goals**: N/A

**Constraints**: the other menus that use `CheckByTag` keep their ticks (their tests stay green)

**Scale/Scope**: one condition in one helper

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

- **I. Living spec**: STYLE-010 gets the one-tick rule first. Pass.
- **II. Spec Kit flow**: this folder. Pass.
- **III. Test-first, cited**: a test that reads the ticks by entry name (the existing helper skips untagged entries,
  which is how the bug went unnoticed) fails before the fix. Pass.
- **IV–VI**: no effect on files, privacy or accessibility (the menu's checked state is what screen readers announce,
  so fixing it helps). Pass.
- **VII. Simple**: one condition. Pass.

## Project Structure

### Documentation (this feature)

```text
specs/009-color-menu-one-tick/
├── spec.md
├── checklists/requirements.md
├── plan.md              # This file
└── tasks.md
```

### Source Code (repository root)

```text
Pickets/FenceWindow.xaml.cs                        # CheckByTag
docs/specs/style.md                                # STYLE-010
tests/Pickets.UiTests/Specs/StyleSpecUiTests.cs    # STYLE-010 ticks by entry name
```

**Structure Decision**: existing files only.

## Complexity Tracking

None.
