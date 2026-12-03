---

description: "Task list for the Welcome showing the user's shortcuts"
---

# Tasks: The Welcome shows your shortcuts

**Input**: Design documents from `/specs/028-welcome-shows-your-shortcuts/`

**Prerequisites**: plan.md, spec.md (Living Spec Changes: APP-081 changed)

**Tests**: MANDATORY (constitution III).

## Format: `[ID] [P?] [Story] Description`

## Phase 1: Living spec

- [x] T001 Rewrite APP-081 in docs/specs/app.md exactly as the Living Spec Changes table says

## Phase 2: User Story 1 - The tour teaches the keys that work (Priority: P1) 🎯 MVP

- [x] T002 [US1] Test in tests/Pickets.Tests/Specs/AppSpecTests.cs: changed shortcuts appear; shortcuts off name
  Search fences and Hide all fences and no keys (APP-081)
- [x] T003 [US1] Run it: it fails
- [x] T004 [US1] Named Runs in WelcomeDialog.xaml; WelcomeDialog(AppOptions? options = null) fills them; ShowWelcome
  passes _config.Options
- [x] T005 [US1] Run the app tests (unit and the welcome UI tests): they pass

## Phase 3: Validate

- [x] T006 `pwsh tools/spec-check.ps1` passes (strict)
- [x] T007 `dotnet test tests/Pickets.Tests -c Release` passes
- [x] T008 Mutation check: the failing run in T003
- [x] T009 Converge: spec, plan, tasks and code agree

## Converge

- Converged on 2026-12-03; the mutation check is the failing run in T003 (the fixed Runs).
