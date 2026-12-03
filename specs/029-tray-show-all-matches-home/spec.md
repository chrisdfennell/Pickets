# Feature Specification: Show All Fences does the same everywhere

**Feature Branch**: `029-tray-show-all-matches-home`

**Created**: 2026-12-03

**Status**: Implemented

**Input**: User description: "The tray's Show All Fences reopens fences closed with the X, while Home's Show all fences and Ctrl+Alt+H leave them closed; make the tray match"

## User Scenarios & Testing *(mandatory)*

### User Story 1 - A closed fence stays closed (Priority: P1)

A user closed a fence with ✕ because they don't want it for now, then hid and showed all fences from the tray. The
closed fence stays closed, as it does with Home's button and Ctrl+Alt+H, and as README promises ("it stays closed
until you reopen it from the Pickets window").

**Why this priority**: the same words doing two different things depending on where you click is confusing, and the
tray broke README's promise.

**Independent Test**: close a fence, hide all, then Show All Fences from the tray.

**Acceptance Scenarios**:

1. **Given** an open fence and a fence closed with ✕, all hidden, **When** the user picks Show All Fences in the tray,
   **Then** the open fence shows and the closed one stays closed.
2. **Given** the same, **When** the user picks Hide All Fences, **Then** every fence hides (unchanged).

### Edge Cases

- A closed fence still reopens from the Pickets window's list (unchanged).

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: The tray's Show All Fences MUST show the same fences as Home's Show all fences, leaving fences closed with
  ✕ closed (→ APP-052).

## Living Spec Changes *(mandatory)*

| Requirement | Area file | Change | Text in docs/specs |
|-------------|-----------|--------|--------------------|
| APP-052 | docs/specs/app.md | changed | `Show All Fences` in the tray shows every fence not closed with ✕, the same as Home's `Show all fences` (APP-025); a closed fence stays closed until it is opened from the Pickets window. `Hide All Fences` hides every fence (as in APP-025). |

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: Showing all fences gives the same result from the tray, Home and Ctrl+Alt+H.

## Assumptions

- Decided by the maintainer (2026-12-03): the tray matches Home and README rather than the other way round.
