---

description: "Task list for American English in the app"
---

# Tasks: American English in the app

**Input**: Design documents from `/specs/015-american-english-in-the-app/`

**Prerequisites**: plan.md, spec.md (Living Spec Changes: ITEM-094 changed, MON-177 new, REL-053 new)

**Tests**: MANDATORY (constitution III).

## Format: `[ID] [P?] [Story] Description`

## Phase 1: Living spec

- [x] T001 Rewrite ITEM-094, add MON-177 and REL-053 exactly as the Living Spec Changes table says

## Phase 2: User Story 1 - Everything the user reads is American English (Priority: P1) 🎯 MVP

- [x] T002 [P] [US1] ITEM-094 test in tests/Pickets.UiTests/Specs/ItemSpecUiTests.cs checks the whole first line
- [x] T003 [P] [US1] MON-177 unit test in tests/Pickets.Tests/Specs/MonitorSpecTests.cs reads the hint from
  Pickets/MainWindow.xaml
- [x] T004 [US1] Run them: they fail ("cancelled", "greyed")
- [x] T005 [US1] Fix the two strings and every British spelling in comments and test code
- [x] T006 [US1] Run them: they pass

## Phase 3: User Story 2 - British spellings can't come back (Priority: P2)

- [x] T007 [US2] REL-053 test in tests/Pickets.Tests/Specs/SpecKitSpecTests.cs: build.yml has the "American English in
  the app" step after Spec coverage, in the x64 build, over the listed file types; tools/spec-check.ps1 runs the same
- [x] T008 [US2] Run it: it fails
- [x] T009 [US2] Add the CI step and the scan in tools/spec-check.ps1
- [x] T010 [US2] Run it, and run the scan: nothing British found

## Phase 4: Validate

- [x] T011 `pwsh tools/spec-check.ps1` passes (strict, now with the scan)
- [x] T012 `dotnet test tests/Pickets.Tests -c Release` passes
- [x] T013 Mutation check: put "colour" in a comment and see `tools/spec-check.ps1` fail
- [x] T014 Converge: spec, plan, tasks and code agree

## Converge

- Converged on 2026-12-03. Found on the way: the local scan first got no files (a comma-separated pathspec list in PowerShell) and passed silently; it now lists files the same way as CI and fails when it finds none.
