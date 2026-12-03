---

description: "Task list for the right update message for an installed copy"
---

# Tasks: The right update message for an installed copy

**Input**: Design documents from `/specs/014-update-no-installer-message/`

**Prerequisites**: plan.md, spec.md (Living Spec Changes: UPD-011 changed, UPD-015 new)

**Tests**: MANDATORY (constitution III).

## Format: `[ID] [P?] [Story] Description`

## Phase 1: Living spec

- [x] T001 Rewrite UPD-011 and add UPD-015 in docs/specs/updates.md exactly as the Living Spec Changes table says

## Phase 2: User Story 1 - The update window tells an installed copy the truth (Priority: P1) 🎯 MVP

- [x] T002 [US1] Unit test in tests/Pickets.Tests/Specs/UpdateSpecTests.cs: UpdateDialog.Subtitle for a portable copy
  (UPD-011), an installed copy without an installer (UPD-015) and with one, for everyone and just for me (UPD-012)
- [x] T003 [US1] Add Subtitle returning today's two texts; run: the UPD-015 test fails
- [x] T004 [US1] Give Subtitle its third outcome and use it in the UpdateDialog constructor
- [x] T005 [US1] Run the update tests: they pass

## Phase 3: Validate

- [x] T006 `pwsh tools/spec-check.ps1` passes (strict)
- [x] T007 `dotnet test tests/Pickets.Tests -c Release` passes
- [x] T008 Mutation check: the failing run in T003
- [x] T009 Converge: spec, plan, tasks and code agree

## Converge

- Converged on 2026-12-03. UPD-012 keeps its [manual] tag for the Install now button on a real installed copy; its message text is now unit-tested too.
