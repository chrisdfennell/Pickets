# Implementation Plan: Remove dead code

**Branch**: `020-remove-dead-code` | **Date**: 2026-12-03 | **Spec**: [spec.md](spec.md)

**Input**: Feature specification from `/specs/020-remove-dead-code/spec.md`

## Summary

Delete `Pickets/Services/DesktopIconDropMonitor.cs`, `DesktopOrganizer.cs` and `ShellIcon.cs` (no references), the
unused members found by the spec work, the empty `ApplyAutoOrganizeSetting` and its two calls, and the
`HideIconsOnStartup` option with the one `if` that read it (the icons are hidden unconditionally for a taken-over
desktop a few lines later, DESK-010). The compiler confirms nothing else used them; the test suites confirm no
behavior changed.

## Technical Context

**Language/Version**: C# 12 on .NET 8

**Primary Dependencies**: none

**Storage**: config.json loses the never-read `HideIconsOnStartup` key on its next save

**Testing**: the existing suites (no expectation changes); a unit test that an old config with the key still loads

**Target Platform**: Windows 10/11, x64 and arm64

**Project Type**: desktop app

**Performance Goals**: N/A

**Constraints**: no behavior change

**Scale/Scope**: three files and a dozen members

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

- **I. Living spec**: no requirement changes; the ones the removed code sat next to are named. Pass.
- **II. Spec Kit flow**: this folder. Pass.
- **III. Test-first, cited**: no new behavior; one test pins that an old key still loads (DESK-010's setting file
  stays readable). Pass.
- **IV–VI**: no effect. Pass.
- **VII. Simple**: less code. Pass.

## Project Structure

### Documentation (this feature)

```text
specs/020-remove-dead-code/
├── spec.md
├── checklists/requirements.md
├── plan.md              # This file
└── tasks.md
```

### Source Code (repository root)

```text
Pickets/Services/DesktopIconDropMonitor.cs, DesktopOrganizer.cs, ShellIcon.cs     # deleted
Pickets/Services/DesktopIconManager.cs, DesktopHelper.cs, DesktopDoubleClickMonitor.cs, DesktopRules.cs
Pickets/MainWindow.xaml.cs, MainWindow.Hub.cs, Models/AppConfig.cs
tests/Pickets.Tests/Specs/DesktopSpecTests.cs                                       # old key still loads
```

**Structure Decision**: deletions only.

## Complexity Tracking

None.
