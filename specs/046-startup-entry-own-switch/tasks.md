---

description: "Task list for the startup entry changing only with its own switch"
---

# Tasks: Only the Start with Windows switch changes the startup entry

**Input**: Design documents from `/specs/046-startup-entry-own-switch/`

**Prerequisites**: plan.md, spec.md (Living Spec Changes: CFG-042 added)

**Tests**: MANDATORY (constitution III).

## Format: `[ID] [P?] [Story] Description`

## Phase 1: Living spec

- [x] T001 Add CFG-042 to docs/specs/config.md exactly as the Living Spec Changes table says (no [manual] tag: the
  decision is tested)

## Phase 2: User Story 1 - Other switches leave the startup entry alone (Priority: P1) 🎯 MVP

- [x] T002 [US1] Unit test in tests/Pickets.Tests/Specs/ConfigSpecTests.cs: StartupHelper.SwitchChangesEntry for the
  four acceptance scenarios (CFG-042)
- [x] T003 [US1] Add SwitchChangesEntry with today's rule (always write); run: it fails
- [x] T004 [US1] Give it the new rule; remember the shown value in InitHub and use the decision in Setting_Changed
  (Pickets/MainWindow.Hub.cs)
- [x] T005 [US1] Run: it passes

## Phase 3: Validate

- [x] T006 `pwsh tools/spec-check.ps1` passes (strict)
- [x] T007 `dotnet test tests/Pickets.Tests -c Release` passes
- [x] T008 Mutation check: the failing run in T003
- [x] T009 Converge: spec, plan, tasks and code agree

## Converge

- Converged on 2026-12-04; the mutation check is the failing run in T003. The registry write stays untested on
  purpose (tests never touch the real Run key); the decision that changed is tested on every scenario.
