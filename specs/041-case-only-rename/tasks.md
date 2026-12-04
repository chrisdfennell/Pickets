---

description: "Task list for following a case-only rename"
---

# Tasks: A case-only rename in Explorer is followed

**Input**: Design documents from `/specs/041-case-only-rename/`

**Prerequisites**: plan.md, spec.md (Living Spec Changes: DESK-062 changed)

**Tests**: MANDATORY (constitution III).

## Format: `[ID] [P?] [Story] Description`

## Phase 1: Living spec

- [x] T001 Rewrite DESK-062 in docs/specs/desktop.md exactly as the Living Spec Changes table says

## Phase 2: User Story 1 - The tile shows the new capitals (Priority: P1)

- [x] T002 [US1] Unit test in tests/Pickets.Tests/Specs/DesktopSpecTests.cs with real temp files: a case-only rename
  settles as renamed; a save in place stays one; a renamed-and-gone item is gone (DESK-062)
- [x] T003 [US1] Split SettleRename out of SettlePendingRenames in Pickets/MainWindow.xaml.cs with the old logic;
  run the test: it fails
- [x] T004 [US1] A case-only rename counts as renamed; the test passes
- [x] T004a [US1] Extend A_file_renamed_in_explorer_stays_in_its_fence in tests/Pickets.UiTests/Specs/ItemSpecUiTests.cs
  with a case-only rename (DESK-062); run it with --filter, and once with the old condition to see it fail

## Phase 3: Validate

- [x] T005 `pwsh tools/spec-check.ps1` passes (strict)
- [x] T006 `dotnet test tests/Pickets.Tests -c Release` passes
- [x] T007 Mutation check: the failing run in T003
- [x] T008 Converge: spec, plan, tasks and code agree

## Converge

- Converged on 2026-12-04; the mutation check is the failing run in T003. The end-to-end UI test
  `A_file_renamed_in_explorer_stays_in_its_fence` also renames "Ideas.txt" to "IDEAS.txt" in the sandboxed app and
  fails with the old condition put back ("Ideas.txt" stays).
