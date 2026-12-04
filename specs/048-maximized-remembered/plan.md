# Implementation Plan: A maximized window stays maximized through the tray, quitting and a restart

**Branch**: `048-maximized-remembered` | **Date**: 2026-12-04 | **Spec**: [spec.md](spec.md)

**Input**: Feature specification from `/specs/048-maximized-remembered/spec.md`

## Summary

`RememberWindowPlacement` (`Pickets/MainWindow.Hub.cs`) saved `WindowState == Maximized`, which is false while the
window is hidden in the tray (it is minimized then). `RestoreFromTray` (`Pickets/MainWindow.xaml.cs`) always set
`WindowState = Normal`, which unmaximizes an open window. Remember the last state that wasn't minimized
(`_lastShownState`, kept by the `StateChanged` handler in `InitHub` and set after `RestoreWindowPlacement`) and use a
pure `MainWindow.ShownState(now, lastShown)` (the last shown state while minimized, else the state now) for both:
saving `MainMaximized` and the state `RestoreFromTray` puts the window in.

## Technical Context

**Language/Version**: C# 12 on .NET 8

**Primary Dependencies**: WPF

**Storage**: `MainMaximized` (unchanged key)

**Testing**: unit test of `ShownState` in `tests/Pickets.Tests/Specs/AppSpecTests.cs`; the sandboxed UI test
`A_maximized_window_stays_maximized_through_the_tray_and_a_restart` in `tests/Pickets.UiTests/Specs/AppSpecUiTests.cs`
(the wiring: a second copy started while the window is open, then quitting while it is in the tray)

**Target Platform**: Windows 10/11, x64 and arm64

**Project Type**: desktop app

**Performance Goals**: N/A

**Constraints**: the UI test runs Pickets in a sandbox only

**Scale/Scope**: one field, one pure function, three call sites

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

- **I. Living spec**: APP-010 and APP-071 sharpened first. Pass.
- **II. Spec Kit flow**: this folder. Pass.
- **III. Test-first, cited**: the UI test and the unit test fail first. Pass.
- **IV. User's files and desktop**: sandboxed. Pass.
- **V–VI**: no effect. Pass.
- **VII. Simple**: one field and one pure function. Pass.

## Project Structure

### Documentation (this feature)

```text
specs/048-maximized-remembered/
├── spec.md
├── checklists/requirements.md
├── plan.md              # This file
└── tasks.md
```

### Source Code (repository root)

```text
Pickets/MainWindow.Hub.cs                          # _lastShownState, ShownState, InitHub, RememberWindowPlacement
Pickets/MainWindow.xaml.cs                         # RestoreFromTray (one line)
docs/specs/app.md                                  # APP-010, APP-071
tests/Pickets.Tests/Specs/AppSpecTests.cs          # APP-010, APP-071
tests/Pickets.UiTests/Specs/AppSpecUiTests.cs      # APP-010, APP-071
```

**Structure Decision**: existing files only.

## Complexity Tracking

None.
