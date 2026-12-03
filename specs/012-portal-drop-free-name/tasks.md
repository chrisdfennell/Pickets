---

description: "Task list for free names for files dropped on a portal"
---

# Tasks: Free names for files dropped on a portal

**Input**: Design documents from `/specs/012-portal-drop-free-name/`

**Prerequisites**: plan.md, spec.md (Living Spec Changes: PORTAL-044 changed)

**Tests**: MANDATORY (constitution III).

## Format: `[ID] [P?] [Story] Description`

## Phase 1: Living spec

- [x] T001 Rewrite PORTAL-044 in docs/specs/portals.md exactly as the Living Spec Changes table says

## Phase 2: User Story 1 - Every dropped file arrives (Priority: P1) 🎯 MVP

- [x] T002 [US1] Extend the PORTAL-044 test in tests/Pickets.UiTests/Specs/PortalSpecUiTests.cs: "b (2).txt" with the
  dropped content, "b.txt" unchanged, a second drop gives "b (3).txt", the portal lists them
- [x] T003 [US1] Run it: it fails (the file is skipped)
- [x] T004 [US1] Copy under UniqueDesktopPath(_currentFolder, name) in the portal drop in Pickets/FenceWindow.xaml.cs
- [x] T005 [US1] Run the portal UI tests: they pass

## Phase 3: Validate

- [x] T006 `pwsh tools/spec-check.ps1` passes (strict)
- [x] T007 `dotnet test tests/Pickets.Tests -c Release` passes
- [x] T008 Mutation check: undo T004 and see the PORTAL-044 test fail
- [x] T009 Converge: spec, plan, tasks and code agree

## Converge

- Converged on 2026-12-03; the mutation check is the failing run in T003 (the old skip). Folders in a mixed drop are still skipped without a message (PORTAL-044, unchanged).
