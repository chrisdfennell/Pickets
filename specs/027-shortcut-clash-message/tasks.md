---

description: "Task list for naming clashes between Pickets' own shortcuts"
---

# Tasks: Pickets' own shortcuts clashing are named as such

**Input**: Design documents from `/specs/027-shortcut-clash-message/`

**Prerequisites**: plan.md, spec.md (Living Spec Changes: KEY-024 new)

**Tests**: MANDATORY (constitution III).

## Format: `[ID] [P?] [Story] Description`

## Phase 1: Living spec

- [x] T001 Add KEY-024 to docs/specs/shortcuts.md exactly as the Living Spec Changes table says

## Phase 2: User Story 1 - Settings says which Pickets shortcut already has the keys (Priority: P1) 🎯 MVP

- [x] T002 [US1] Unit tests in tests/Pickets.Tests/Specs/ShortcutSpecTests.cs: RepeatedFrom for a clash written
  differently, no clash, an invalid shortcut; RepeatMessage's text (KEY-024)
- [x] T003 [US1] Run them: they fail
- [x] T004 [US1] RepeatedFrom and RepeatMessage in Pickets/Services/HotkeyText.cs; ApplyHotkeySetting in
  Pickets/MainWindow.xaml.cs flags repeats and skips them
- [x] T005 [US1] Run the shortcut tests: they pass

## Phase 3: Validate

- [x] T006 `pwsh tools/spec-check.ps1` passes (strict)
- [x] T007 `dotnet test tests/Pickets.Tests -c Release` passes
- [x] T008 Mutation check: RepeatedFrom compares the text instead of the keys; the "written differently" case fails
- [x] T009 Converge: spec, plan, tasks and code agree

## Converge

- Converged on 2026-12-03. The helper was first added comparing the text (the T008 mutation): the "written differently" case failed, then it compared the keys. The wiring in ApplyHotkeySetting is not exercised by a test, because that would register real global shortcuts on this machine.
