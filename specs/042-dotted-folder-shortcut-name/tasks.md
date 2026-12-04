---

description: "Task list for shortcut names of dotted folders"
---

# Tasks: Shortcuts to folders keep the folder's whole name

**Input**: Design documents from `/specs/042-dotted-folder-shortcut-name/`

**Prerequisites**: plan.md, spec.md (Living Spec Changes: ITEM-046 changed)

**Tests**: MANDATORY (constitution III).

## Format: `[ID] [P?] [Story] Description`

## Phase 1: Living spec

- [x] T001 Rewrite ITEM-046 in docs/specs/items.md exactly as the Living Spec Changes table says

## Phase 2: User Story 1 - The tile reads like the folder (Priority: P1)

- [x] T002 [US1] Unit test in tests/Pickets.Tests/Specs/ItemSpecTests.cs: "Project.Alpha", "v1.2" and "Node.js apps"
  folders keep their whole names; "Report.pdf" gives "Report.lnk" (ITEM-046)
- [x] T003 [US1] Split ShortcutNameFor out of CompleteOffDesktopDrop in Pickets/FenceWindow.xaml.cs with the old
  naming; run the test: it fails
- [x] T004 [US1] Folders use their whole name; the test passes

## Phase 3: Validate

- [x] T005 `pwsh tools/spec-check.ps1` passes (strict)
- [x] T006 `dotnet test tests/Pickets.Tests -c Release` passes
- [x] T007 Mutation check: the failing run in T003
- [x] T008 Converge: spec, plan, tasks and code agree

## Converge

- Converged on 2026-12-04; the mutation check is the failing run in T003 ("Project.lnk"). The existing UI test
  `Linking_dropped_items_makes_shortcuts_on_the_desktop` still passes. A drive root dropped as a shortcut is
  unchanged (no name to keep).
