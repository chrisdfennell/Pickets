---

description: "Task list for the empty system monitor hint"
---

# Tasks: Empty system monitor hint

**Input**: Design documents from `/specs/007-monitor-empty-hint/`

**Prerequisites**: plan.md, spec.md (Living Spec Changes: MON-184 changed)

**Tests**: MANDATORY (constitution III).

## Format: `[ID] [P?] [Story] Description`

## Phase 1: Living spec

- [x] T001 Rewrite MON-184 in docs/specs/monitor.md exactly as the Living Spec Changes table says

**Checkpoint**: `pwsh tools/spec-check.ps1` still passes (MON-184 is cited by the existing UI test)

---

## Phase 2: User Story 1 - An empty monitor says how to fill it (Priority: P1) 🎯 MVP

**Goal**: every open monitor without tiles shows "Pick what to show: fence menu → Add tile"

**Independent Test**: `dotnet test tests/Pickets.UiTests -c Release --filter "FullyQualifiedName~MonitorSpecUiTests"`

### Tests for User Story 1 (write first, see them fail) ⚠️

- [x] T002 [US1] In tests/Pickets.UiTests/Specs/MonitorSpecUiTests.cs, change the MON-184 assertions: a monitor that
  opens without tiles shows the hint with the new text, adding a tile hides it, removing the last tile shows it
  again, rolled up it is hidden; and assert the fence menu has an entry named exactly "Add tile"
- [x] T003 [US1] Run the monitor UI tests and record that the MON-184 test fails (old text, no hint when opened empty)

### Implementation for User Story 1

- [x] T004 [US1] Change the monitor hint text in UpdateEmptyHint in Pickets/FenceWindow.xaml.cs
- [x] T005 [US1] Call UpdateEmptyHint() after SyncMonitorTiles in the monitor setup in Pickets/FenceWindow.Monitor.cs
- [x] T006 [US1] Run the monitor UI tests: they pass

**Checkpoint**: User Story 1 works and its tests pass

---

## Phase 3: Validate

- [x] T007 `pwsh tools/spec-check.ps1` passes (strict)
- [x] T008 `dotnet test tests/Pickets.Tests -c Release` passes
- [x] T009 `dotnet test tests/Pickets.UiTests -c Release --filter "FullyQualifiedName~Monitor"` passes
- [x] T010 Mutation check: undo T005 once and see the MON-184 test fail
- [x] T011 Converge: compare spec, plan and tasks with the code; nothing left to do

## Dependencies & Execution Order

- T001 first; T002–T003 before T004–T005; validate last.

## Converge

- Converged on 2026-12-03 after one added assertion: FR-002 "no hint while rolled up" had no test; MON-184 now checks it.
