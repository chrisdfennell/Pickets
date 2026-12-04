# Implementation Plan: Right-drag leaves Windows' desktop icons to Explorer

**Branch**: `040-right-drag-leaves-icons` | **Date**: 2026-12-04 | **Spec**: [spec.md](spec.md)

**Input**: Feature specification from `/specs/040-right-drag-leaves-icons/spec.md`

## Summary

`DesktopRightDragFenceSelector.MouseHookProc` (`Pickets/Services/DesktopRightDragFenceSelector.cs`) takes every
right press for which `DesktopHelper.IsLikelyDesktopUnderCursor()` is true; that only checks the window under the
mouse belongs to Progman/WorkerW, so an icon's list view passes. Take the press only while Windows' icons are hidden,
checked first with `DesktopHelper.AreIconsVisible()` (a local `IsWindowVisible`, the same check the lasso's hook
already makes). The two checks become test seams (`IconsVisible`, `DesktopUnderCursor`) so a unit test can feed a
right press through the hook. README's "right-drag a rectangle on empty desktop" gets the same condition.

## Technical Context

**Language/Version**: C# 12 on .NET 8

**Primary Dependencies**: WPF; Win32 low-level mouse hook

**Storage**: none

**Testing**: xUnit unit test in `tests/Pickets.Tests/Specs/DesktopSpecTests.cs` that feeds `WM_RBUTTONDOWN` to
`MouseHookProc` with icons showing and hidden (no real hook, no real desktop)

**Target Platform**: Windows 10/11, x64 and arm64

**Project Type**: desktop app

**Performance Goals**: the hook stays cheap: no cross-process calls

**Constraints**: never block the hook thread

**Scale/Scope**: one condition, two seams, one README line

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

- **I. Living spec**: DESK-070 sharpened, DESK-077 added, README updated with them. Pass.
- **II. Spec Kit flow**: this folder. Pass.
- **III. Test-first, cited**: the DESK-077 test fails while the press is taken with icons showing. Pass.
- **IV. User's files and desktop**: the desktop is left alone while Windows' icons show. Pass.
- **V–VI**: no effect. Pass.
- **VII. Simple**: two static seams, no new types. Pass.

## Project Structure

### Documentation (this feature)

```text
specs/040-right-drag-leaves-icons/
├── spec.md
├── checklists/requirements.md
├── plan.md              # This file
└── tasks.md
```

### Source Code (repository root)

```text
Pickets/Services/DesktopRightDragFenceSelector.cs   # the condition, IconsVisible/DesktopUnderCursor seams
docs/specs/desktop.md                               # DESK-070, DESK-077
README.md                                           # "Create a fence" line
tests/Pickets.Tests/Specs/DesktopSpecTests.cs       # DESK-077
```

**Structure Decision**: existing files only.

## Complexity Tracking

None.

## Revision: option A (2026-12-04)

The maintainer chose to keep right-drag on empty desktop working while Windows' icons show. The hook still decides
cheaply (desktop window under the cursor) and takes the press; when the icons show it queues `ResolvePress` on the
UI thread (the hook runs on that thread, so this is just the next queued work item), which asks
`DesktopHelper.IsEmptyDesktopAt` (LVM_HITTEST into Explorer, the same check the double-click toggle uses). On an
icon, or when Explorer can't be asked, it replays a marked right press (`HandBack`) so Explorer gets the press and the
rest of the drag; on empty desktop nothing changes. A box released before the check ran asks the same question in
the menu step (`ShowsMenu`). Seams for tests: `IconsVisible`, `DesktopUnderCursor`, `EmptyDesktopAt`, `Post`,
`HandBack`; the tests never send real input.
