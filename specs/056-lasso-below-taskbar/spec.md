# Feature Specification: The lasso and the right-drag box leave the taskbar alone

**Feature Branch**: `056-lasso-below-taskbar`

**Created**: 2026-12-25

**Status**: Implemented

**Input**: User description: "Fix GitHub issue #31: the left-drag desktop lasso is drawn above the taskbar and makes the tray icons jump until the drag ends."

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Dragging on the desktop doesn't disturb the taskbar (Priority: P1)

The user draws a selection box (or a right-drag box) on empty desktop. The taskbars stay as they are, tray icons
included, and the box shows over the desktop and the fences.

**Why this priority**: it is the whole bug.

**Independent Test**: show the overlay as each gesture does and enumerate the top-level windows: every taskbar is
still always-on-top and above the overlay.

**Acceptance Scenarios**:

1. **Given** the desktop icons are hidden, **When** the user left-drags on empty desktop, **Then** every taskbar stays
   on top, above the box, and the tray icons don't move.
2. **Given** an empty spot on the desktop, **When** the user right-drags, **Then** the same holds for that box.
3. **Given** fences lifted by Show desktop, **When** the user draws a lasso, **Then** the box shows over them.

### Edge Cases

- No taskbar is on top (a full-screen app is running, or Explorer isn't): the lasso stays on top as before.
- An auto-hiding taskbar: its monitor's work area is the whole screen; a taskbar that slides in covers the box.
- Taskbars on any edge, any scaling, vertical monitors and negative coordinates: the overlay's place and size are
  unchanged (DESK-122).
- Another app's always-on-top window that sits above a taskbar also covers the lasso.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: Drawing either box MUST leave every taskbar on top and above the box (-> DESK-123).
- **FR-002**: The lasso MUST stay visible over the desktop and the fences (-> DESK-123).

## Living Spec Changes *(mandatory)*

| Requirement | Area file | Change | Text in docs/specs |
|-------------|-----------|--------|--------------------|
| DESK-123 | docs/specs/desktop.md | new | Drawing the lasso or the right-drag box leaves every monitor's taskbar on top, so the tray icons stay where they are: Windows doesn't take the overlay for a full-screen app, and the box is never drawn above a taskbar that's on top. The lasso stays above the desktop and the fences; fences lifted by Show desktop (DESK-100) that are above a taskbar go just below the lasso. An auto-hiding taskbar that slides in covers the box. |

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: During either drag, 0 taskbars lose their always-on-top state.

## Assumptions

- A setting to turn the lasso off (also suggested in the issue) is not part of this change.
