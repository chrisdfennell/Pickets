# Implementation Plan: A monitor shows only readings that were taken

**Branch**: `051-monitor-unread-kinds` | **Date**: 2026-12-04 | **Spec**: [spec.md](spec.md)

**Input**: Feature specification from `/specs/051-monitor-unread-kinds/spec.md`

## Summary

`SystemSnapshot` doesn't say which kinds it read, so `FenceWindow.SyncMonitorTiles` applies every kind of an open
monitor (and a rolled-up monitor's graph kinds) from any reading, including `SystemMonitor.Latest` taken for other
tiles. `SystemMonitor.SetViewing` reads at once only for a viewer it already had, and `SampleNow` drops a request
while a reading runs.

Fix:

- `SystemSnapshot.Kinds` (the kinds read; null = every kind, for made-up readings) and `Has(kind)` (the Clock always).
  `SystemMonitor.Read` sets it from `needs`.
- `FenceWindow.ApplyReading(tile, snap, onlyKinds, options)` (internal static), used by `SyncMonitorTiles`: the tile's
  name (a Disk space tile's volume label, kept on the new `MonitorTile.Volume`, changes only with a reading that read
  drives), then `UpdateTile` only when `snap.Has(kind)` and the kind is in `onlyKinds` (rolled up, the graphs).
- `SetViewing`: read at once when the kinds grew and readings were already running before the call (whether or not
  the viewer is new). `SampleNow(fresh: true)` while a reading runs sets `_again`, and the running reading's `finally`
  starts another one; the timer's own readings don't.

## Technical Context

**Language/Version**: C# 12 on .NET 8

**Primary Dependencies**: none new

**Storage**: N/A

**Testing**: `tests/Pickets.Tests/Specs/MonitorSpecTests.cs` (collection "SystemMonitor state"): ApplyReading on
tiles without a window; SetViewing with two viewers and with a reading running, the interval set to 10 seconds so a
timer tick can't stand in for the reading under test

**Target Platform**: Windows 10/11, x64 and arm64

**Project Type**: desktop app

**Performance Goals**: no extra readings beyond one per newly shown kind

**Constraints**: MON-152 to MON-157 otherwise unchanged

**Scale/Scope**: SystemMonitor, FenceWindow.Monitor, MonitorTile

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

- **I. Living spec**: MON-156 sharpened, MON-158 new, written first. Pass.
- **II. Spec Kit flow**: this folder. Pass.
- **III. Test-first, cited**: the MON-158 test (Memory stays "…" after a CPU-only reading) and both MON-156 tests
  (a second monitor, a reading running) fail first. Pass.
- **IV–V**: no effect. Pass.
- **VI. Accessible and clear**: what a screen reader says follows the same rule (Spoken is set with the value). Pass.
- **VII. Simple**: one property on the reading, one flag. Pass.

## Project Structure

### Documentation (this feature)

```text
specs/051-monitor-unread-kinds/
├── spec.md
├── checklists/requirements.md
├── plan.md              # This file
└── tasks.md
```

### Source Code (repository root)

```text
Pickets/Services/SystemMonitor.cs                  # SystemSnapshot.Kinds/Has, Read, SetViewing, SampleNow
Pickets/FenceWindow.Monitor.cs                     # ApplyReading, SyncMonitorTiles
Pickets/Models/MonitorTile.cs                      # Volume
docs/specs/monitor.md                              # MON-156, MON-158
tests/Pickets.Tests/Specs/MonitorSpecTests.cs      # MON-156, MON-158
```

**Structure Decision**: existing files only.

## Complexity Tracking

None.
