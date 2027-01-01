# Tasks for silent startup

## Phase 1 — Living spec

- [x] T001 Update APP-036, APP-045, APP-071, APP-073 and CFG-040, CFG-043 in docs/specs/app.md and config.md.

## Phase 2 — Choose what opens at sign-in (P1)

- [x] T002 [US1] Test launch modes, defaults and registry path handling in tests/Pickets.Tests. Confirm failure on the old code.
- [x] T003 [US1] Cover switch behavior and sandbox launches in tests/Pickets.UiTests/Specs/AppSpecUiTests.cs.
- [x] T004 [US1] Localize both new strings in Pickets/Resources and add the saved child switch to Pickets/Models/AppConfig.cs and Pickets/MainWindow.xaml.
- [x] T005 [US1] Mark sign-in launches in Pickets/Services/StartupHelper.cs, handle them in Pickets/App.xaml.cs and Pickets/MainWindow*.cs, and document both choices in README.md.

## Phase 3 — Validate

- [x] T006 Check resource coverage, run tools/spec-check.ps1 and compile the app and both test projects in Release.
- [x] T007 Run startup and localization tests locally. Verify that Windows CI runs both full suites on pull requests.
- [x] T008 Check the implementation against the living spec and feature plan.

## Issue #46 follow-up

- [x] T009 Specify upgrade defaults (APP-036) and input dialogs after a silent sign-in (APP-046).
- [x] T010 [US1] Reproduce the old startup preference and fence rename failures in tests.
- [x] T011 [US1] Resolve missing choices after the registry check and handle an unseen main window.
- [x] T012 Check the revised spec and README, build the tests and verify that Windows PR checks run both suites.
