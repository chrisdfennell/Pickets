---

description: "Task list for folders in the drop menu"
---

# Tasks: Folders in the drop menu

**Input**: Design documents from `/specs/011-drop-menu-folders/`

**Prerequisites**: plan.md, spec.md (Living Spec Changes: ITEM-044 changed, ITEM-049 new)

**Tests**: MANDATORY (constitution III).

## Format: `[ID] [P?] [Story] Description`

## Phase 1: Living spec

- [x] T001 Rewrite ITEM-044 and add ITEM-049 in docs/specs/items.md exactly as the Living Spec Changes table says

## Phase 2: User Story 1 - The drop menu says what happens to folders (Priority: P1) 🎯 MVP

- [x] T002 [US1] In tests/Pickets.UiTests/Specs/ItemSpecUiTests.cs: several files give "Move N files to the desktop"
  (ITEM-044); a file and a folder give the Move entry for the file and the grayed-out line; only folders give no Move
  entry; only files give no line (ITEM-049). Picking Move isn't clicked in the test: in-process tests aren't
  sandboxed and it would move a file onto the real desktop; that Move leaves folders alone stays covered by the
  ITEM-045 test of CompleteOffDesktopDrop on a temp folder
- [x] T003 [US1] Run them: they fail
- [x] T004 [US1] PromptOffDesktopDrop in Pickets/FenceWindow.xaml.cs: split files and folders, build the entries
- [x] T005 [US1] Run the item UI tests: they pass

## Phase 3: Validate

- [x] T006 `pwsh tools/spec-check.ps1` passes (strict)
- [x] T007 `dotnet test tests/Pickets.Tests -c Release` passes (including the feature folder gate)
- [x] T008 Mutation check: always add the line, and keep folders in the Move count; tests fail
- [x] T009 Converge: spec, plan, tasks and code agree

## Converge

- Converged on 2026-12-03. Acceptance scenario 4 (Move leaves folders) is covered by the existing ITEM-045 test on a temp folder, not by clicking Move in the menu test (see T002).
