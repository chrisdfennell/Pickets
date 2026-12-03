# Implementation Plan: Desktop double-click leaves Windows' icons alone before the takeover

**Branch**: `fix/spec-bugs` | **Date**: 2026-12-03 | **Spec**: [spec.md](spec.md)

**Input**: Feature specification from `/specs/001-double-click-before-takeover/spec.md`

**Note**: Written after the fact. The change was made and committed as 58ad0a7 before Pickets adopted Spec Kit.

## Summary

A desktop double-click toggled Windows' icons even before Pickets had taken over the desktop. Two pure functions in
`DesktopTakeover` now decide it: `DoubleClickTogglesIcons(toggleIconsSetting, takenOver)` and
`WatchDoubleClicks(peekFencesSetting, toggleIconsSetting, takenOver)`. `MainWindow.ApplyDoubleClickSetting` uses the
second to start or stop the desktop double-click monitor and `OnDesktopDoubleClick` uses the first; the monitor is
applied again right after the takeover (`TakeOverIfNeeded`) and after Delete all fences. The same commit rewords
README's troubleshooting line: exiting brings back "the icons it hid" instead of "always brings them back".

## Technical Context

**Language/Version**: C# 12 on .NET 8 (`net8.0-windows`)

**Primary Dependencies**: WPF with a little WinForms; no third-party packages in the app

**Storage**: `config.json` in `%AppData%\Pickets` with `config.json.bak`; this change reads
`Options.DoubleClickDesktopToToggleIcons`, `Options.DoubleClickPeekFences` and `Options.DesktopTakenOver` and stores
nothing new

**Testing**: xUnit: `tests/Pickets.Tests` (unit) and `tests/Pickets.UiTests` (real windows)

**Target Platform**: Windows 10 and 11, x64 and arm64

**Project Type**: desktop app

**Performance Goals**: none new; before the takeover, with only the icon switch on, no double-click monitor runs at all

**Constraints**: tests never touch the real desktop; the double-click itself (Win32) stays `[manual]` (DESK-091), the
decision around it is unit-tested

**Scale/Scope**: 2 source files, 1 living spec area (DESK), 1 test file, README

## Constitution Check

| Principle | Check | Result |
|-----------|-------|--------|
| I. Living spec is the source of truth | DESK-091 changed and DESK-095 added in `docs/specs/desktop.md`; README's exit line agrees with the spec | Pass |
| II. Every change goes through Spec Kit | Made before Spec Kit was adopted; this folder is its record | Recorded after the fact |
| III. Test-first, tests name what they check | `DesktopSpecTests.Before_the_takeover_a_double_click_never_touches_the_desktop_icons` cites DESK-095 and DESK-091 at real assertions | Pass |
| IV. The user's files and desktop come first | The fix restores "until the user puts items in a fence, Pickets leaves the desktop alone"; tests use no desktop | Pass |
| V. Private and quiet | No network, nothing new runs in the background | Pass |
| VI. Accessible and clear | No UI text changed; README wording in American English | Pass |
| VII. Simple | Two static functions in an existing class; no project, dependency or abstraction | Pass |

## Project Structure

### Documentation (this feature)

```text
specs/001-double-click-before-takeover/
├── spec.md
├── checklists/
│   └── requirements.md
├── plan.md              # This file
└── tasks.md
```

No research.md, data-model.md, quickstart.md or contracts/: a small fix with no open questions and no new data.

### Source Code (repository root)

```text
Pickets/
├── MainWindow.xaml.cs            # ApplyDoubleClickSetting, OnDesktopDoubleClick, TakeOverIfNeeded, DeleteAllFences_Click
└── Services/
    └── DesktopTakeover.cs        # DoubleClickTogglesIcons, WatchDoubleClicks
docs/specs/desktop.md             # DESK-091, DESK-095
tests/Pickets.Tests/Specs/DesktopSpecTests.cs
README.md
```

**Structure Decision**: The existing single WPF app. The decision moves into pure functions in
`Pickets/Services/DesktopTakeover.cs` so a unit test covers it without a desktop; `MainWindow` only wires it up.

## Complexity Tracking

No Constitution Check violations to justify.
