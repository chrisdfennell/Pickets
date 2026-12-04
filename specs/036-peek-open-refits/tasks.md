---

description: "Task list for refitting a Keep-fitted fence opened from a peek"
---

# Tasks: A Keep-fitted fence opened from a peek is refitted

**Input**: Design documents from `/specs/036-peek-open-refits/`

**Prerequisites**: plan.md, spec.md (Living Spec Changes: FENCE-072 changed)

**Tests**: MANDATORY (constitution III).

## Format: `[ID] [P?] [Story] Description`

## Phase 1: Living spec

- [x] T001 Rewrite FENCE-072 in docs/specs/fences.md exactly as the Living Spec Changes table says

## Phase 2: User Story 1 - Opening for good from a peek fits the tiles (Priority: P1) 🎯 MVP

- [x] T002 [US1] UI test in tests/Pickets.UiTests/Specs/FenceSpecUiTests.cs: Keep fitted on, rolled up, items added,
  peek, open for good; the fence grows and shows no scrollbar (FENCE-072)
- [x] T003 [US1] Run it: it fails
- [x] T004 [US1] QueueAutoFit in ToggleCollapsed's peek branch (Pickets/FenceWindow.xaml.cs)
- [x] T005 [US1] Run the fence UI tests: they pass

## Phase 3: Validate

- [x] T006 `pwsh tools/spec-check.ps1` passes (strict)
- [x] T007 `dotnet test tests/Pickets.Tests -c Release` passes
- [x] T008 Mutation check: the failing run in T003
- [x] T009 Converge: spec, plan, tasks and code agree

## Converge

- Converged on 2026-12-04; the mutation check is the failing run in T003 (the fence stayed 150 px tall with a
  scrollbar). The peek, roll-up, fit and Keep fitted UI tests pass.
