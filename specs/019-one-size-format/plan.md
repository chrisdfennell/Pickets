# Implementation Plan: One file size format everywhere

**Branch**: `019-one-size-format` | **Date**: 2026-12-03 | **Spec**: [spec.md](spec.md)

**Input**: Feature specification from `/specs/019-one-size-format/spec.md`

## Summary

`ItemDetails.Size` (list view) and `QuickLookWindow.Size` (Quick Look and, through `QuickLookWindow.Details`, the
tooltip) format sizes differently. Make `ItemDetails.Size` the one formatter with the agreed format and have
`QuickLookWindow.Details` call it; remove `QuickLookWindow.Size`.

## Technical Context

**Language/Version**: C# 12 on .NET 8

**Primary Dependencies**: none new

**Storage**: N/A

**Testing**: `tests/Pickets.Tests/ItemDetailsTests.cs` (ITEM-122) and `tests/Pickets.Tests/Specs/FindSpecTests.cs`
(FIND-022), in US English

**Target Platform**: Windows 10/11, x64 and arm64

**Project Type**: desktop app

**Performance Goals**: N/A

**Constraints**: monitor tiles keep their own byte format (MON, unchanged)

**Scale/Scope**: one formatter, one call site

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

- **I. Living spec**: ITEM-122 and FIND-022 rewritten first. Pass.
- **II. Spec Kit flow**: this folder. Pass.
- **III. Test-first, cited**: both tests expect the new text and fail first. Pass.
- **IV–V**: no effect. Pass.
- **VI. Accessible and clear**: one wording, correct singular. Pass.
- **VII. Simple**: one formatter instead of two. Pass.

## Project Structure

### Documentation (this feature)

```text
specs/019-one-size-format/
├── spec.md
├── checklists/requirements.md
├── plan.md              # This file
└── tasks.md
```

### Source Code (repository root)

```text
Pickets/Services/ItemDetails.cs                  # Size
Pickets/Dialogs/QuickLookWindow.xaml.cs          # Details uses ItemDetails.Size
docs/specs/items.md, docs/specs/find.md          # ITEM-122, FIND-022
tests/Pickets.Tests/ItemDetailsTests.cs, tests/Pickets.Tests/Specs/FindSpecTests.cs
```

**Structure Decision**: existing files only.

## Complexity Tracking

None.
