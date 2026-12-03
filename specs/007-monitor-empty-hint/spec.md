# Feature Specification: Empty system monitor hint

**Feature Branch**: `007-monitor-empty-hint`

**Created**: 2026-12-03

**Status**: Implemented

**Input**: User description: "An empty system monitor should tell the user how to add a tile, using the menu's real name, whether it opened empty or lost its last tile"

## User Scenarios & Testing *(mandatory)*

### User Story 1 - An empty monitor says how to fill it (Priority: P1)

A user removes the last tile from a system monitor, or opens a monitor that has no tiles (for example from a
hand-edited or older settings file). The monitor body tells them how to add something, naming the menu entry that
actually exists.

**Why this priority**: today the hint names a "Show" entry that isn't in the fence menu, and a monitor that opens
empty shows a blank box with no hint at all, so the user is left guessing.

**Independent Test**: open a monitor without tiles and check the hint is shown with the right text; add a tile and
check it goes; remove it and check it comes back.

**Acceptance Scenarios**:

1. **Given** a system monitor with no tiles, **When** it opens, **Then** its body shows "Pick what to show: fence
   menu → Add tile".
2. **Given** a system monitor with one tile, **When** the user removes that tile, **Then** the same hint shows.
3. **Given** an empty monitor showing the hint, **When** the user adds a tile, **Then** the hint goes away.
4. **Given** an empty monitor, **When** it is rolled up, **Then** no hint shows (as for every fence).

### Edge Cases

- A rolled-up empty monitor shows no hint until it is opened again.
- The fence menu entry the hint names must be the one shown in the menu ("Add tile").

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: An open system monitor without tiles MUST show the hint "Pick what to show: fence menu → Add tile",
  whether it opened without tiles or its last tile was removed (→ MON-184).
- **FR-002**: The hint MUST go away as soon as the monitor has a tile, and MUST not show while the monitor is rolled
  up (→ MON-184).

## Living Spec Changes *(mandatory)*

| Requirement | Area file | Change | Text in docs/specs |
|-------------|-----------|--------|--------------------|
| MON-184 | docs/specs/monitor.md | changed | A system monitor without tiles, whether it opened that way or its last tile was removed, shows the hint "Pick what to show: fence menu → Add tile" while it is open; the hint goes away when a tile is added. |

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: Every open monitor with no tiles shows the hint, in 100% of the ways a monitor can end up empty
  (opened empty, last tile removed).
- **SC-002**: The menu entry named in the hint exists in the fence menu under exactly that name.

## Assumptions

- The hint's wording otherwise stays as it was ("Pick what to show: fence menu → …").
- Rolled-up fences keep hiding their hint, as they do for every fence today.
