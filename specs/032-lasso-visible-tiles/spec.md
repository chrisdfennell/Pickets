# Feature Specification: The desktop lasso selects only tiles you can see

**Feature Branch**: `032-lasso-visible-tiles`

**Created**: 2026-12-04

**Status**: Implemented

**Input**: User description: "The desktop lasso selects tiles the user can't see (scrolled out of a fence, or in a rolled-up fence), and Delete then sends them to the Recycle Bin"

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Tiles scrolled out of view stay out of the lasso (Priority: P1)

A user has a fence with more tiles than fit, so it scrolls. They lasso some loose space on the desktop just under
the fence. The tiles scrolled out of view lie under the fence's bottom edge, but they aren't selected: the lasso
only picks what the user can see, so a following Delete can't recycle files the user never saw selected.

**Why this priority**: Delete sends selected files to the Recycle Bin; selecting hidden files breaks the rule that
Pickets never touches a file without the user meaning to (constitution IV).

**Independent Test**: fill a fence until it scrolls, then lasso the area just below it.

**Acceptance Scenarios**:

1. **Given** a fence whose last tiles are scrolled out of view below its bottom edge, **When** the lasso's box
   covers where those tiles lie, **Then** none of them is selected.
2. **Given** the same fence, **When** the box touches the visible part of a tile cut by the bottom edge, **Then**
   that tile is selected.
3. **Given** a tile already selected that is scrolled out of view, **When** a lasso without Ctrl misses every
   visible tile, **Then** the hidden tile is deselected like any other untouched tile.

### User Story 2 - A rolled-up fence's tiles stay out of the lasso (Priority: P1)

A user lassos the desktop right under a rolled-up fence's title bar, where its tiles would be if it were open.
Nothing in the rolled-up fence is selected.

**Why this priority**: same harm as story 1: Delete, Remove from fence and Enter would act on hidden tiles.

**Independent Test**: roll up a fence with tiles, lasso the area under its title bar.

**Acceptance Scenarios**:

1. **Given** a fence that was open and is now rolled up, **When** the lasso's box covers the area its tiles
   filled, **Then** none of them is selected.

### Edge Cases

- A fence that is peeking open (hover) shows its tiles, so the lasso can select those it can see.
- A tile cut by the bottom edge counts by its visible part only.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: The lasso MUST select only the visible part of each tile: what the fence's scroll area shows, in a
  fence that is open or peeking (→ DESK-082).
- **FR-002**: Tiles out of view MUST count as untouched: without Ctrl they're deselected, with Ctrl they keep their
  selection (→ DESK-082).

## Living Spec Changes *(mandatory)*

| Requirement | Area file | Change | Text in docs/specs |
|-------------|-----------|--------|--------------------|
| DESK-082 | docs/specs/desktop.md | changed | While dragging, every tile in a shown fence whose visible part touches the box is selected and the others are deselected; with Ctrl held when the drag starts, tiles outside the box keep their selection. Only what the fence shows counts: tiles scrolled out of view and the tiles of a rolled-up fence are never selected by the lasso. |

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: A lasso never selects a tile the user can't see, so Delete after a lasso never recycles a hidden file.

## Assumptions

- The rubber band inside a fence (ITEM-033) can't reach hidden tiles in a way that matters (it scrolls with the
  content) and is unchanged.
