# Implementation Plan: Add System Shortcuts never recreates a missing portal folder

**Branch**: `039-shortcuts-unavailable-portal` | **Date**: 2026-12-04 | **Spec**: [spec.md](spec.md)

**Input**: Feature specification from `/specs/039-shortcuts-unavailable-portal/spec.md`

## Summary

`SystemShortcuts.AddToFolder` starts with `Directory.CreateDirectory(folder)`, and `AddSystemShortcuts_Click` in
`Pickets/FenceWindow.xaml.cs` calls it with `_model.FolderPath` whatever state the portal is in, without catching
errors. Drop the `CreateDirectory` (a missing folder throws `DirectoryNotFoundException`), add
`SystemShortcuts.TryAddToFolder(folder, out message)` that turns a missing folder and any write error into the
PORTAL-024 messages, call it with `_currentFolder`, and gray out `MiSystemShortcuts` in `RefreshMenuChecks` while the
portal is unavailable.

## Technical Context

**Language/Version**: C# 12 on .NET 8

**Primary Dependencies**: WPF; the shell link COM object (`ShellLink`)

**Storage**: the portal's folder (the shortcut files)

**Testing**: xUnit unit tests in `tests/Pickets.Tests/Specs/ItemSpecTests.cs` (temp folders: a missing folder, a
folder that denies writes); the portal UI test in `tests/Pickets.UiTests/Specs/ItemSpecUiTests.cs` extended for the
subfolder and the grayed-out item

**Target Platform**: Windows 10/11, x64 and arm64

**Project Type**: desktop app

**Performance Goals**: N/A

**Constraints**: never create the portal's folder (PORTAL-020)

**Scale/Scope**: one service method, one click handler, one menu line

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

- **I. Living spec**: ITEM-141 sharpened and PORTAL-024 added first. Pass.
- **II. Spec Kit flow**: this folder. Pass.
- **III. Test-first, cited**: the PORTAL-024 unit test fails while `CreateDirectory` is there; the UI test fails
  while the click uses the portal's own folder. Pass.
- **IV. User's files**: no stand-in folder is made on the user's drives. Pass.
- **V. Private and quiet**: no effect. Pass.
- **VI. Accessible and clear**: a clear message instead of "Unexpected error"; a grayed-out item is announced as
  unavailable. Pass.
- **VII. Simple**: one method in the existing class. Pass.

## Project Structure

### Documentation (this feature)

```text
specs/039-shortcuts-unavailable-portal/
├── spec.md
├── checklists/requirements.md
├── plan.md              # This file
└── tasks.md
```

### Source Code (repository root)

```text
Pickets/Services/SystemShortcuts.cs                 # no CreateDirectory, TryAddToFolder
Pickets/FenceWindow.xaml.cs                         # AddSystemShortcuts_Click, RefreshMenuChecks
docs/specs/items.md                                 # ITEM-141
docs/specs/portals.md                               # PORTAL-024
tests/Pickets.Tests/Specs/ItemSpecTests.cs          # ITEM-141, PORTAL-024
tests/Pickets.UiTests/Specs/ItemSpecUiTests.cs      # ITEM-141, PORTAL-024 (wiring)
```

**Structure Decision**: existing files only.

## Complexity Tracking

None.
