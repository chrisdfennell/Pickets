# Implementation Plan: The Welcome shows your shortcuts

**Branch**: `028-welcome-shows-your-shortcuts` | **Date**: 2026-12-03 | **Spec**: [spec.md](spec.md)

**Input**: Feature specification from `/specs/028-welcome-shows-your-shortcuts/spec.md`

## Summary

`Pickets/Dialogs/WelcomeDialog.xaml` writes the shortcuts as fixed Runs. Name the four Runs of that tip and give
`WelcomeDialog` an optional `AppOptions` parameter that fills them: the user's two shortcuts, or Home's two buttons
when global shortcuts are off. `ShowWelcome` passes the options.

## Technical Context

**Language/Version**: C# 12 / XAML on .NET 8

**Primary Dependencies**: WPF

**Storage**: reads `GlobalHotkeys`, `SearchHotkey`, `ToggleFencesHotkey` (unchanged)

**Testing**: `The_welcome_explains_the_basics_and_offers_two_choices` and a new test in
`tests/Pickets.Tests/Specs/AppSpecTests.cs`

**Target Platform**: Windows 10/11, x64 and arm64

**Project Type**: desktop app

**Performance Goals**: N/A

**Constraints**: without options, the defaults (existing callers and tests keep working)

**Scale/Scope**: one dialog

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

- **I. Living spec**: APP-081 rewritten first. Pass.
- **II. Spec Kit flow**: this folder. Pass.
- **III. Test-first, cited**: the new test fails first. Pass.
- **IV–V**: no effect. Pass.
- **VI. Accessible and clear**: the tour teaches what works. Pass.
- **VII. Simple**: one optional parameter. Pass.

## Project Structure

### Documentation (this feature)

```text
specs/028-welcome-shows-your-shortcuts/
├── spec.md
├── checklists/requirements.md
├── plan.md              # This file
└── tasks.md
```

### Source Code (repository root)

```text
Pickets/Dialogs/WelcomeDialog.xaml, WelcomeDialog.xaml.cs    # named Runs, options
Pickets/MainWindow.xaml.cs                                   # ShowWelcome passes the options
docs/specs/app.md                                            # APP-081
tests/Pickets.Tests/Specs/AppSpecTests.cs                    # APP-081
```

**Structure Decision**: existing files only.

## Complexity Tracking

None.
