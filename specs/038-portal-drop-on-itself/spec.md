# Feature Specification: Nudging a tile inside its own portal copies nothing

**Feature Branch**: `038-portal-drop-on-itself`

**Created**: 2026-12-04

**Status**: Implemented

**Input**: User description: "Nudging a tile inside its own portal copies the file: pressing on a file tile in a portal, moving past the drag distance and releasing inside the same portal makes 'Video (2).mp4', one copy per selected file, on the window's thread so a big file freezes the app. Spec 012 (free names) turned the old silent skip into this copy."

## User Scenarios & Testing *(mandatory)*

### User Story 1 - A drag inside a portal leaves the folder alone (Priority: P1)

A user presses on "Video.mp4" in a folder portal, moves the mouse a little and lets go inside the same portal. Today
a second file "Video (2).mp4" appears in the folder (one per selected tile), and Pickets hangs while a big file is
copied. Nothing should happen: the file is already in that folder.

**Why this priority**: an accidental nudge makes copies of the user's files and can freeze the app; constitution IV
says Pickets copies files only on a drop the user means.

**Independent Test**: drag a portal's own tile onto the same portal and look at the folder.

**Acceptance Scenarios**:

1. **Given** a portal showing "a.txt", **When** its tile is dragged and released inside the same portal, **Then** no
   file is copied, no menu opens and the cursor shows no copy while over it.
2. **Given** a portal showing a folder, **When** files from that same folder are dropped on it from Explorer,
   **Then** nothing is copied and the cursor shows no copy.
3. **Given** a drop that mixes files from that folder and files from elsewhere, **When** it is dropped, **Then** only
   the files from elsewhere are copied in (under free names, PORTAL-044).

### Edge Cases

- A single folder that sits inside the folder shown, dragged from Explorer, still opens the "Show … in this portal"
  menu (PORTAL-043).
- A portal's tile dropped on another portal or a fence is unchanged (copied in, or the off-desktop menu).

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: A drag that starts and ends in the same portal MUST do nothing (→ PORTAL-045).
- **FR-002**: A file dropped on a portal from the folder it shows MUST NOT be copied; when nothing in a drop is left
  to copy, the cursor MUST show no copy (→ PORTAL-045, PORTAL-044).

## Living Spec Changes *(mandatory)*

| Requirement | Area file | Change | Text in docs/specs |
|-------------|-----------|--------|--------------------|
| PORTAL-044 | docs/specs/portals.md | changed | Dropping files on a portal copies them into the folder it shows, never over a file: a name that is already there gets the first free name, "b (2).txt", "b (3).txt" and so on (as desktop drops do, ITEM-047). Folders dropped together with other items are skipped, and so are files already in that folder (PORTAL-045). |
| PORTAL-045 | docs/specs/portals.md | added | A drop that would only put a portal's files back where they are does nothing: tiles dragged inside their own portal and released there (no copy, no menu), and files dropped from the folder the portal shows; over the portal such a drag shows no copy cursor. In a drop that mixes them, only the files from elsewhere are copied. |

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: 0 files are created by dragging a portal's tiles within the same portal.

## Assumptions

- A drop from the same portal is never meant as "make a copy here": Explorer itself doesn't copy a file onto the
  folder it is in when dragged within that window.
