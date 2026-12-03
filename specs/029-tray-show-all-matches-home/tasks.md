---

description: "Task list for Show All Fences doing the same everywhere"
---

# Tasks: Show All Fences does the same everywhere

**Input**: Design documents from `/specs/029-tray-show-all-matches-home/`

**Prerequisites**: plan.md, spec.md (Living Spec Changes: APP-052 changed)

**Tests**: MANDATORY (constitution III).

## Format: `[ID] [P?] [Story] Description`

## Phase 1: Living spec

- [x] T001 Rewrite APP-052 in docs/specs/app.md exactly as the Living Spec Changes table says

## Phase 2: User Story 1 - A closed fence stays closed (Priority: P1) 🎯 MVP

- [x] T002 [US1] Change the APP-052 test in tests/Pickets.UiTests/Specs/AppSpecUiTests.cs: after Show All Fences the
  closed fence stays closed and hidden, the open one shows
- [x] T003 [US1] Run it: it fails
- [x] T004 [US1] ShowAll_Click in Pickets/MainWindow.xaml.cs only shows (no reopen)
- [x] T005 [US1] Run it: it passes

## Phase 3: Validate

- [x] T006 `pwsh tools/spec-check.ps1` passes (strict)
- [x] T007 `dotnet test tests/Pickets.Tests -c Release` passes
- [x] T008 Mutation check: the failing run in T003
- [x] T009 Converge: spec, plan, tasks and code agree

## Converge

- Converged on 2026-12-03; the mutation check is the failing run in T003. One unrelated sandboxed tray test (Hiding_to_the_tray_and_starting_again_brings_the_window_back) failed once in the group run and passed on two reruns: flaky, not caused by this change.
