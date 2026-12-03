---

description: "Task list for the caption button when the window opens maximized"
---

# Tasks: The caption button is right when the window opens maximized

**Input**: Design documents from `/specs/025-maximized-caption-button/`

**Prerequisites**: plan.md, spec.md (Living Spec Changes: APP-002 changed)

**Tests**: MANDATORY (constitution III).

## Format: `[ID] [P?] [Story] Description`

## Phase 1: Living spec

- [x] T001 Rewrite APP-002 in docs/specs/app.md exactly as the Living Spec Changes table says

## Phase 2: User Story 1 - A maximized window offers Restore from the start (Priority: P1) 🎯 MVP

- [x] T002 [US1] In tests/Pickets.UiTests/Specs/AppSpecUiTests.cs, right after "it opens maximized as saved": the
  caption button is read as `Restore` (APP-002)
- [x] T003 [US1] Run it: it fails
- [x] T004 [US1] ApplyWindowStateLook in Pickets/MainWindow.Hub.cs, called from StateChanged and after
  RestoreWindowPlacement
- [x] T005 [US1] Run the app UI tests: they pass

## Phase 3: Validate

- [x] T006 `pwsh tools/spec-check.ps1` passes (strict)
- [x] T007 `dotnet test tests/Pickets.Tests -c Release` passes
- [x] T008 Mutation check: the failing run in T003
- [x] T009 Converge: spec, plan, tasks and code agree

## Converge

- Converged on 2026-12-03; the mutation check is the failing run in T003. The glyph bytes were compared before and after the move (unchanged).
