# Feature Specification: An icon right-drag released before the icon check still reaches Explorer

**Feature Branch**: `codex-review-fixes`

**Created**: 2026-12-05

**Status**: Implemented

**Input**: User description: "Codex review of PR #26: if a right-drag starts on an Explorer icon while icons are visible and the UI dispatcher does not run ResolvePress before release, this branch clears _rightDownOnDesktop before the queued check can hand the press back. The later hit-test suppresses Pickets' menu, but Explorer never receives the swallowed press or drag, so the icon interaction is lost. Hand back the pending press on release when the start point is on an icon."

## User Scenarios & Testing *(mandatory)*

### User Story 1 - A quick right-drag of an icon still gets Explorer's menu (Priority: P1)

Windows' desktop icons still show (nothing has been put in a fence yet). The user right-drags "Report.docx" onto a
folder quickly, while Pickets is busy for a moment, so the release comes before Pickets has checked whether the
press landed on an icon. Today Pickets swallows the whole gesture: no Pickets menu (correct, it started on an icon)
but no Explorer menu either. The drag just vanishes. It should reach Explorer as the slower drag does
(DESK-077): Explorer gets a right-drag from where it started to where it was released and shows Copy here /
Move here.

**Why this priority**: it silently loses a standard Windows gesture on the user's own files, and DESK-077 promises
presses on icons go back to Explorer.

**Independent Test**: decide a released box whose icon check hadn't run yet, starting on an icon; check the drag
from start to release is handed to Explorer and no Pickets menu opens.

**Acceptance Scenarios**:

1. **Given** Windows' icons show and the icon check for a press hasn't run yet, **When** the user releases a
   right-drag that started on an icon, **Then** no Pickets menu opens and Explorer is given a right-drag from the
   press point to the release point, so it shows its own menu there.
2. **Given** the same, **When** the drag started on empty desktop, **Then** Pickets' menu follows DESK-074 as
   before and Explorer is given nothing.
3. **Given** the icon check already ran (the usual case), **When** the user releases, **Then** nothing changes
   from today (DESK-077).

### Edge Cases

- A box smaller than 16 × 16 that started on an icon is handed to Explorer too: the size limit is about Pickets'
  menu, and the drag was Explorer's.
- When Explorer can't be asked, the start counts as on an icon (as in DESK-077), so the drag goes to Explorer.
- A right-click without a drag released before the check: unchanged, it is already replayed as a right-click
  where it was released (DESK-072), which lands on the same icon.
- The replayed drag ends with the mouse where the user released it; if the mouse moved on in the few milliseconds
  before the hand-back, it moves back to that point.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: A right-drag released before the icon check ran, that started on one of Windows' icons (or where
  Explorer can't be asked), MUST be given to Explorer as a right-drag from where it started to where it was
  released, and open no Pickets menu (→ DESK-077).
- **FR-002**: One that started on empty desktop MUST open Pickets' menu as DESK-074 says, and give Explorer
  nothing (→ DESK-077).

## Living Spec Changes *(mandatory)*

| Requirement | Area file | Change | Text in docs/specs |
|-------------|-----------|--------|--------------------|
| DESK-077 | docs/specs/desktop.md | changed | While Windows' own desktop icons show (before the takeover, DESK-001, or after showing them, DESK-013 and DESK-091), Pickets checks right after a right press whether it landed on an icon. On an icon (or when Explorer can't be asked) the press goes back to Explorer and so does the rest of that drag: no box, and right-dragging an icon gives Explorer's own menu (Copy here, Move here…). On empty desktop the box works as with the icons hidden. A box released before the check ran opens its menu only if it started on empty desktop; one that started on an icon is given to Explorer as a right-drag from where it started to where it was released, so Explorer shows its own menu there. |

DESK-077 keeps its number: it still means "right presses on Windows' icons belong to Explorer"; the text only
stops leaving the early-release case without an owner.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: 0 right-drags that start on a desktop icon end with neither Pickets' menu nor Explorer's.
- **SC-002**: A right-drag on empty desktop never gives Explorer anything, whenever it is released.

## Assumptions

- The early release is rare (the check is queued right after the press and normally runs within milliseconds); a
  replay after the fact is accepted instead of holding the release until the check has run, which would stall the
  mouse hook.
- Explorer's drag reacts to a replayed press, move and release as to real ones (it does for the replayed press of
  DESK-077 already); confirmed on a real desktop, hence part of the check is manual.
