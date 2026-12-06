# Implementation Plan: An icon right-drag released before the icon check still reaches Explorer

**Branch**: `codex-review-fixes` | **Date**: 2026-12-05 | **Spec**: [spec.md](spec.md)

**Input**: Feature specification from `/specs/053-early-release-icon-drag/spec.md`

## Summary

In `DesktopRightDragFenceSelector.MouseHookProc` (`Pickets/Services/DesktopRightDragFenceSelector.cs`), a release that
comes before the queued `ResolvePress` clears `_rightDownOnDesktop`, so `ResolvePress` later does nothing; the menu
step asks `ShowsMenu`, which (started on an icon) only says "no menu". The swallowed press and drag never reach
Explorer.

Fix: `ShowsMenu` gets a fourth argument, the hand-back for that drag. When the start still had to be checked and
it isn't empty desktop, it calls the hand-back and returns false, before the size test (the drag was Explorer's
whatever its size). The release branch passes `() => HandBackDrag(start, end)`; `HandBackDrag` is a new static seam
whose real version, `ReplayRightDrag`, sends one `SendInput` batch, all marked with `InjectedMarker` so the hook lets
it through: move to the start, right down, move to the release point, right up (absolute coordinates over the
virtual desktop).

## Technical Context

**Language/Version**: C# 12 on .NET 8

**Primary Dependencies**: WPF; Win32 low-level mouse hook, `SendInput`

**Storage**: none

**Testing**: xUnit, `tests/Pickets.Tests/Specs/DesktopSpecTests.cs`
(`Right_presses_on_Windows_icons_go_back_to_Explorer`): `ShowsMenu` with a counting hand-back. No real input is
sent; whether Explorer shows its menu for the replayed drag is the `[manual]` part (real desktop).

**Target Platform**: Windows 10/11, x64 and arm64

**Project Type**: desktop app

**Performance Goals**: the hook does no more work than before (the hand-back runs on the UI thread, in the menu
step that already asks Explorer)

**Constraints**: never block the hook thread; never ask Explorer inside the hook

**Scale/Scope**: one method's signature, one seam, one replay helper

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

- **I. Living spec**: DESK-077's text gets the early-release hand-back. Pass.
- **II. Spec Kit flow**: this folder. Pass.
- **III. Test-first, cited**: the DESK-077 assertion on the hand-back fails with today's `ShowsMenu`. Pass.
- **IV. User's files and desktop**: Explorer gets back a gesture on its own icons; only Explorer acts on it (its
  menu asks before anything is moved). Pass.
- **V–VI**: no effect. Pass.
- **VII. Simple**: one argument, one seam, no new types. Pass.

## Project Structure

### Documentation (this feature)

```text
specs/053-early-release-icon-drag/
├── spec.md
├── checklists/requirements.md
├── plan.md              # This file
└── tasks.md
```

No research.md, data-model.md or contracts: nothing unknown, no data, no interface.

### Source Code (repository root)

```text
Pickets/Services/DesktopRightDragFenceSelector.cs   # ShowsMenu hand-back, HandBackDrag seam, ReplayRightDrag
docs/specs/desktop.md                               # DESK-077
tests/Pickets.Tests/Specs/DesktopSpecTests.cs       # DESK-077
```

**Structure Decision**: existing files only.

## Complexity Tracking

None.
