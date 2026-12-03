---

description: "Task list for README agreeing with the living spec"
---

# Tasks: README agrees with the living spec

**Input**: Design documents from `/specs/018-readme-matches-spec/`

**Prerequisites**: plan.md, spec.md (Living Spec Changes: none changed; README follows six requirements)

**Tests**: none new (no requirement changes).

## Format: `[ID] [P?] [Story] Description`

## Phase 1: Living spec

- [x] T001 Confirm MON-153, MON-157, KEY-001, UPD-002, REL-001 and REL-040 say what the code does (nothing to change)

## Phase 2: User Story 1 - README tells the truth (Priority: P1) 🎯 MVP

- [x] T002 [P] [US1] README "Light on your PC": rolled-up monitors keep graphs going; fullscreen pause
- [x] T003 [P] [US1] README "Global shortcuts": four shortcuts
- [x] T004 [P] [US1] README "Updates itself": shortly after start and once a day
- [x] T005 [P] [US1] README "Build and run": CI builds on every push and pull request, publishes for tags

## Phase 3: Validate

- [x] T006 `pwsh tools/spec-check.ps1` passes (strict, including American English in README)
- [x] T007 Converge: each sentence matches its requirement

## Converge

- Converged on 2026-12-03: each of the four sentences now says what its requirements say.
