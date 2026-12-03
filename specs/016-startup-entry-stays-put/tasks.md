---

description: "Task list for the startup entry staying with the copy that owns it"
---

# Tasks: The startup entry stays with the copy that owns it

**Input**: Design documents from `/specs/016-startup-entry-stays-put/`

**Prerequisites**: plan.md, spec.md (Living Spec Changes: CFG-041 changed)

**Tests**: MANDATORY (constitution III).

## Format: `[ID] [P?] [Story] Description`

## Phase 1: Living spec

- [x] T001 Rewrite CFG-041 in docs/specs/config.md exactly as the Living Spec Changes table says (no [manual] tag:
  the decision is tested)

## Phase 2: User Story 1 - Trying a portable copy doesn't take over startup (Priority: P1) 🎯 MVP

- [x] T002 [US1] Unit test in tests/Pickets.Tests/Specs/ConfigSpecTests.cs: StartupHelper.ShouldRefreshAtStart for
  the five acceptance scenarios, quoted and unquoted, different case (CFG-041)
- [x] T003 [US1] Add ShouldRefreshAtStart with today's rule (setting on or entry exists); run: it fails
- [x] T004 [US1] Give it the new rule, add RefreshAtStart, call it from MainWindow's start-up
- [x] T005 [US1] Run: it passes

## Phase 3: Validate

- [x] T006 `pwsh tools/spec-check.ps1` passes (strict)
- [x] T007 `dotnet test tests/Pickets.Tests -c Release` passes
- [x] T008 Mutation check: the failing run in T003
- [x] T009 Converge: spec, plan, tasks and code agree

## Converge

- Converged on 2026-12-03. The registry read and write stay untested on purpose (tests never touch the real Run key); the decision that changed is tested on every scenario.
