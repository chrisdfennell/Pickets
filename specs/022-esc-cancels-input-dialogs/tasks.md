---

description: "Task list for Esc cancelling input dialogs"
---

# Tasks: Esc cancels input dialogs

**Input**: Design documents from `/specs/022-esc-cancels-input-dialogs/`

**Prerequisites**: plan.md, spec.md (Living Spec Changes: APP-097 new)

**Tests**: MANDATORY (constitution III).

## Format: `[ID] [P?] [Story] Description`

## Phase 1: Living spec

- [x] T001 Add APP-097 to docs/specs/app.md exactly as the Living Spec Changes table says

## Phase 2: User Story 1 - Esc backs out of an input dialog (Priority: P1) 🎯 MVP

- [x] T002 [US1] In tests/Pickets.Tests/Specs/AppSpecTests.cs: the Cancel button is the Esc button (IsCancel) (APP-097)
- [x] T003 [US1] Run it: it fails
- [x] T004 [US1] Add IsCancel="True" to Cancel in Pickets/Dialogs/InputDialog.xaml
- [x] T005 [US1] Run it: it passes

## Phase 3: Validate

- [x] T006 `pwsh tools/spec-check.ps1` passes (strict)
- [x] T007 `dotnet test tests/Pickets.Tests -c Release` passes
- [x] T008 Mutation check: the failing run in T003
- [x] T009 Converge: spec, plan, tasks and code agree

## Converge

- Converged on 2026-12-03; the mutation check is the failing run in T003.
