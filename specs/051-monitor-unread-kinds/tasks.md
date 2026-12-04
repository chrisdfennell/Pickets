---

description: "Task list for a monitor that shows only readings that were taken"
---

# Tasks: A monitor shows only readings that were taken

**Input**: Design documents from `/specs/051-monitor-unread-kinds/`

**Prerequisites**: plan.md, spec.md (Living Spec Changes: MON-156 changed, MON-158 new)

**Tests**: MANDATORY (constitution III).

## Format: `[ID] [P?] [Story] Description`

## Phase 1: Living spec

- [x] T001 Rewrite MON-156 and add MON-158 in docs/specs/monitor.md exactly as the Living Spec Changes table says

## Phase 2: User Story 1 - A tile never shows a value nobody read (Priority: P1) 🎯 MVP

- [x] T002 [US1] Test in tests/Pickets.Tests/Specs/MonitorSpecTests.cs: a CPU-only reading says it read the CPU;
  applied to Memory, Network info and Disk space tiles it leaves "…", no graph point and the volume name; Clock and
  made-up readings update; rolled up, only the graph kinds that were read (MON-158, MON-154)
- [x] T003 [US1] Add `SystemSnapshot.Kinds`/`Has`, `MonitorTile.Volume` and `FenceWindow.ApplyReading` with today's
  rule; run: the MON-158 test fails
- [x] T004 [US1] Read sets Kinds; ApplyReading checks `Has` and keeps the volume; SyncMonitorTiles uses ApplyReading

## Phase 3: User Story 2 - A tile that appears gets its reading straight away (Priority: P2)

- [x] T005 [US2] Tests: a second monitor with a new kind, and a new kind while a reading runs, each get a reading with
  that kind within 5 seconds, the interval at 10 seconds (MON-156)
- [x] T006 [US2] Run: both fail
- [x] T007 [US2] SetViewing reads when readings were already running; SampleNow takes a dropped request after the
  running reading
- [x] T008 Run the monitor tests: they pass

## Phase 4: Validate

- [x] T009 `pwsh tools/spec-check.ps1` passes (strict)
- [x] T010 `dotnet test tests/Pickets.Tests -c Release` passes
- [x] T011 Mutation check: the failing runs in T003 and T006
- [x] T012 Converge: spec, plan, tasks and code agree

## Converge

- Converged on 2026-12-04. Mutation checks: T003 failed with Memory "0%" from a CPU-only reading (once Read said
  what it read); T006 failed both MON-156 tests (no reading with Memory within 5 seconds). The monitor UI tests
  (`MonitorSpecUiTests`, run on their own) still pass: their made-up readings count as every kind.
