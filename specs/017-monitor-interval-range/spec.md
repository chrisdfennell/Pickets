# Feature Specification: Monitor update interval stays within 1 to 10 seconds

**Feature Branch**: `017-monitor-interval-range`

**Created**: 2026-12-03

**Status**: Implemented

**Input**: User description: "The monitor update interval accepts up to 60 seconds from a hand-edited config while README and Settings say 1 to 10; keep it within 1 to 10"

## User Scenarios & Testing *(mandatory)*

### User Story 1 - The interval is what README and Settings say (Priority: P1)

A user (or a hand-edited or old settings file) sets the monitor's update interval. Pickets reads every 1 to 10
seconds, as README and Settings promise, whatever the file says.

**Why this priority**: the docs and the app disagreeing is exactly the drift the spec exists to stop; a 60-second
interval also makes graphs look frozen.

**Independent Test**: set the interval to 0, 5, 30 and 600 seconds and read the interval in use.

**Acceptance Scenarios**:

1. **Given** an interval of 0 or less, **When** it applies, **Then** readings come every 1 second.
2. **Given** 5 seconds, **When** it applies, **Then** every 5 seconds.
3. **Given** 30 or 600 seconds, **When** it applies, **Then** every 10 seconds.

### Edge Cases

- Settings' choices (1, 2, 5, 10) are unchanged.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: The update interval MUST be kept within 1 to 10 seconds (→ MON-150).

## Living Spec Changes *(mandatory)*

| Requirement | Area file | Change | Text in docs/specs |
|-------------|-----------|--------|--------------------|
| MON-150 | docs/specs/monitor.md | changed | Settings' Update every offers 1, 2, 5 or 10 seconds, 2 by default (`MonitorIntervalSeconds`); a value edited into config.json is kept within 1 to 10 seconds, as README says. A new interval applies to readings at once. |

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: No setting makes the monitor read less often than every 10 seconds.

## Assumptions

- Decided by the maintainer (2026-12-03): match README and Settings rather than widen them.
