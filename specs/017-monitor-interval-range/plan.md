# Implementation Plan: Monitor update interval stays within 1 to 10 seconds

**Branch**: `017-monitor-interval-range` | **Date**: 2026-12-03 | **Spec**: [spec.md](spec.md)

**Input**: Feature specification from `/specs/017-monitor-interval-range/spec.md`

## Summary

`SystemMonitor.SetInterval` clamps to 1–60 seconds; clamp to 1–10.

## Technical Context

**Language/Version**: C# 12 on .NET 8

**Primary Dependencies**: none new

**Storage**: `MonitorIntervalSeconds` in config.json (unchanged; only how it is applied)

**Testing**: `Update_interval_and_graph_length` in `tests/Pickets.Tests/Specs/MonitorSpecTests.cs`

**Target Platform**: Windows 10/11, x64 and arm64

**Project Type**: desktop app

**Performance Goals**: N/A

**Constraints**: none

**Scale/Scope**: one number

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

- **I. Living spec**: MON-150 rewritten first, matching README. Pass.
- **II. Spec Kit flow**: this folder. Pass.
- **III. Test-first, cited**: the MON-150 test expects 10 for 600 and 30 and fails first. Pass.
- **IV–VI**: no effect. Pass.
- **VII. Simple**: one number. Pass.

## Project Structure

### Documentation (this feature)

```text
specs/017-monitor-interval-range/
├── spec.md
├── checklists/requirements.md
├── plan.md              # This file
└── tasks.md
```

### Source Code (repository root)

```text
Pickets/Services/SystemMonitor.cs                 # SetInterval clamp
docs/specs/monitor.md                             # MON-150
tests/Pickets.Tests/Specs/MonitorSpecTests.cs     # MON-150
```

**Structure Decision**: existing files only.

## Complexity Tracking

None.
