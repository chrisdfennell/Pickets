# Feature Specification: Free names for files dropped on a portal

**Feature Branch**: `012-portal-drop-free-name`

**Created**: 2026-12-03

**Status**: Implemented

**Input**: User description: "A file dropped on a portal whose name is already in the folder is skipped without a word; it should be copied under the first free name like desktop drops"

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Every dropped file arrives (Priority: P1)

A user drops "Report.pdf" on a portal whose folder already has a "Report.pdf". Today nothing happens and nothing
says why. The copy should arrive next to the original as "Report (2).pdf", the same way files dropped on a fence
get a free name on the desktop.

**Why this priority**: a drop that silently does nothing looks broken.

**Independent Test**: drop a file whose name is taken onto a portal and look at the folder.

**Acceptance Scenarios**:

1. **Given** a portal folder with "b.txt", **When** another "b.txt" is dropped on it, **Then** it is copied in as
   "b (2).txt" and the existing "b.txt" is unchanged.
2. **Given** "b.txt" and "b (2).txt" already there, **When** "b.txt" is dropped, **Then** it arrives as "b (3).txt".
3. **Given** a name that isn't taken, **When** it is dropped, **Then** it keeps its name.

### Edge Cases

- Folders dropped together with files are still skipped (PORTAL-044, unchanged).
- The dropped original is never changed or removed (copy, not move).

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: A dropped file whose name is already in the portal's folder MUST be copied in under the first free
  name, "name (2).ext", "name (3).ext" and so on, never over an existing file (→ PORTAL-044).

## Living Spec Changes *(mandatory)*

| Requirement | Area file | Change | Text in docs/specs |
|-------------|-----------|--------|--------------------|
| PORTAL-044 | docs/specs/portals.md | changed | Dropping files on a portal copies them into the folder it shows, never over a file: a name that is already there gets the first free name, "b (2).txt", "b (3).txt" and so on (as desktop drops do, ITEM-047). Folders dropped together with other items are skipped. |

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: 100% of files dropped on a reachable portal end up in its folder, and 0 existing files are overwritten.

## Assumptions

- The naming follows the desktop drop rule (ITEM-047), so users meet one rule everywhere.
