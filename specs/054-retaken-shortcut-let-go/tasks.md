---

description: "Task list for letting go of a shortcut that couldn't be registered again"
---

# Tasks: A shortcut another app took while a shortcut box had focus is let go for good

**Input**: Design documents from `/specs/054-retaken-shortcut-let-go/`

**Prerequisites**: plan.md, spec.md (Living Spec Changes: KEY-027 added)

**Tests**: MANDATORY (constitution III).

## Format: `[ID] [P?] [Story] Description`

## Phase 1: Living spec

- [x] T001 Write KEY-027 into docs/specs/shortcuts.md exactly as the Living Spec Changes table says

## Phase 2: User Story 1 - A shortcut Pickets couldn't take back isn't held by Pickets later (Priority: P1) 🎯 MVP

- [x] T002 [US1] Unit test in tests/Pickets.Tests/Specs/ShortcutSpecTests.cs with `Ctrl+Alt+Shift+F20`: register it,
  `Suspend`, a second window takes it, `Resume` (stays off: the second window still holds it), the second window lets
  go, `Suspend` + `Resume` again → another window can register it (KEY-027); `Dispose` and a new `GlobalHotkeys` on the
  same window registers it again (KEY-027)
- [x] T003 [US1] Run the test against today's `Resume`: it fails
- [x] T004 [US1] In Pickets/Services/GlobalHotkeys.cs `Resume`, drop a failed id from `_keys` as well as `_actions`;
  the test passes

## Phase 3: Validate

- [x] T005 `pwsh tools/spec-check.ps1` passes (strict)
- [x] T006 `dotnet test tests/Pickets.Tests -c Release` passes
- [x] T007 Mutation check: the failing run in T003
- [x] T008 Converge: spec, plan, tasks and code agree

## Dependencies

T001 → T002 → T003 → T004 → T005–T008. One story, one file each: nothing runs in parallel.
