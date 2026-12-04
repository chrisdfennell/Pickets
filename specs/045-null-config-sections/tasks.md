---

description: "Task list for empty settings sections and a failed start"
---

# Tasks: A settings file with empty sections, or a failed start, never leaves Pickets stuck

**Input**: Design documents from `/specs/045-null-config-sections/`

**Prerequisites**: plan.md, spec.md (Living Spec Changes: CFG-015 added, APP-112 added)

**Tests**: MANDATORY (constitution III).

## Format: `[ID] [P?] [Story] Description`

## Phase 1: Living spec

- [x] T001 Add CFG-015 to docs/specs/config.md and APP-112 to docs/specs/app.md exactly as the Living Spec Changes
  table says

## Phase 2: User Story 1 - Empty sections in the settings file take their defaults (Priority: P1) 🎯 MVP

- [x] T002 [US1] Unit tests in tests/Pickets.Tests/Specs/ConfigSpecTests.cs: null sections take their defaults and
  the file isn't set aside; null entries, lists and names inside fences, tabs, profiles and rules are filled (CFG-015)
- [x] T003 [US1] Run: they fail (Options is null)
- [x] T004 [US1] AppConfig.FillGaps in Pickets/Models/AppConfig.cs, called by TryReadConfig in
  Pickets/MainWindow.xaml.cs; run: they pass

## Phase 3: User Story 2 - A start that fails says so and quits (Priority: P1)

- [x] T005 [US2] Unit tests in tests/Pickets.Tests/Specs/AppSpecTests.cs: App.OpenMainWindow with a failing factory
  logs "Startup", brings the icons back, says the message and shuts down with 1; with a working one it does none of
  that; OnClosed of a window that never read config.json leaves the file alone (APP-112)
- [x] T006 [US2] Add OpenMainWindow with today's behavior (the error escapes); run: the tests fail
- [x] T007 [US2] Give OpenMainWindow the new behavior and use it in OnStartup (Pickets/App.xaml.cs); add
  `_configLoaded` and save in OnClosed only when it is set (Pickets/MainWindow.xaml.cs); run: they pass

## Phase 4: Validate

- [x] T008 `pwsh tools/spec-check.ps1` passes (strict)
- [x] T009 `dotnet test tests/Pickets.Tests -c Release` passes
- [x] T010 Mutation check: the failing runs in T003 and T006
- [x] T011 Converge: spec, plan, tasks and code agree

## Converge

- Converged on 2026-12-04; the mutation checks are the failing runs in T003 (Options was null, the fence list kept
  its null entry) and T006 (the error escaped; closing a never-read window overwrote config.json).
- The tests never create the real App (its single-copy lock is the user's real one): the start-up decision is a
  pure method with the window factory, log, message, icons and shutdown passed in.
