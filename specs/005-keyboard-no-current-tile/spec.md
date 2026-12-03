# Feature Specification: Activating a fence with nothing selected makes no tile current

**Feature Branch**: `fix/spec-bugs` (feature folder `specs/005-keyboard-no-current-tile/`)

**Created**: 2026-12-03

**Status**: Implemented (recorded after the fact; see commit 80c1622)

**Input**: User description: "Activating a fence with nothing selected makes no tile current: the first arrow goes to the first tile, Space opens nothing" (commit 80c1622)

## User Scenarios & Testing *(mandatory)*

### User Story 1 - The first arrow starts at the first tile (Priority: P1)

A keyboard user activates a fence (clicks it, presses F6 to reach it, or undoes something) with no tile selected.
Pickets silently made the first tile the current one, so the first Down arrow jumped to the second row, and Space
opened Quick Look for the first tile although nothing was selected. After the fix the fence has keyboard focus but
no current tile: the first arrow goes to the first tile, and Space opens nothing.

**Why this priority**: It is the only story: the first key a keyboard user presses in a fence did something they
didn't ask for.

**Independent Test**: A fence of 10 tiles with nothing selected and no current tile; activate it: no tile is current
or selected and the fence has keyboard focus; press Down: the first tile becomes current.

**Acceptance Scenarios**:

1. **Given** a fence with nothing selected, **When** it is activated, **Then** keyboard focus is in the fence, no
   tile is current and nothing gets selected.
2. **Given** that state, **When** the user presses Down, **Then** the first tile becomes current (not the first tile
   of the second row).
3. **Given** that state, **When** the user presses Space, **Then** nothing opens.
4. **Given** a fence with the fourth tile selected and no current tile, **When** it is activated, **Then** the
   fourth tile becomes current.

### Edge Cases

- A fence that already has a current tile keeps it when activated again (unchanged).
- An empty fence gets keyboard focus with no tile (unchanged).
- A system monitor fence still focuses its first monitor tile (unchanged: no selection there).

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: Activating a fence (clicking it, F6, after an undo) with nothing selected MUST put keyboard focus in the
  fence without making any tile current (→ ITEM-118).
- **FR-002**: The first arrow key after that MUST go to the first tile, and Space MUST open nothing (→ ITEM-118).
- **FR-003**: With a tile selected, activating the fence MUST make that tile current (→ ITEM-118).

## Living Spec Changes *(mandatory)*

| Requirement | Area file | Change | Text in docs/specs |
|-------------|-----------|--------|--------------------|
| ITEM-118 | docs/specs/items.md | new | Activating a fence (clicking it, F6, after an undo) with nothing selected puts keyboard focus in the fence without making any tile current: the first arrow goes to the first tile (ITEM-110) and Space opens nothing (FIND-020). With a tile selected, that tile becomes current. |

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: In a fence with nothing selected, the first arrow key after activating it lands on the first tile,
  every time.
- **SC-002**: In that state, Space opens 0 Quick Look windows.

## Assumptions

- "Current tile" is the one the arrow keys move from (ITEM-110); with none, any arrow goes to the first (ITEM-110,
  unchanged).
- Quick Look still opens on Space for a selected tile or a current tile (FIND-020, unchanged).
