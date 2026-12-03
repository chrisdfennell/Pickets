# Implementation Plan: Auto-Import puts folders in Documents

**Branch**: `013-auto-import-folders` | **Date**: 2026-12-03 | **Spec**: [spec.md](spec.md)

**Input**: Feature specification from `/specs/013-auto-import-folders/spec.md`

## Summary

`AutoImportDesktop_Click` in `Pickets/MainWindow.xaml.cs` calls `DesktopRules.IsExecutableItem` on every item,
folders included. Move the choice into a small `DesktopRules.AutoImportFence(path, isSpecial)` that returns
"System", "Apps" or "Documents" and checks for a folder first, so it can be unit-tested; the click handler uses it.

## Technical Context

**Language/Version**: C# 12 on .NET 8

**Primary Dependencies**: WPF; no third-party packages

**Storage**: fences in config.json (which fence an item lands in)

**Testing**: unit test in `tests/Pickets.Tests/Specs/OrganizeSpecTests.cs` (temp folder); the sandboxed UI test
`Auto_import_sorts_the_desktop_into_Apps_and_Documents` updated for the new counts

**Target Platform**: Windows 10/11, x64 and arm64

**Project Type**: desktop app

**Performance Goals**: N/A

**Constraints**: other items sort exactly as before

**Scale/Scope**: one helper, one call site

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

- **I. Living spec**: ORG-060 rewritten first. Pass.
- **II. Spec Kit flow**: this folder. Pass.
- **III. Test-first, cited**: unit and UI tests expect `Tools.exe` in Documents and fail first. Pass.
- **IV. User's files**: nothing on disk moves; only which fence shows the item. Pass.
- **V–VI**: no effect. Pass.
- **VII. Simple**: one static helper next to the rules it mirrors. Pass.

## Project Structure

### Documentation (this feature)

```text
specs/013-auto-import-folders/
├── spec.md
├── checklists/requirements.md
├── plan.md              # This file
└── tasks.md
```

### Source Code (repository root)

```text
Pickets/Services/DesktopRules.cs                       # AutoImportFence
Pickets/MainWindow.xaml.cs                             # AutoImportDesktop_Click uses it
docs/specs/organize.md                                 # ORG-060
tests/Pickets.Tests/Specs/OrganizeSpecTests.cs         # ORG-060 unit test
tests/Pickets.UiTests/Specs/OrganizeSpecUiTests.cs     # ORG-060 sandboxed counts
```

**Structure Decision**: existing files only.

## Complexity Tracking

None.
