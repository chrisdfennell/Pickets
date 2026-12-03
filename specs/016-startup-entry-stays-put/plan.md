# Implementation Plan: The startup entry stays with the copy that owns it

**Branch**: `016-startup-entry-stays-put` | **Date**: 2026-12-03 | **Spec**: [spec.md](spec.md)

**Input**: Feature specification from `/specs/016-startup-entry-stays-put/spec.md`

## Summary

`MainWindow`'s start-up calls `StartupHelper.SetRunAtStartup(true)` whenever the setting is on or the entry exists.
Add `StartupHelper.ShouldRefreshAtStart(bool settingOn, string? entry, string thisExe, Func<string, bool> exists)`
(pure, unit-testable) and `StartupHelper.RefreshAtStart(bool settingOn)` that reads the entry and writes it only when
the decision says so. The registry write itself stays as it is.

## Technical Context

**Language/Version**: C# 12 on .NET 8

**Primary Dependencies**: Microsoft.Win32.Registry (HKCU Run key); no third-party packages

**Storage**: `HKCU\Software\Microsoft\Windows\CurrentVersion\Run`, value `Pickets`

**Testing**: unit tests in `tests/Pickets.Tests/Specs/ConfigSpecTests.cs` on the pure decision (no registry access)

**Target Platform**: Windows 10/11, x64 and arm64

**Project Type**: desktop app

**Performance Goals**: N/A

**Constraints**: tests never touch the real Run key (constitution IV)

**Scale/Scope**: two small methods, one call site

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

- **I. Living spec**: CFG-041 rewritten first. Pass.
- **II. Spec Kit flow**: this folder. Pass.
- **III. Test-first, cited**: the decision is tested on all five scenarios and fails first. Pass.
- **IV. User's files and desktop**: tests use the pure decision; the real registry is never touched. Pass.
- **V. Private and quiet**: fewer writes than before. Pass.
- **VI**: no effect. Pass.
- **VII. Simple**: one pure function. Pass.

## Project Structure

### Documentation (this feature)

```text
specs/016-startup-entry-stays-put/
├── spec.md
├── checklists/requirements.md
├── plan.md              # This file
└── tasks.md
```

### Source Code (repository root)

```text
Pickets/Services/StartupHelper.cs                 # ShouldRefreshAtStart, RefreshAtStart
Pickets/MainWindow.xaml.cs                        # start-up calls RefreshAtStart
docs/specs/config.md                              # CFG-041
tests/Pickets.Tests/Specs/ConfigSpecTests.cs      # CFG-041
```

**Structure Decision**: existing files only.

## Complexity Tracking

None.
