# Implementation Plan: Nudging a tile inside its own portal copies nothing

**Branch**: `038-portal-drop-on-itself` | **Date**: 2026-12-04 | **Spec**: [spec.md](spec.md)

**Input**: Feature specification from `/specs/038-portal-drop-on-itself/spec.md`

## Summary

`FenceWindow_Drop` in `Pickets/FenceWindow.xaml.cs` guards same-fence drops only for ordinary fences; for a portal
every dropped file falls through to `File.Copy(p, UniqueDesktopPath(_currentFolder, …))`, so a tile dragged inside
its own portal is copied next to itself. Split the decision into two static methods, `PortalDropDoesNothing` (the
whole drop is ignored: it came from this portal, or every path already sits in the folder shown and it isn't a
single folder for PORTAL-043) and `PortalFilesToCopy` (files only, none already in the folder), and use them in both
`FenceWindow_DragOver` (no copy cursor) and `FenceWindow_Drop`.

## Technical Context

**Language/Version**: C# 12 on .NET 8

**Primary Dependencies**: WPF; no third-party packages

**Storage**: the portal's folder (no change in what is stored)

**Testing**: xUnit unit test in `tests/Pickets.Tests/Specs/PortalSpecTests.cs` for the two methods (temp folders);
the existing portal drop UI test in `tests/Pickets.UiTests/Specs/PortalSpecUiTests.cs` extended for the wiring

**Target Platform**: Windows 10/11, x64 and arm64

**Project Type**: desktop app

**Performance Goals**: DragOver stays cheap: string checks only, plus one folder check for a single dropped path

**Constraints**: never copy a file onto its own folder

**Scale/Scope**: two small methods, two call sites

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

- **I. Living spec**: PORTAL-044 sharpened and PORTAL-045 added first. Pass.
- **II. Spec Kit flow**: this folder. Pass.
- **III. Test-first, cited**: the PORTAL-045 unit test fails against the old behavior (stub that always copies).
  Pass.
- **IV. User's files**: removes copies the user never asked for. Pass.
- **V–VI**: no effect. Pass.
- **VII. Simple**: two static methods in the existing class. Pass.

## Project Structure

### Documentation (this feature)

```text
specs/038-portal-drop-on-itself/
├── spec.md
├── checklists/requirements.md
├── plan.md              # This file
└── tasks.md
```

### Source Code (repository root)

```text
Pickets/FenceWindow.xaml.cs                         # DragOver/Drop for portals, PortalDropDoesNothing, PortalFilesToCopy
docs/specs/portals.md                               # PORTAL-044, PORTAL-045
tests/Pickets.Tests/Specs/PortalSpecTests.cs        # PORTAL-045
tests/Pickets.UiTests/Specs/PortalSpecUiTests.cs    # PORTAL-045 (wiring)
```

**Structure Decision**: existing files only.

## Complexity Tracking

None.
