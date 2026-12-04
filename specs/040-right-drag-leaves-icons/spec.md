# Feature Specification: Right-drag leaves Windows' desktop icons to Explorer

**Feature Branch**: `040-right-drag-leaves-icons`

**Created**: 2026-12-04

**Status**: Implemented

**Input**: User description: "Right-drag takes over right presses on desktop icons, not just empty desktop. While Windows' icons are showing (before the takeover, or after showing them again), right-dragging an icon to get Explorer's Copy here / Move here menu is swallowed and Pickets offers Create fence here instead. Contradicts DESK-070 (a right press on empty desktop) and 'leave the desktop alone until items are first put in a fence'."

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Right-dragging an icon works as in Windows (Priority: P1)

A user who hasn't put anything in a fence yet (so Windows' icons still show) right-drags "Report.docx" from the
desktop onto a folder to get Explorer's "Move here" menu. Today Pickets swallows the press, draws its blue box and
offers "Create fence here". With Windows' icons showing, every right press should reach Explorer as if Pickets
weren't running.

**Why this priority**: it breaks a standard Windows gesture on the user's own files, and Pickets promises to leave
the desktop alone until the user puts items in a fence.

**Independent Test**: with Windows' desktop icons showing, right-press on the desktop and check Pickets doesn't
take it; with them hidden, check it does.

**Acceptance Scenarios**:

1. **Given** Windows' desktop icons are showing, **When** the user right-presses anywhere on the desktop (an icon or
   empty space), **Then** Pickets doesn't take the press and draws no box; Explorer handles it.
2. **Given** Windows' desktop icons are hidden (the desktop is taken over), **When** the user right-drags on the
   desktop, **Then** Pickets draws its box and offers its menu as before (DESK-070 to DESK-076).

### Edge Cases

- After the user shows Windows' icons with "Show desktop icons" (DESK-013) or a double-click (DESK-091), right presses
  go to Explorer until the icons are hidden again; this is the same rule as the lasso (DESK-080).
- A right-click without a drag on the desktop still gives Explorer's own menu either way (DESK-072).

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: Pickets MUST take a right press on the desktop only while Windows' own desktop icons are hidden
  (→ DESK-070, DESK-077).
- **FR-002**: While Windows' own desktop icons show, every right press MUST reach Explorer and no box is drawn
  (→ DESK-077).
- **FR-003**: The README's description of creating a fence by right-dragging MUST say the same (→ DESK-077).

## Living Spec Changes *(mandatory)*

| Requirement | Area file | Change | Text in docs/specs |
|-------------|-----------|--------|--------------------|
| DESK-070 | docs/specs/desktop.md | changed | While Windows' own desktop icons are hidden (DESK-010), a right press on empty desktop (Explorer's desktop window, not a folder window or a Pickets window) is taken by Pickets, press and release, so Explorer doesn't see it. [manual] |
| DESK-077 | docs/specs/desktop.md | added | While Windows' own desktop icons show (before the takeover, DESK-001, or after showing them, DESK-013 and DESK-091), Pickets leaves every right press on the desktop to Explorer and draws no box: right-dragging an icon gives Explorer's own menu (Copy here, Move here…), as without Pickets. |

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: 0 right presses are taken by Pickets while Windows' desktop icons show.

## Assumptions

- Telling an icon from empty space under the mouse would need a call into Explorer that can't run in the mouse
  hook (it can hang or lag the cursor), so the rule follows the lasso's (DESK-080): Pickets' desktop gestures work
  while Windows' icons are hidden. With icons showing, "New fence" on the Home page and the tray still make fences.
