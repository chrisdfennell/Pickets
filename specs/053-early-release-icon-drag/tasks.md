---

description: "Task list for handing an early-released icon right-drag back to Explorer"
---

# Tasks: An icon right-drag released before the icon check still reaches Explorer

**Input**: Design documents from `/specs/053-early-release-icon-drag/`

**Prerequisites**: plan.md, spec.md (Living Spec Changes: DESK-077 changed)

**Tests**: MANDATORY (constitution III).

## Format: `[ID] [P?] [Story] Description`

## Phase 1: Living spec

- [x] T001 Write DESK-077 into docs/specs/desktop.md exactly as the Living Spec Changes table says

## Phase 2: User Story 1 - A quick right-drag of an icon still gets Explorer's menu (Priority: P1) 🎯 MVP

- [x] T002 [US1] In tests/Pickets.Tests/Specs/DesktopSpecTests.cs (`Right_presses_on_Windows_icons_go_back_to_Explorer`),
  call `ShowsMenu` with a counting hand-back: started on an icon before the check → no menu and one hand-back, also
  for a box under 16 × 16; started on empty desktop, or the check already ran → no hand-back and the menu as
  DESK-074 says (cite DESK-077)
- [x] T003 [US1] Add the hand-back argument to `ShowsMenu` in Pickets/Services/DesktopRightDragFenceSelector.cs
  without calling it; run the test: it fails
- [x] T004 [US1] Call the hand-back for a start on an icon before the size test; add the `HandBackDrag` seam and
  `ReplayRightDrag` (one marked `SendInput` batch: move to start, right down, move to release, right up) and pass
  `() => HandBackDrag(start, end)` from the release branch of `MouseHookProc` in
  Pickets/Services/DesktopRightDragFenceSelector.cs; the test passes

## Phase 3: Validate

- [x] T005 `pwsh tools/spec-check.ps1` passes (strict)
- [x] T006 `dotnet test tests/Pickets.Tests -c Release` passes
- [x] T007 Mutation check: the failing run in T003
- [x] T008 Converge: spec, plan, tasks and code agree

## Dependencies

T001 → T002 → T003 → T004 → T005–T008. One story, one file each: nothing runs in parallel.
