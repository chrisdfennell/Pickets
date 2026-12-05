---

description: "Task list for shortcut boxes that let Tab through and can record Pickets' own keys"
---

# Tasks: Shortcut boxes let Tab through and can record Pickets' own keys

**Input**: Design documents from `/specs/047-shortcut-box-keys/`

**Prerequisites**: plan.md, spec.md (Living Spec Changes: KEY-025 added, KEY-026 added)

**Tests**: MANDATORY (constitution III).

## Format: `[ID] [P?] [Story] Description`

## Phase 1: Living spec

- [x] T001 Add KEY-025 and KEY-026 to docs/specs/shortcuts.md exactly as the Living Spec Changes table says

## Phase 2: User Story 1 - Tab leaves a shortcut box (Priority: P1) 🎯 MVP

- [x] T002 [US1] Unit test in tests/Pickets.Tests/Specs/ShortcutSpecTests.cs: Tab in a box isn't handled;
  HotkeyText.MovesFocus for Tab, Shift+Tab, Ctrl+Tab and a letter (KEY-026)
- [x] T003 [US1] Add MovesFocus with today's rule (never); run: it fails
- [x] T004 [US1] Give it the new rule and let such keys through in HotkeyBox_PreviewKeyDown; run: it passes

## Phase 3: User Story 2 - Pickets' own shortcuts can be recorded (Priority: P1)

- [x] T005 [US2] Unit test in tests/Pickets.Tests/Specs/ShortcutSpecTests.cs: after HotkeyBox_GotFocus another window
  can register Pickets' shortcut; after HotkeyBox_LostFocus it can't, and the shortcut runs its action (KEY-025);
  run: it fails
- [x] T006 [US2] GlobalHotkeys.Suspend/Resume (Pickets/Services/GlobalHotkeys.cs), called from the boxes' focus
  handlers (Pickets/MainWindow.Hub.cs); run: it passes

## Phase 4: Validate

- [x] T007 `pwsh tools/spec-check.ps1` passes (strict)
- [x] T008 `dotnet test tests/Pickets.Tests -c Release` passes
- [x] T009 Mutation check: the failing runs in T003 and T005
- [x] T010 Converge: spec, plan, tasks and code agree

## Converge

- Converged on 2026-12-04; the mutation checks are the failing runs in T003 (Tab was handled by the box) and T005
  (another window couldn't take the shortcut while the box had focus). KEY-022 stays [manual]: recording through a
  real key press needs the app on a real desktop, and a sandbox never registers shortcuts (KEY-005).
