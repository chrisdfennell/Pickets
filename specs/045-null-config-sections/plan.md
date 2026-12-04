# Implementation Plan: A settings file with empty sections, or a failed start, never leaves Pickets stuck

**Branch**: `045-null-config-sections` | **Date**: 2026-12-04 | **Spec**: [spec.md](spec.md)

**Input**: Feature specification from `/specs/045-null-config-sections/spec.md`

## Summary

Two layers. (a) `MainWindow.TryReadConfig` only checked that the whole file wasn't `null`; it now calls a new
`AppConfig.FillGaps()` that replaces null sections with their defaults, drops null list entries and fills null
lists and names of fences, tabs, profiles and rules. (b) `App.OnStartup` builds and shows the window through a new
pure `App.OpenMainWindow(create, log, tell, restoreIcons, shutdown)`: on an exception it logs "Startup", brings the
icons back, shows "Pickets couldn't start: …" and calls `Shutdown(1)`. Shutting down closes the half-built window,
whose `OnClosed` would save its fresh, never-read config over config.json: it now saves only once the config was
read (`_configLoaded`, set in the constructor right after `LoadConfig()`).

## Technical Context

**Language/Version**: C# 12 on .NET 8

**Primary Dependencies**: WPF, System.Text.Json; no third-party packages

**Storage**: `config.json` / `config.json.bak` (read only; nothing new stored)

**Testing**: unit tests: TryReadConfig/LoadConfig on files in a temp folder (CFG-015) in
`tests/Pickets.Tests/Specs/ConfigSpecTests.cs`; `App.OpenMainWindow` with a failing and a working window factory,
and `OnClosed` of a window that never read its config, in `tests/Pickets.Tests/Specs/AppSpecTests.cs` (APP-112)

**Target Platform**: Windows 10/11, x64 and arm64

**Project Type**: desktop app

**Performance Goals**: N/A

**Constraints**: tests never start a real Pickets App (its single-copy lock is the real one) and never touch the
real `%AppData%\Pickets` (constitution IV)

**Scale/Scope**: one fill method, one start-up helper, two small call-site edits

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

- **I. Living spec**: CFG-015 and APP-112 written first. Pass.
- **II. Spec Kit flow**: this folder. Pass.
- **III. Test-first, cited**: each test is seen failing first. Pass.
- **IV. User's files and desktop**: more of the user's settings survive; a failed start gives the desktop back and
  never overwrites config.json. Pass.
- **V. Private and quiet**: no effect. Pass.
- **VI. Accessible and clear**: the failure is said in plain words. Pass.
- **VII. Simple**: two small methods. Pass.

## Project Structure

### Documentation (this feature)

```text
specs/045-null-config-sections/
├── spec.md
├── checklists/requirements.md
├── plan.md              # This file
└── tasks.md
```

### Source Code (repository root)

```text
Pickets/Models/AppConfig.cs                       # AppConfig.FillGaps
Pickets/MainWindow.xaml.cs                        # TryReadConfig calls FillGaps; _configLoaded; OnClosed
Pickets/App.xaml.cs                               # OpenMainWindow, OnStartup uses it
docs/specs/config.md                              # CFG-015
docs/specs/app.md                                 # APP-112
tests/Pickets.Tests/Specs/ConfigSpecTests.cs      # CFG-015
tests/Pickets.Tests/Specs/AppSpecTests.cs         # APP-112
```

**Structure Decision**: existing files only.

## Complexity Tracking

None.
