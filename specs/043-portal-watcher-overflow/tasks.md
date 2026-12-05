---

description: "Task list for recovering a portal's watcher after it overflows"
---

# Tasks: A portal catches up after its watcher misses changes

**Input**: Design documents from `/specs/043-portal-watcher-overflow/`

**Prerequisites**: plan.md, spec.md (Living Spec Changes: PORTAL-015 added)

**Tests**: MANDATORY (constitution III).

## Format: `[ID] [P?] [Story] Description`

## Phase 1: Living spec

- [x] T001 Write PORTAL-015 into docs/specs/portals.md exactly as the Living Spec Changes table says

## Phase 2: User Story 1 - A burst of new files shows up (Priority: P1) 🎯 MVP

- [x] T002 [US1] Unit test in tests/Pickets.Tests/Specs/PortalSpecTests.cs: the watcher's buffer is 64 KB; an error
  with the folder there reloads, with the folder gone turns unavailable, on an unavailable portal or a fence does
  nothing (PORTAL-015)
- [x] T003 [US1] NewPortalWatcher and AfterWatcherError in Pickets/FenceWindow.xaml.cs with the old behavior; run the
  test: it fails
- [x] T004 [US1] UI test in tests/Pickets.UiTests/Specs/PortalSpecUiTests.cs: pause the watcher, add "missed.txt",
  raise an overflow error: the file shows and later changes still show (PORTAL-015); run it with --filter: it fails
- [x] T005 [US1] 64 KB buffer, the new decision and OnPortalWatcherError wired to Error; both tests pass

## Phase 3: Validate

- [x] T006 `pwsh tools/spec-check.ps1` passes (strict)
- [x] T007 `dotnet test tests/Pickets.Tests -c Release` passes
- [x] T008 Mutation check: the failing runs in T003 and T004
- [x] T009 Converge: spec, plan, tasks and code agree

## Converge

- Converged on 2026-12-04; the mutation checks are the failing runs in T003 (8 KB buffer, no reload) and T004 (with
  the 64 KB buffer in place and the old handler, the UI test fails at "the portal reloads and shows what it missed").
  The whole PortalSpecUiTests class passes. CheckPortalFolderStillThere stays for ReloadItems' own failures, so a
  folder that can't be read never reloads in a loop.
