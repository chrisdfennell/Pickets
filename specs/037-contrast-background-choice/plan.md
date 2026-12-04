# Implementation Plan: A background can be chosen under high contrast

**Branch**: `037-contrast-background-choice` | **Date**: 2026-12-04 | **Spec**: [spec.md](spec.md)

**Input**: Feature specification from `/specs/037-contrast-background-choice/spec.md`

## Summary

`ChooseBackground_Click` in `Pickets/FenceWindow.xaml.cs` saves the chosen file, calls `ApplyBackground` and refuses
the file when `_mediaBrush` is null. Under high contrast `ApplyBackground` goes to `ApplyContrastColors`, which
releases the media, so `_mediaBrush` is always null there and every file is refused. Split the part after the file
dialog into `UseBackground(path)`, and under high contrast judge the file with a static `CanShowAsBackground(path)`
(the file exists; a video is taken as is; a picture must decode), instead of the brush that isn't built.

## Technical Context

**Language/Version**: C# 12 on .NET 8

**Primary Dependencies**: WPF imaging (`BitmapDecoder`)

**Storage**: `BackgroundMedia` (unchanged)

**Testing**: unit test of `CanShowAsBackground` in `tests/Pickets.Tests/Specs/StyleSpecTests.cs`; a UI test of
`UseBackground` on a real fence with high contrast set in `tests/Pickets.UiTests/Specs/StyleSpecUiTests.cs` (the
file dialog stays [manual], STYLE-050)

**Target Platform**: Windows 10/11, x64 and arm64

**Project Type**: desktop app

**Performance Goals**: N/A (one decode when a picture is chosen under high contrast)

**Constraints**: none

**Scale/Scope**: one handler split in two, one helper

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

- **I. Living spec**: STYLE-080 added first. Pass.
- **II. Spec Kit flow**: this folder. Pass.
- **III. Test-first, cited**: unit and UI tests cite STYLE-080 and fail first; the dialog is split off so the rest is
  tested. Pass.
- **IV–V**: no effect. Pass.
- **VI. Accessible and clear**: high-contrast users can set a background without a false error. Pass.
- **VII. Simple**: one helper. Pass.

## Project Structure

### Documentation (this feature)

```text
specs/037-contrast-background-choice/
├── spec.md
├── checklists/requirements.md
├── plan.md              # This file
└── tasks.md
```

### Source Code (repository root)

```text
Pickets/FenceWindow.xaml.cs                         # ChooseBackground_Click, UseBackground, CanShowAsBackground
docs/specs/style.md                                 # STYLE-080 (new section)
tests/Pickets.Tests/Specs/StyleSpecTests.cs         # STYLE-080
tests/Pickets.UiTests/Specs/StyleSpecUiTests.cs     # STYLE-080
```

**Structure Decision**: existing files only.

## Complexity Tracking

None.
