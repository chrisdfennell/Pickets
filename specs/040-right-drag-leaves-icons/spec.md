# Feature Specification: Right-drag leaves Windows' desktop icons to Explorer

**Feature Branch**: `040-right-drag-leaves-icons`

**Created**: 2026-12-04

**Status**: Implemented

**Input**: User description: "Right-drag takes over right presses on desktop icons, not just empty desktop. While Windows' icons are showing (before the takeover, or after showing them again), right-dragging an icon to get Explorer's Copy here / Move here menu is swallowed and Pickets offers Create fence here instead. Contradicts DESK-070 (a right press on empty desktop) and 'leave the desktop alone until items are first put in a fence'." Maintainer's decision (2026-12-04, option A): keep right-drag on empty desktop working while the icons show, and give presses on an icon back to Explorer.

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Right-dragging an icon works as in Windows (Priority: P1)

A user who hasn't put anything in a fence yet (so Windows' icons still show) right-drags "Report.docx" from the
desktop onto a folder to get Explorer's "Move here" menu. Today Pickets swallows the press, draws its blue box and
offers "Create fence here". A right press on an icon should reach Explorer as if Pickets weren't running.

**Why this priority**: it breaks a standard Windows gesture on the user's own files, and Pickets promises to leave
the desktop alone until the user puts items in a fence.

**Independent Test**: with Windows' desktop icons showing, feed a right press on an icon to the hook and check the
press goes back to Explorer and the rest of the drag passes through.

**Acceptance Scenarios**:

1. **Given** Windows' desktop icons are showing, **When** the user right-presses on an icon, **Then** Pickets gives
   the press back to Explorer right away and lets the rest of that drag through: no box, and Explorer's own menu
   (Copy here, Move here…) on release.
2. **Given** Windows' desktop icons are hidden (the desktop is taken over), **When** the user right-drags on the
   desktop, **Then** Pickets draws its box and offers its menu as before (DESK-070 to DESK-076).

---

### User Story 2 - A new user can still right-drag a first fence (Priority: P1)

A user who has just installed Pickets (Windows' icons still show) right-drags a box on empty desktop and gets
"Create fence here", as the welcome and README describe.

**Why this priority**: right-dragging is the main way to make a fence; it must work before the first one exists.

**Independent Test**: with icons showing, feed a right press on empty desktop to the hook and check Pickets keeps it.

**Acceptance Scenarios**:

1. **Given** Windows' desktop icons are showing, **When** the user right-drags a box starting on empty desktop,
   **Then** Pickets draws its box and offers its menu.

### Edge Cases

- The check runs on Pickets' UI thread just after the press, not in the mouse hook (it asks Explorer, which must
  never happen inside the hook). If it can't get an answer from Explorer, the press goes back to Explorer.
- A drag released before the check ran: the menu opens only if the box started on empty desktop.
- A right-click without a drag still gives Explorer's own menu (the icon's or the desktop's) either way (DESK-072).

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: Pickets MUST take a right press on the desktop, except one on Windows' own desktop icons
  (→ DESK-070, DESK-077).
- **FR-002**: While Windows' icons show, a press on an icon MUST go back to Explorer with the rest of its drag, and
  no box is drawn; on empty desktop the box works as usual (→ DESK-077).
- **FR-003**: The README's description of creating a fence by right-dragging MUST say the same (→ DESK-077).

## Living Spec Changes *(mandatory)*

| Requirement | Area file | Change | Text in docs/specs |
|-------------|-----------|--------|--------------------|
| DESK-070 | docs/specs/desktop.md | changed | A right press on the desktop (Explorer's desktop window, not a folder window or a Pickets window) is taken by Pickets, press and release, so Explorer doesn't see it, unless it lands on one of Windows' own desktop icons (DESK-077). [manual] |
| DESK-077 | docs/specs/desktop.md | added | While Windows' own desktop icons show (before the takeover, DESK-001, or after showing them, DESK-013 and DESK-091), Pickets checks right after a right press whether it landed on an icon. On an icon (or when Explorer can't be asked) the press goes back to Explorer and so does the rest of that drag: no box, and right-dragging an icon gives Explorer's own menu (Copy here, Move here…). On empty desktop the box works as with the icons hidden. A box released before the check ran opens its menu only if it started on empty desktop. |

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: 0 right-drags that start on a desktop icon get Pickets' box or menu.
- **SC-002**: A right-drag on empty desktop gives Pickets' menu whether or not Windows' icons show.

## Assumptions

- First version (merged in this round) left every right press to Explorer while the icons show, because the icon
  check can't run in the mouse hook. The maintainer chose option A instead (2026-12-04): the press is taken in the
  hook as before, the icon check is queued on the UI thread right after it (normally done within a few
  milliseconds; a release that comes first is covered by the menu's own check), and a press on an icon is replayed to Explorer, marked so
  Pickets' own hook lets it through, as the plain right-click already is (DESK-072).
- The replayed press arrives where the cursor is at that moment, a few milliseconds after the real one; a drag of
  more than a few pixels in that time could start Explorer's drag beside the icon. Accepted.
