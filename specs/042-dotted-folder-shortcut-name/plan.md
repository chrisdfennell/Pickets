# Implementation Plan: Shortcuts to folders keep the folder's whole name

**Branch**: `042-dotted-folder-shortcut-name` | **Date**: 2026-12-04 | **Spec**: [spec.md](spec.md)

**Input**: Feature specification from `/specs/042-dotted-folder-shortcut-name/spec.md`

## Summary

`CompleteOffDesktopDrop` in `Pickets/FenceWindow.xaml.cs` names every shortcut
`$"{Path.GetFileNameWithoutExtension(src)}.lnk"`, which cuts a folder's name at its last dot. Split the naming into
`FenceWindow.ShortcutNameFor(src)`: a folder's whole name (`Path.GetFileName`), a file's name without its extension,
plus `.lnk`; the drop uses it.

## Technical Context

**Language/Version**: C# 12 on .NET 8

**Primary Dependencies**: WPF

**Storage**: the user's desktop folder (the shortcut file)

**Testing**: xUnit unit test in `tests/Pickets.Tests/Specs/ItemSpecTests.cs` with real temp folders and files

**Target Platform**: Windows 10/11, x64 and arm64

**Project Type**: desktop app

**Performance Goals**: N/A

**Constraints**: file shortcuts keep their names

**Scale/Scope**: one static method, one call site

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

- **I. Living spec**: ITEM-046 sharpened first. Pass.
- **II. Spec Kit flow**: this folder. Pass.
- **III. Test-first, cited**: the ITEM-046 test fails with the old naming. Pass.
- **IV. User's files**: the shortcut is only made on the user's drop, as before. Pass.
- **V–VI**: no effect. Pass.
- **VII. Simple**: one static method. Pass.

## Project Structure

### Documentation (this feature)

```text
specs/042-dotted-folder-shortcut-name/
├── spec.md
├── checklists/requirements.md
├── plan.md              # This file
└── tasks.md
```

### Source Code (repository root)

```text
Pickets/FenceWindow.xaml.cs                         # ShortcutNameFor, CompleteOffDesktopDrop
docs/specs/items.md                                 # ITEM-046
tests/Pickets.Tests/Specs/ItemSpecTests.cs          # ITEM-046
```

**Structure Decision**: existing files only.

## Complexity Tracking

None.
