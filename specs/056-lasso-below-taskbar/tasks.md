# Tasks: The lasso and the right-drag box leave the taskbar alone

## Phase 1: Living spec

- [x] T001 Write DESK-123 into docs/specs/desktop.md as in the spec's table

## Phase 2: User Story 1 (P1)

- [x] T002 [US1] UI test `The_overlays_leave_the_taskbars_alone_and_the_lasso_stays_above_the_fences` in
  tests/Pickets.UiTests/Specs/DesktopSpecUiTests.cs, with the taskbar check in ScreenOverlay replaceable
- [x] T003 [US1] Run it against the old overlay: it fails (the taskbars drop)
- [x] T004 [US1] Pickets/Services/ScreenOverlay.cs: `NonRudeHWND`, and the lasso below the taskbars; the test passes

## Phase 3: Validate

- [x] T005 `pwsh tools/spec-check.ps1` passes
- [x] T006 `dotnet test tests/Pickets.Tests -c Release` passes
- [x] T007 `dotnet test tests/Pickets.UiTests -c Release` passes
- [x] T008 Converge: spec, plan, tasks and code agree
