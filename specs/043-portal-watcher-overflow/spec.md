# Feature Specification: A portal catches up after its watcher misses changes

**Feature Branch**: `043-portal-watcher-overflow`

**Created**: 2026-12-04

**Status**: Implemented

**Input**: User description: "A portal's file watcher overflow is never recovered, so the portal goes stale. Its watcher has the default 8 KB buffer, and its Error handler only checks whether the folder still exists, with no reload when it does. When many files land in the folder at once (unzip, sync) the buffer overflows; if the lost events were the last ones the portal keeps the old list. Contradicts PORTAL-011. The desktop watcher handles this (DESK-063)."

## User Scenarios & Testing *(mandatory)*

### User Story 1 - A burst of new files shows up (Priority: P1)

A user unzips 2,000 photos into the folder a portal shows, or a sync client drops a batch of files in. The portal
should end up listing what is in the folder, however many changes came at once. Today, when the watcher's buffer
overflows, the changes it lost never show until the portal is reopened.

**Why this priority**: a portal that silently shows an old list defeats its purpose (PORTAL-011).

**Independent Test**: make the portal's watcher miss a change and report an overflow, then look at the portal.

**Acceptance Scenarios**:

1. **Given** a portal whose watcher missed the creation of "missed.txt" and reported that it overflowed, **When** the
   report arrives, **Then** the portal shows "missed.txt" and keeps following later changes.
2. **Given** a portal whose folder is gone when its watcher reports an error, **When** the report arrives, **Then**
   the portal turns unavailable (PORTAL-022, unchanged).

### Edge Cases

- An unavailable portal ignores watcher errors (it has no watcher; the reconnect check runs, PORTAL-021).
- The bigger buffer (64 KB, as the desktop watcher's) makes overflows rarer in the first place.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: A portal's watcher MUST use a 64 KB buffer (→ PORTAL-015).
- **FR-002**: When the watcher reports an error and the folder is still there, the portal MUST watch again and reload
  the folder it shows (→ PORTAL-015).

## Living Spec Changes *(mandatory)*

| Requirement | Area file | Change | Text in docs/specs |
|-------------|-----------|--------|--------------------|
| PORTAL-015 | docs/specs/portals.md | added | A portal watches its folder with a 64 KB buffer (as the desktop does, DESK-063); when the watcher still misses changes (more at once than the buffer holds, as when unzipping or syncing many files) and the folder is still there, the portal watches again and reloads the folder it shows 300 ms later, so its list is never left stale. A folder that is gone by then turns it unavailable (PORTAL-022). |

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: After any burst of changes, a reachable portal lists what is in its folder within a second of the
  watcher's report.

## Assumptions

- Reloading the whole folder after a missed change is cheap enough: it is what PORTAL-011 already does after every
  burst of changes.
