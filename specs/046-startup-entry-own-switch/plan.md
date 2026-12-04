# Implementation Plan: Only the Start with Windows switch changes the startup entry

**Branch**: `046-startup-entry-own-switch` | **Date**: 2026-12-04 | **Spec**: [spec.md](spec.md)

**Input**: Feature specification from `/specs/046-startup-entry-own-switch/spec.md`

## Summary

All of the Settings page's switches share `Setting_Changed` in `Pickets/MainWindow.Hub.cs`, which called
`StartupHelper.SetRunAtStartup(o.RunAtStartup)` every time. Remember the value the switch shows
(`_startupSwitchShown`, set in `InitHub`) and write only when `StartupHelper.SwitchChangesEntry(shownBefore, now)`
says so (a pure decision, true only when the value changed).

## Technical Context

**Language/Version**: C# 12 on .NET 8

**Primary Dependencies**: Microsoft.Win32.Registry (HKCU Run key); no third-party packages

**Storage**: `HKCU\Software\Microsoft\Windows\CurrentVersion\Run`, value `Pickets` (unchanged)

**Testing**: unit test on the pure decision in `tests/Pickets.Tests/Specs/ConfigSpecTests.cs` (no registry access)

**Target Platform**: Windows 10/11, x64 and arm64

**Project Type**: desktop app

**Performance Goals**: N/A

**Constraints**: tests never touch the real Run key (constitution IV)

**Scale/Scope**: one pure function, one field, one call site

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

- **I. Living spec**: CFG-042 added first. Pass.
- **II. Spec Kit flow**: this folder. Pass.
- **III. Test-first, cited**: the decision is tested on all four scenarios and fails first. Pass.
- **IV. User's files and desktop**: tests use the pure decision; the real registry is never touched. Pass.
- **V. Private and quiet**: fewer writes than before. Pass.
- **VI**: no effect. Pass.
- **VII. Simple**: one pure function. Pass.

## Project Structure

### Documentation (this feature)

```text
specs/046-startup-entry-own-switch/
├── spec.md
├── checklists/requirements.md
├── plan.md              # This file
└── tasks.md
```

### Source Code (repository root)

```text
Pickets/Services/StartupHelper.cs                 # SwitchChangesEntry
Pickets/MainWindow.Hub.cs                         # InitHub, Setting_Changed
docs/specs/config.md                              # CFG-042
tests/Pickets.Tests/Specs/ConfigSpecTests.cs      # CFG-042
```

**Structure Decision**: existing files only.

## Complexity Tracking

None.
