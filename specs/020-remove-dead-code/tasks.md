---

description: "Task list for removing dead code"
---

# Tasks: Remove dead code

**Input**: Design documents from `/specs/020-remove-dead-code/`

**Prerequisites**: plan.md, spec.md (Living Spec Changes: none changed; DESK-010, DESK-114, ORG-030 must stay true)

**Tests**: the existing suites, unchanged, plus one load test.

## Format: `[ID] [P?] [Story] Description`

## Phase 1: Living spec

- [x] T001 Confirm no requirement describes any of the removed code (nothing to change)

## Phase 2: User Story 1 - Nothing changes for the user (Priority: P1) 🎯 MVP

- [x] T002 [US1] Test in tests/Pickets.Tests/Specs/DesktopSpecTests.cs: a config.json with `HideIconsOnStartup`
  loads, keeping its other settings (DESK-010)
- [x] T003 [US1] Delete DesktopIconDropMonitor.cs, DesktopOrganizer.cs, ShellIcon.cs
- [x] T004 [US1] Remove the unused members and the HideIconsOnStartup option; the build succeeds
- [x] T005 [US1] Run the unit and UI suites: unchanged results

## Phase 3: Validate

- [x] T006 `pwsh tools/spec-check.ps1` passes (strict)
- [x] T007 `dotnet test tests/Pickets.Tests -c Release` and `dotnet test tests/Pickets.UiTests -c Release` pass
- [x] T008 Converge: spec, plan, tasks and code agree

## Converge

- Converged on 2026-12-03: the build succeeded without the removed code and every unit test passed with no expectation changed; the full UI suite ran before release.
