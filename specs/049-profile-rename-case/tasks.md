---

description: "Task list for renaming a profile to its own name in another letter case"
---

# Tasks: A profile can be renamed to its own name in another letter case

**Input**: Design documents from `/specs/049-profile-rename-case/`

**Prerequisites**: plan.md, spec.md (Living Spec Changes: PROF-014 changed)

**Tests**: MANDATORY (constitution III).

## Format: `[ID] [P?] [Story] Description`

## Phase 1: Living spec

- [x] T001 Rewrite PROF-014 in docs/specs/profiles.md exactly as the Living Spec Changes table says

## Phase 2: User Story 1 - Fixing a profile name's letter case (Priority: P1) 🎯 MVP

- [x] T002 [US1] Unit test in tests/Pickets.Tests/Specs/ProfileSpecTests.cs: ProfileNameTaken for the three
  acceptance scenarios (PROF-014)
- [x] T003 [US1] Add ProfileNameTaken with today's rule (every profile counts); run: it fails
- [x] T004 [US1] Leave the renamed profile out; AskProfileName uses it and RenameProfile passes the profile
  (Pickets/MainWindow.Profiles.cs); run: it passes

## Phase 3: Validate

- [x] T005 `pwsh tools/spec-check.ps1` passes (strict)
- [x] T006 `dotnet test tests/Pickets.Tests -c Release` passes
- [x] T007 Mutation check: the failing run in T003
- [x] T008 Converge: spec, plan, tasks and code agree

## Converge

- Converged on 2026-12-04; the mutation check is the failing run in T003. The UI test of PROF-014 and PROF-030
  (`tests/Pickets.UiTests/Specs/ProfileSpecUiTests.cs`) checks names of other profiles and is unaffected.
