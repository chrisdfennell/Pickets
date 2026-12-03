---

description: "Task list for the monitor update interval range"
---

# Tasks: Monitor update interval stays within 1 to 10 seconds

**Input**: Design documents from `/specs/017-monitor-interval-range/`

**Prerequisites**: plan.md, spec.md (Living Spec Changes: MON-150 changed)

**Tests**: MANDATORY (constitution III).

## Format: `[ID] [P?] [Story] Description`

## Phase 1: Living spec

- [x] T001 Rewrite MON-150 in docs/specs/monitor.md exactly as the Living Spec Changes table says

## Phase 2: User Story 1 - The interval is what README and Settings say (Priority: P1) 🎯 MVP

- [x] T002 [US1] In tests/Pickets.Tests/Specs/MonitorSpecTests.cs: 600 and 30 seconds give 10, 0 gives 1, 5 stays 5
- [x] T003 [US1] Run: it fails (60 and 30)
- [x] T004 [US1] Clamp to 1–10 in SystemMonitor.SetInterval in Pickets/Services/SystemMonitor.cs
- [x] T005 [US1] Run: it passes

## Phase 3: Validate

- [x] T006 `pwsh tools/spec-check.ps1` passes (strict)
- [x] T007 `dotnet test tests/Pickets.Tests -c Release` passes
- [x] T008 Mutation check: the failing run in T003
- [x] T009 Converge: spec, plan, tasks and code agree

## Converge

- Converged on 2026-12-03; the mutation check is the failing run in T003.
