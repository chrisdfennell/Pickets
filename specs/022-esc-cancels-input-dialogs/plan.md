# Implementation Plan: Esc cancels input dialogs

**Branch**: `022-esc-cancels-input-dialogs` | **Date**: 2026-12-03 | **Spec**: [spec.md](spec.md)

**Input**: Feature specification from `/specs/022-esc-cancels-input-dialogs/spec.md`

## Summary

`Pickets/Dialogs/InputDialog.xaml`'s Cancel button lacks `IsCancel="True"`, which is what makes WPF press a button on
Esc. Add it.

## Technical Context

**Language/Version**: C# 12 / XAML on .NET 8

**Primary Dependencies**: WPF

**Storage**: N/A

**Testing**: `An_input_dialog_shows_title_prompt_and_suggestion` in `tests/Pickets.Tests/Specs/AppSpecTests.cs`

**Target Platform**: Windows 10/11, x64 and arm64

**Project Type**: desktop app

**Performance Goals**: N/A

**Constraints**: none

**Scale/Scope**: one attribute

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

- **I. Living spec**: APP-097 written first. Pass.
- **II. Spec Kit flow**: this folder. Pass.
- **III. Test-first, cited**: the test asserts Cancel is the Esc button and fails first. Pass.
- **IV–V**: no effect. Pass.
- **VI. Accessible and clear**: keyboard users can back out. Pass.
- **VII. Simple**: one attribute. Pass.

## Project Structure

### Documentation (this feature)

```text
specs/022-esc-cancels-input-dialogs/
├── spec.md
├── checklists/requirements.md
├── plan.md              # This file
└── tasks.md
```

### Source Code (repository root)

```text
Pickets/Dialogs/InputDialog.xaml                 # IsCancel on Cancel
docs/specs/app.md                                # APP-097
tests/Pickets.Tests/Specs/AppSpecTests.cs        # APP-097
```

**Structure Decision**: existing files only.

## Complexity Tracking

None.
