---

description: "Task list for switches that work with screen readers and voice control"
---

# Tasks: Switches work the same with screen readers and voice control

**Input**: Design documents from `/specs/021-switches-work-with-screen-readers/`

**Prerequisites**: plan.md, spec.md (Living Spec Changes: A11Y-035 new)

**Tests**: MANDATORY (constitution III).

## Format: `[ID] [P?] [Story] Description`

## Phase 1: Living spec

- [x] T001 Add A11Y-035 to docs/specs/access.md exactly as the Living Spec Changes table says

## Phase 2: User Story 1 - A switch toggled without a mouse takes effect (Priority: P1) 🎯 MVP

- [x] T002 [P] [US1] Unit test in tests/Pickets.Tests/Specs/AccessSpecTests.cs: every `Hub.Toggle` switch in
  Pickets/MainWindow.xaml is a `controls:SettingSwitch` (A11Y-035)
- [x] T003 [P] [US1] UI test in tests/Pickets.UiTests/Specs/AccessSpecUiTests.cs: toggling a SettingSwitch through its
  automation peer flips it and runs its Click handler once; a plain click still runs it once; disabled can't be
  toggled (A11Y-035)
- [x] T004 [US1] Run them: they fail (no SettingSwitch)
- [x] T005 [US1] Add Pickets/Controls/SettingSwitch.cs and use it for the 18 switches in Pickets/MainWindow.xaml
- [x] T006 [US1] Run them, and the app and accessibility UI tests: they pass

## Phase 3: Validate

- [x] T007 `pwsh tools/spec-check.ps1` passes (strict)
- [x] T008 `dotnet test tests/Pickets.Tests -c Release` passes
- [x] T009 Mutation check: make the peer's Toggle only flip the switch (as WPF does); the UI test fails
- [x] T010 Converge: spec, plan, tasks and code agree

## Converge

- Converged on 2026-12-03. Follow-up: MON-176 (the monitor switches apply and save) is [manual] only because automated toggles never ran the handler; with SettingSwitch it can now get a test.
