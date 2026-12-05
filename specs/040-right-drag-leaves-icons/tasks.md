---

description: "Task list for right-drag leaving Windows' icons to Explorer"
---

# Tasks: Right-drag leaves Windows' desktop icons to Explorer

**Input**: Design documents from `/specs/040-right-drag-leaves-icons/`

**Prerequisites**: plan.md, spec.md (Living Spec Changes: DESK-070 changed, DESK-077 added)

**Tests**: MANDATORY (constitution III).

## Format: `[ID] [P?] [Story] Description`

## Phase 1: Living spec

- [x] T001 Write DESK-070 and DESK-077 into docs/specs/desktop.md exactly as the Living Spec Changes table says, and
  the same condition into README.md's "Create a fence" line

## Phase 2: User Story 1 - Right-dragging an icon works as in Windows (Priority: P1) 🎯 MVP

- [x] T002 [US1] Unit test in tests/Pickets.Tests/Specs/DesktopSpecTests.cs: a right press fed to MouseHookProc with
  icons showing is passed on and arms nothing; with icons hidden it is taken (DESK-077)
- [x] T003 [US1] Add the IconsVisible/DesktopUnderCursor seams with the old condition; run the test: it fails
- [x] T004 [US1] Take the press only while the icons are hidden in Pickets/Services/DesktopRightDragFenceSelector.cs;
  the test passes

## Phase 3: Validate

- [x] T005 `pwsh tools/spec-check.ps1` passes (strict)
- [x] T006 `dotnet test tests/Pickets.Tests -c Release` passes
- [x] T007 Mutation check: the failing run in T003
- [x] T008 Converge: spec, plan, tasks and code agree

## Phase 4: Option A, the maintainer's choice (2026-12-04)

- [x] T009 Rewrite DESK-070 and DESK-077 in docs/specs/desktop.md as the updated Living Spec Changes table says, and
  README.md's "Create a fence" line to match
- [x] T010 [US1] [US2] Replace the unit test in tests/Pickets.Tests/Specs/DesktopSpecTests.cs: with icons showing a
  press is taken, an icon check is queued, a press on an icon is handed back and the rest of the drag passes, empty
  desktop keeps the box; icons hidden queue no check; ShowsMenu refuses a box that started on an icon
- [x] T011 Add the EmptyDesktopAt/Post/HandBack/ShowsMenu seams with the old behavior; the test fails (the press
  went straight to Explorer)
- [x] T012 Take the press again while the icons show, queue ResolvePress, hand presses on icons back, check the start
  before a menu released early, in Pickets/Services/DesktopRightDragFenceSelector.cs; the test passes
- [x] T013 Mutation checks: without HandBack, and without the start check in ShowsMenu, the test fails
- [x] T014 `pwsh tools/spec-check.ps1` and `dotnet test tests/Pickets.Tests -c Release` pass; the desktop UI tests
  pass

## Converge

- Converged on 2026-12-04; the mutation check is the failing run in T003 (seams in place, old condition). The
  icon-under-the-mouse option was not taken: it needs LVM_HITTEST, which must not run in the hook. README's
  "Create a fence" line says the same as DESK-077.
- Converged again after option A: DESK-070 and DESK-077 match the code; both mutations fail the test.
