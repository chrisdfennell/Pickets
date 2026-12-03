# Implementation Plan: Empty system monitor hint

**Branch**: `007-monitor-empty-hint` | **Date**: 2026-12-03 | **Spec**: [spec.md](spec.md)

**Input**: Feature specification from `/specs/007-monitor-empty-hint/spec.md`

## Summary

An empty system monitor must show "Pick what to show: fence menu → Add tile" whenever it is open without tiles.
Two causes today: the hint text names a "Show" menu entry that doesn't exist, and the hint is only recomputed when
the tile list changes, so a monitor that opens without tiles never computes it after it becomes a monitor. Fix the
text and recompute the hint once the monitor has finished setting up its tiles.

## Technical Context

**Language/Version**: C# 12 on .NET 8

**Primary Dependencies**: WPF (a little WinForms for the tray); no third-party packages

**Storage**: N/A (no change to config.json)

**Testing**: xUnit; UI test with a real monitor window in `tests/Pickets.UiTests/Specs/MonitorSpecUiTests.cs`

**Target Platform**: Windows 10/11, x64 and arm64

**Project Type**: desktop app

**Performance Goals**: N/A

**Constraints**: no change to readings or to which counters are read

**Scale/Scope**: one string and one call in the monitor setup

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

- **I. Living spec is the source of truth**: MON-184 is rewritten first (changed text, same meaning: the empty
  monitor's hint). Pass.
- **II. Spec Kit flow**: this folder (spec, checklist, plan, tasks). Pass.
- **III. Test-first, cited**: the MON-184 UI test is changed to expect the hint for a monitor that opens empty and the
  new text, and is run failing before the code changes. Pass.
- **IV. User's files and desktop**: not touched. Pass.
- **V. Private and quiet**: no new reads or network. Pass.
- **VI. Accessible and clear**: the hint names the real menu entry. Pass.
- **VII. Simple**: no new code paths, types or dependencies. Pass.

## Project Structure

### Documentation (this feature)

```text
specs/007-monitor-empty-hint/
├── spec.md
├── checklists/requirements.md
├── plan.md              # This file
└── tasks.md
```

No research.md, data-model.md, contracts/ or quickstart.md: nothing unknown, no data or interface changes.

### Source Code (repository root)

```text
Pickets/
├── FenceWindow.xaml.cs          # UpdateEmptyHint: the hint text
└── FenceWindow.Monitor.cs       # monitor setup: recompute the hint after the tiles are synced
docs/specs/monitor.md            # MON-184
tests/Pickets.UiTests/Specs/MonitorSpecUiTests.cs   # MON-184 assertions
```

**Structure Decision**: existing files only.

## Complexity Tracking

None: the Constitution Check has no violations.
