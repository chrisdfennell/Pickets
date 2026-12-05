---

description: "Task list for fitting a rolled-up fence moving its stack along"
---

# Tasks: Fitting a rolled-up fence moves its stack along

**Input**: Design documents from `/specs/035-fit-rolled-up-in-stack/`

**Prerequisites**: plan.md, spec.md (Living Spec Changes: FENCE-070, FENCE-074 changed)

**Tests**: MANDATORY (constitution III).

## Format: `[ID] [P?] [Story] Description`

## Phase 1: Living spec

- [x] T001 Rewrite FENCE-070 and FENCE-074 in docs/specs/fences.md exactly as the Living Spec Changes table says

## Phase 2: User Story 1 - Keep fitted on a rolled-up fence pushes the stack down (Priority: P1) 🎯 MVP

- [x] T002 [US1] UI test in tests/Pickets.UiTests/Specs/FenceSpecUiTests.cs: Keep fitted on a rolled-up fence with a
  fence stacked under it; it opens and fits, the fence below sits under its new bottom (FENCE-074, FENCE-091)
- [x] T003 [US1] Run it: it fails
- [x] T004 [US1] `_heightAnimating` in AnimateHeight; QueueAutoFit waits for the animation's end

## Phase 3: User Story 2 - Fit to contents opens like the title bar (Priority: P1)

- [x] T005 [US2] UI test in tests/Pickets.UiTests/Specs/FenceSpecUiTests.cs: Fit to contents on a rolled-up fence
  between an open fence above and one below, One open fence per stack on; the one above rolls up, the one below
  sits under the fitted fence (FENCE-070, FENCE-091, FENCE-093)
- [x] T006 [US2] Run it: it fails
- [x] T007 [US2] ToggleCollapsed(then); FitToContents_Click opens through it and fits in FitToContents
- [x] T008 Run the fence UI tests: they pass

## Phase 4: Validate

- [x] T009 `pwsh tools/spec-check.ps1` passes (strict)
- [x] T010 `dotnet test tests/Pickets.Tests -c Release` passes
- [x] T011 Mutation check: the failing runs in T003 and T006
- [x] T012 Converge: spec, plan, tasks and code agree

## Converge

- Converged on 2026-12-04. T003: on the unchanged code the fence below ended 392 px under the fitted fence's bottom
  edge (covered). T006: on the unchanged code the fence above stayed open. T011: without the animation check in
  QueueAutoFit the Keep fitted test fails again (-392 px); with the old non-animated open in Fit to contents (and
  the FENCE-093 asserts set aside) the fence below ends 294 px under the fitted fence. The fence, tab and monitor UI
  tests pass.
