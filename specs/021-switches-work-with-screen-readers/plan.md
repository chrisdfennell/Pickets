# Implementation Plan: Switches work the same with screen readers and voice control

**Branch**: `021-switches-work-with-screen-readers` | **Date**: 2026-12-03 | **Spec**: [spec.md](spec.md)

**Input**: Feature specification from `/specs/021-switches-work-with-screen-readers/spec.md`

## Summary

WPF's CheckBox automation peer toggles `IsChecked` directly, without raising `Click`, and the window's switches act
in their `Click` handlers. Listening to Checked/Unchecked instead would also fire while the page binds its values
(and "Start with Windows" would rewrite or delete the startup entry on load), so keep `Click` and make toggling act
like clicking: a `SettingSwitch : CheckBox` in `Pickets/Controls/` whose automation peer's `Toggle` performs a click.
Every `Hub.Toggle` switch in `MainWindow.xaml` becomes a `SettingSwitch`.

## Technical Context

**Language/Version**: C# 12 on .NET 8

**Primary Dependencies**: WPF UI Automation peers; no third-party packages

**Storage**: N/A (the handlers save as before)

**Testing**: UI test in `tests/Pickets.UiTests/Specs/AccessSpecUiTests.cs` (toggle through the peer, the Click
handler runs once); unit test that `MainWindow.xaml` has no plain `CheckBox` with the `Hub.Toggle` style

**Target Platform**: Windows 10/11, x64 and arm64

**Project Type**: desktop app

**Performance Goals**: N/A

**Constraints**: loading the Settings page applies nothing; a mouse click runs the handler once

**Scale/Scope**: one small control, 18 XAML tags

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

- **I. Living spec**: A11Y-035 written first. Pass.
- **II. Spec Kit flow**: this folder. Pass.
- **III. Test-first, cited**: both tests fail first (no SettingSwitch yet). Pass.
- **IV. User's files**: avoids the risk of rewriting the startup entry on load. Pass.
- **V**: no effect. Pass.
- **VI. Accessible and clear**: this is the fix. Pass.
- **VII. Simple**: one control instead of re-plumbing 17 handlers. Pass.

## Project Structure

### Documentation (this feature)

```text
specs/021-switches-work-with-screen-readers/
├── spec.md
├── checklists/requirements.md
├── plan.md              # This file
└── tasks.md
```

### Source Code (repository root)

```text
Pickets/Controls/SettingSwitch.cs                    # new
Pickets/MainWindow.xaml                              # CheckBox → controls:SettingSwitch for Hub.Toggle
docs/specs/access.md                                 # A11Y-035
tests/Pickets.UiTests/Specs/AccessSpecUiTests.cs     # toggle acts like a click
tests/Pickets.Tests/Specs/AccessSpecTests.cs         # every Hub.Toggle switch is a SettingSwitch
```

**Structure Decision**: one new control file.

## Complexity Tracking

None.
