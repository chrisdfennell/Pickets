# Implementation Plan: The right update message for an installed copy

**Branch**: `014-update-no-installer-message` | **Date**: 2026-12-03 | **Spec**: [spec.md](spec.md)

**Input**: Feature specification from `/specs/014-update-no-installer-message/spec.md`

## Summary

`UpdateDialog`'s constructor picks its subtitle from `IsInstalledCopy && MsiUrl != null` with only two outcomes.
Move the choice into `internal static string UpdateDialog.Subtitle(Version current, bool installedCopy, bool
hasInstaller, bool forEveryone)` with three outcomes, and call it from the constructor. Tests run as a portable copy,
so the static lets them check all three texts.

## Technical Context

**Language/Version**: C# 12 on .NET 8

**Primary Dependencies**: WPF; no third-party packages

**Storage**: N/A

**Testing**: unit tests in `tests/Pickets.Tests/Specs/UpdateSpecTests.cs`

**Target Platform**: Windows 10/11, x64 and arm64

**Project Type**: desktop app

**Performance Goals**: N/A

**Constraints**: the install path and button behavior are unchanged

**Scale/Scope**: one method

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

- **I. Living spec**: UPD-011 narrowed, UPD-015 new, written first. Pass.
- **II. Spec Kit flow**: this folder. Pass.
- **III. Test-first, cited**: a UPD-015 test on the new text fails first (the method doesn't exist / gives the old
  text). Pass.
- **IV–V**: no effect. Pass.
- **VI. Accessible and clear**: the message tells the real reason. Pass.
- **VII. Simple**: one static method. Pass.

## Project Structure

### Documentation (this feature)

```text
specs/014-update-no-installer-message/
├── spec.md
├── checklists/requirements.md
├── plan.md              # This file
└── tasks.md
```

### Source Code (repository root)

```text
Pickets/Dialogs/UpdateDialog.xaml.cs               # Subtitle
docs/specs/updates.md                              # UPD-011, UPD-015
tests/Pickets.Tests/Specs/UpdateSpecTests.cs       # UPD-011, UPD-012, UPD-015
```

**Structure Decision**: existing files only.

## Complexity Tracking

None.
