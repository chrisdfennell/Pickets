# Feature Specification: A monitor shows only readings that were taken

**Feature Branch**: `051-monitor-unread-kinds`

**Created**: 2026-12-04

**Status**: Implemented

**Input**: User description: "A monitor shows readings that were never taken ('Offline', '0%', '0 B of 0 B') and puts a fake 0 into its graphs: a reading taken for one monitor's tiles lands on another monitor, a new tile is filled from a reading without its kind, and a peeking monitor gets a reading taken for its graphs only"

## User Scenarios & Testing *(mandatory)*

### User Story 1 - A tile never shows a value nobody read (Priority: P1)

A reading only reads the kinds some monitor shows (MON-152); the rest of it is empty. Today every open monitor applies
every reading to all its tiles, so a tile whose kind wasn't read shows the empty values: Network info "Offline / No
internet connection", Memory "0%" and "0 B of 0 B", and a 0 in its graph that stays visible for the whole graph
length. It happens when Pickets starts with two monitors that show different tiles, when a tile is added (from the
fence menu or Settings), and when a rolled-up monitor peeks open while a reading for its graphs is running. After the
fix, a tile changes only with a reading that read its kind; until then it keeps what it showed ("…" before its first
reading).

**Why this priority**: "Offline" on a connected PC and a memory dip to 0% are wrong readings: they make the monitor
untrustworthy.

**Independent Test**: take a reading for the CPU only and apply it to Memory, Network info and Disk space tiles.

**Acceptance Scenarios**:

1. **Given** a Memory tile showing "…", **When** a reading taken only for the CPU arrives, **Then** it still shows
   "…" and its graph has no point.
2. **Given** a Network info tile on a connected PC, **When** a reading without Network info arrives, **Then** it
   doesn't say "Offline".
3. **Given** a Disk space tile called "Windows (C:)", **When** a reading without drives arrives, **Then** it is still
   called "Windows (C:)".
4. **Given** readings made up for screenshots (MON-190), **When** they are shown, **Then** they fill every kind of
   tile (unchanged).

---

### User Story 2 - A tile that appears gets its reading straight away (Priority: P2)

A tile added to a monitor, a second monitor that appears while another one is already reading, or a rolled-up
monitor that peeks open gets its own reading at once (MON-156), even when another reading is still running then.
Today a monitor that appears while readings run waits for the next interval, and a reading asked for while another
runs is dropped.

**Why this priority**: with User Story 1 those tiles would otherwise show "…" until the next interval (up to 10
seconds).

**Independent Test**: with readings running for one monitor, show a second monitor with another kind; and ask for a
new kind while a reading runs.

**Acceptance Scenarios**:

1. **Given** one monitor reading the CPU, **When** a second monitor showing Memory appears, **Then** a reading with
   Memory follows straight away.
2. **Given** a reading still running, **When** a monitor starts showing a new kind, **Then** a reading with that
   kind follows as soon as the running one ends.

### Edge Cases

- A rolled-up monitor still takes only its graphs from a reading (MON-154): a tile changes only when its kind was
  read and, rolled up, has a line graph.
- The Clock tile needs no reading: it shows the time with any reading.
- A reading that read a kind but got no value (no GPU counters) leaves the tile as it was (MON-046, MON-052).

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: A reading MUST change only tiles of the kinds it was taken for (→ MON-158).
- **FR-002**: A kind of tile that starts showing while readings run MUST get a reading straight away, after the
  running one if there is one (→ MON-156).

## Living Spec Changes *(mandatory)*

| Requirement | Area file | Change | Text in docs/specs |
|-------------|-----------|--------|--------------------|
| MON-156 | docs/specs/monitor.md | changed | A kind of tile that a monitor starts showing while readings run (a tile added, a monitor that appears, or a rolled-up one that opens or peeks open) gets its first reading straight away, not at the next interval; when a reading is still running then, the new one follows as soon as it ends. |
| MON-158 | docs/specs/monitor.md | new | A reading changes only the tiles of the kinds it was taken for: a tile whose kind it didn't read keeps what it showed ("…" before its first reading), its graph gets no point and a Disk space tile keeps its volume name; the Clock tile needs no reading, and made-up readings (MON-190) count as every kind. |

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: No tile ever shows "Offline", "0%" or "0 B of 0 B" unless that was read.
- **SC-002**: No graph gets a point that wasn't read.
- **SC-003**: A tile that appears while readings run shows its first numbers within one reading, not at the next
  interval.

## Assumptions

- Decision (recorded): each reading carries the set of kinds it was taken for; a reading asked for while another is
  running is taken right after it (only for a newly shown kind, not for the interval's own readings, so a slow
  reading doesn't make readings run back to back).
- Opening a monitor (InitMonitor), changing its tiles or Settings still fills tiles from the latest reading, now only
  the kinds it has.
