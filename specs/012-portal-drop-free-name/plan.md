# Implementation Plan: Free names for files dropped on a portal

**Branch**: `012-portal-drop-free-name` | **Date**: 2026-12-03 | **Spec**: [spec.md](spec.md)

**Input**: Feature specification from `/specs/012-portal-drop-free-name/spec.md`

## Summary

The portal branch of the drop handler in `Pickets/FenceWindow.xaml.cs` copies a file only when its name is free.
Use `UniqueDesktopPath(folder, fileName)`, which desktop drops already use and which works for any folder, to pick
the first free name, then copy.

## Technical Context

**Language/Version**: C# 12 on .NET 8

**Primary Dependencies**: WPF; no third-party packages

**Storage**: the portal's folder (files the user dropped)

**Testing**: xUnit UI test `Dropped_files_are_copied_in_but_never_over_a_file` in
`tests/Pickets.UiTests/Specs/PortalSpecUiTests.cs` (temp folders)

**Target Platform**: Windows 10/11, x64 and arm64

**Project Type**: desktop app

**Performance Goals**: N/A

**Constraints**: never overwrite; never touch the dropped original

**Scale/Scope**: two lines

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

- **I. Living spec**: PORTAL-044 rewritten first. Pass.
- **II. Spec Kit flow**: this folder. Pass.
- **III. Test-first, cited**: the PORTAL-044 test expects "b (2).txt" and "b (3).txt" and fails before the change.
  Pass.
- **IV. User's files**: existing files are never overwritten; the copy only happens on the user's drop. Pass.
- **V–VI**: no effect. Pass.
- **VII. Simple**: reuses the existing free-name helper. Pass.

## Project Structure

### Documentation (this feature)

```text
specs/012-portal-drop-free-name/
├── spec.md
├── checklists/requirements.md
├── plan.md              # This file
└── tasks.md
```

### Source Code (repository root)

```text
Pickets/FenceWindow.xaml.cs                         # portal drop: copy under a free name
docs/specs/portals.md                               # PORTAL-044
tests/Pickets.UiTests/Specs/PortalSpecUiTests.cs    # PORTAL-044
```

**Structure Decision**: existing files only.

## Complexity Tracking

None.
