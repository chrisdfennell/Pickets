# Feature Specification: Clicking a fence's scrollbar keeps the selection

**Feature Branch**: `033-scrollbar-click-keeps-selection`

**Created**: 2026-12-04

**Status**: Implemented

**Input**: User description: "Clicking a fence's scrollbar clears the selection in every fence and starts a rubber band; dragging the thumb then selects what the band touches"

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Scrolling doesn't touch the selection (Priority: P1)

A user selected tiles (in this fence or others) and now scrolls a fence by pressing or dragging its scrollbar to
find one more. The selection stays as it was, no rubber band appears, and the scrollbar scrolls.

**Why this priority**: losing a selection by scrolling is surprising, and a rubber band drawn while dragging the
thumb selects tiles the user never meant to select, which Delete then acts on.

**Independent Test**: select tiles, press a fence's scrollbar, check the selection and the rubber band.

**Acceptance Scenarios**:

1. **Given** tiles selected in two fences and a fence that scrolls, **When** the user presses that fence's
   scrollbar, **Then** both selections stay and no rubber band starts.
2. **Given** the same, **When** the user presses empty space in the fence, **Then** a rubber band starts and the
   selection is cleared, as before (ITEM-033).

### Edge Cases

- The scrollbar's arrows, track and thumb all count as the scrollbar.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: Pressing or dragging a fence's scrollbar MUST leave the selection in every fence unchanged and draw
  no rubber band (→ ITEM-037).

## Living Spec Changes *(mandatory)*

| Requirement | Area file | Change | Text in docs/specs |
|-------------|-----------|--------|--------------------|
| ITEM-037 | docs/specs/items.md | new | Pressing or dragging a fence's scrollbar (its arrows, track or thumb) only scrolls: the selection in every fence stays as it was and no rubber band starts. |

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: Scrolling a fence with its scrollbar never changes which tiles are selected.

## Assumptions

- Scrolling with the mouse wheel was never affected and is unchanged.
