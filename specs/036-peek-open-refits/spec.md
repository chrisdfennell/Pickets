# Feature Specification: A Keep-fitted fence opened from a peek is refitted

**Feature Branch**: `036-peek-open-refits`

**Created**: 2026-12-04

**Status**: Implemented

**Input**: User description: "A Keep-fitted fence opened for good from a peek is never refitted: items that arrived while it was rolled up leave it at its old height with a scrollbar"

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Opening for good from a peek fits the tiles (Priority: P1)

A user keeps a fence fitted to its contents but rolled up most of the time. Files arrive in it while it is rolled
up. The user points at it (it peeks open) and double-clicks its title bar to keep it open. The fence fits its tiles
at once, without a scrollbar, exactly as it would after opening it from rolled up.

**Why this priority**: Keep fitted promises no scrollbar; this path broke the promise until something else changed.

**Independent Test**: Keep fitted on, roll up, add items, peek, double-click the title bar.

**Acceptance Scenarios**:

1. **Given** a rolled-up fence with Keep fitted on that got more tiles than its height shows, **When** the user
   opens it for good while it peeks, **Then** it grows to fit its tiles and shows no scrollbar.

### Edge Cases

- While it only peeks, it isn't refitted (it is still rolled up, FENCE-072).

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: Keep fitted MUST refit the fence when it opens, from rolled up or for good from a peek (→ FENCE-072).

## Living Spec Changes *(mandatory)*

| Requirement | Area file | Change | Text in docs/specs |
|-------------|-----------|--------|--------------------|
| FENCE-072 | docs/specs/fences.md | changed | Keep fitted to contents (fence menu, ticked while on, saved as `AutoHeight`) refits the height whenever items come or go, the icon size, view, tabs or width change, a move or resize ends, or the fence opens (from rolled up, or for good from a peek): the fence grows and shrinks to fit its tiles (FENCE-070), and a fence without items becomes 120 px tall. Never while the fence is rolled up or being moved or resized. |

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: A Keep-fitted fence never shows a scrollbar right after it opens, whichever way it was opened (unless
  it reached the bottom of the screen, FENCE-070).

## Assumptions

- The fences stacked below move along with the refit (FENCE-091, unchanged).
