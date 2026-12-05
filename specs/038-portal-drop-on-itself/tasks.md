---

description: "Task list for nudging a tile inside its own portal"
---

# Tasks: Nudging a tile inside its own portal copies nothing

**Input**: Design documents from `/specs/038-portal-drop-on-itself/`

**Prerequisites**: plan.md, spec.md (Living Spec Changes: PORTAL-044 changed, PORTAL-045 added)

**Tests**: MANDATORY (constitution III).

## Format: `[ID] [P?] [Story] Description`

## Phase 1: Living spec

- [x] T001 Write PORTAL-044 and PORTAL-045 into docs/specs/portals.md exactly as the Living Spec Changes table says

## Phase 2: User Story 1 - A drag inside a portal leaves the folder alone (Priority: P1) 🎯 MVP

- [x] T002 [US1] Unit test in tests/Pickets.Tests/Specs/PortalSpecTests.cs: a drop from the same portal does nothing;
  files from the folder shown are not copied and leave nothing to copy; a single subfolder still counts; a mixed
  drop copies only the files from elsewhere (PORTAL-045)
- [x] T003 [US1] Run it against stubs that keep the old behavior: it fails
- [x] T004 [US1] PortalDropDoesNothing and PortalFilesToCopy in Pickets/FenceWindow.xaml.cs, used by
  FenceWindow_DragOver and FenceWindow_Drop
- [x] T005 [US1] Extend the PORTAL-044 UI test in tests/Pickets.UiTests/Specs/PortalSpecUiTests.cs: a drop of the
  portal's own file and a drop from the same portal copy nothing, and DragOver shows no copy; run it with --filter

## Phase 3: Validate

- [x] T006 `pwsh tools/spec-check.ps1` passes (strict)
- [x] T007 `dotnet test tests/Pickets.Tests -c Release` passes
- [x] T008 Mutation check: the failing run in T003
- [x] T009 Converge: spec, plan, tasks and code agree

## Converge

- Converged on 2026-12-04; the mutation checks are the failing runs in T003 (unit test against stubs with the old
  behavior) and the UI test with the Drop/DragOver guards taken out (fails at "PORTAL-045 its own files show no copy
  cursor").
