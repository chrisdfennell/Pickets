---

description: "Task list for one file size format everywhere"
---

# Tasks: One file size format everywhere

**Input**: Design documents from `/specs/019-one-size-format/`

**Prerequisites**: plan.md, spec.md (Living Spec Changes: ITEM-122, FIND-022 changed)

**Tests**: MANDATORY (constitution III).

## Format: `[ID] [P?] [Story] Description`

## Phase 1: Living spec

- [x] T001 Rewrite ITEM-122 and FIND-022 exactly as the Living Spec Changes table says

## Phase 2: User Story 1 - A size reads the same wherever it shows (Priority: P1) 🎯 MVP

- [x] T002 [P] [US1] tests/Pickets.Tests/ItemDetailsTests.cs: 0, 1, 1023, 1024, 500 KB, 3,565,158, 2 GB in the new format
- [x] T003 [P] [US1] tests/Pickets.Tests/Specs/FindSpecTests.cs: Quick Look's details give the same text as list view
- [x] T004 [US1] Run them: they fail
- [x] T005 [US1] One formatter in ItemDetails.Size; QuickLookWindow.Details uses it; QuickLookWindow.Size removed
- [x] T006 [US1] Run them: they pass

## Phase 3: Validate

- [x] T007 `pwsh tools/spec-check.ps1` passes (strict)
- [x] T008 `dotnet test tests/Pickets.Tests -c Release` passes
- [x] T009 Mutation check: the failing run in T004
- [x] T010 Converge: spec, plan, tasks and code agree

## Converge

- Converged on 2026-12-03. The code was written before the failing run, so the failing run was done afterwards against the old formatters (6 of 12 cases failed); one older FIND-022 test expected the "1 bytes" slip and was corrected.
- Follow-up on 2026-12-03: the full UI run found one more test expecting the old "5 B" (List_rows_show_size_and_date, ITEM-121); corrected to "5 bytes". The first converge only searched the unit tests.
