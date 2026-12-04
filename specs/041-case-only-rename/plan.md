# Implementation Plan: A case-only rename in Explorer is followed

**Branch**: `041-case-only-rename` | **Date**: 2026-12-04 | **Spec**: [spec.md](spec.md)

**Input**: Feature specification from `/specs/041-case-only-rename/spec.md`

## Summary

`SettlePendingRenames` in `Pickets/MainWindow.xaml.cs` skips a pending rename when the old path still exists ("saved
in place"). On a case-insensitive file system the old path of a case-only rename always exists. Split the decision
into `MainWindow.SettleRename(oldPath, newPath)` (saved in place / renamed / gone) and treat old and new paths that
differ only in case as renamed when the new one exists; `SettlePendingRenames` calls it.

## Technical Context

**Language/Version**: C# 12 on .NET 8

**Primary Dependencies**: WPF; FileSystemWatcher

**Storage**: config.json `ItemPaths` (the new spelling is saved, as for any rename)

**Testing**: xUnit unit test in `tests/Pickets.Tests/Specs/DesktopSpecTests.cs` with real files in a temp folder
(a real case-only rename on the real file system); the sandboxed app test
`A_file_renamed_in_explorer_stays_in_its_fence` in `tests/Pickets.UiTests/Specs/ItemSpecUiTests.cs` extended for the wiring

**Target Platform**: Windows 10/11, x64 and arm64

**Project Type**: desktop app

**Performance Goals**: N/A

**Constraints**: a save by renaming away and back stays a save in place

**Scale/Scope**: one static method, one call site

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

- **I. Living spec**: DESK-062 sharpened first. Pass.
- **II. Spec Kit flow**: this folder. Pass.
- **III. Test-first, cited**: the DESK-062 test fails while case-only renames count as saves in place. Pass.
- **IV. User's files**: only the fence's record of the path changes. Pass.
- **V–VI**: no effect. Pass.
- **VII. Simple**: one static method. Pass.

## Project Structure

### Documentation (this feature)

```text
specs/041-case-only-rename/
├── spec.md
├── checklists/requirements.md
├── plan.md              # This file
└── tasks.md
```

### Source Code (repository root)

```text
Pickets/MainWindow.xaml.cs                          # SettleRename, SettlePendingRenames
docs/specs/desktop.md                               # DESK-062
tests/Pickets.Tests/Specs/DesktopSpecTests.cs       # DESK-062
tests/Pickets.UiTests/Specs/ItemSpecUiTests.cs      # DESK-062 (the sandboxed app)
```

**Structure Decision**: existing files only.

## Complexity Tracking

None.
