---

description: "Task list for a maximized window that stays maximized through the tray, quitting and a restart"
---

# Tasks: A maximized window stays maximized through the tray, quitting and a restart

**Input**: Design documents from `/specs/048-maximized-remembered/`

**Prerequisites**: plan.md, spec.md (Living Spec Changes: APP-010 changed, APP-071 changed)

**Tests**: MANDATORY (constitution III).

## Format: `[ID] [P?] [Story] Description`

## Phase 1: Living spec

- [x] T001 Rewrite APP-010 and APP-071 in docs/specs/app.md exactly as the Living Spec Changes table says

## Phase 2: User Stories 1 and 2 (Priority: P1, P2) 🎯 MVP

- [x] T002 [US1] [US2] UI test in tests/Pickets.UiTests/Specs/AppSpecUiTests.cs: open maximized; start a second copy:
  still maximized (APP-071); hide to the tray and quit: `MainMaximized` is true (APP-010)
- [x] T003 [US1] [US2] Run it: it fails
- [x] T004 [US1] [US2] Unit test in tests/Pickets.Tests/Specs/AppSpecTests.cs: MainWindow.ShownState for minimized and
  open windows (APP-010, APP-071); add ShownState with today's saving rule (the state now); run: it fails
- [x] T005 [US1] [US2] Give ShownState the new rule; keep `_lastShownState` in Pickets/MainWindow.Hub.cs; use it in
  RememberWindowPlacement and RestoreFromTray (Pickets/MainWindow.xaml.cs)
- [x] T006 [US1] [US2] Run both tests and the other app UI tests on the window: they pass

## Phase 3: Validate

- [x] T007 `pwsh tools/spec-check.ps1` passes (strict)
- [x] T008 `dotnet test tests/Pickets.Tests -c Release` passes
- [x] T009 Mutation check: the failing runs in T003 and T004
- [x] T010 Converge: spec, plan, tasks and code agree

## Converge

- Converged on 2026-12-04; the mutation checks are the failing runs in T003 (APP-071: the open window came back
  normal; with that fixed first, APP-010: `MainMaximized` was saved false) and T004 (ShownState gave Minimized).
- The UI tests `Hiding_to_the_tray_and_starting_again_brings_the_window_back` and
  `The_window_reopens_where_it_was_on_its_page` still pass.
