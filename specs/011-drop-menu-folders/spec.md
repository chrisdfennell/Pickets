# Feature Specification: Folders in the drop menu

**Feature Branch**: `011-drop-menu-folders`

**Created**: 2026-12-03

**Status**: Implemented

**Input**: User description: "Dropping folders with Move to the desktop skips them without telling the user; the menu should say what happens to folders"

## User Scenarios & Testing *(mandatory)*

### User Story 1 - The drop menu says what happens to folders (Priority: P1)

A user drags some files and a folder from Explorer onto a fence and picks "Move … to the desktop". Today the files
move and the folder silently stays behind. The menu should say up front that folders can't be moved and point to
the option that works for them.

**Why this priority**: silently doing less than asked looks like a bug and loses the user's trust.

**Independent Test**: drop a file and a folder, then only folders, and read the menu.

**Acceptance Scenarios**:

1. **Given** files and folders dropped from outside the desktop, **When** the menu opens, **Then** the Move entry
   counts only the files ("Move 2 files to the desktop", or Move “a.txt” to the desktop for one) and a grayed-out
   line under it reads "Folders can't be moved onto the desktop: use Create a shortcut".
2. **Given** only folders dropped, **When** the menu opens, **Then** there is no Move entry; the grayed-out line,
   "Create a shortcut on the desktop" and "Cancel" are there.
3. **Given** only files dropped, **When** the menu opens, **Then** there is no grayed-out line.
4. **Given** files and folders, **When** the user picks Move, **Then** the files move and the folders stay where they
   are (as before).

### Edge Cases

- One file plus folders: the Move entry names the file.
- Create a shortcut still covers files and folders alike.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: The Move entry MUST count and name only the dropped files (→ ITEM-044).
- **FR-002**: When the drop holds folders, the menu MUST show the grayed-out line "Folders can't be moved onto the
  desktop: use Create a shortcut"; with only folders there MUST be no Move entry (→ ITEM-049).

## Living Spec Changes *(mandatory)*

| Requirement | Area file | Change | Text in docs/specs |
|-------------|-----------|--------|--------------------|
| ITEM-044 | docs/specs/items.md | changed | Files dropped from anywhere else open a menu at the drop point: `Move “name” to the desktop` for one file (curly quotes, as everywhere in Pickets) or "Move N files to the desktop" for several, "Create a shortcut on the desktop" and "Cancel". |
| ITEM-049 | docs/specs/items.md | new | When the drop holds folders, the menu shows the grayed-out line "Folders can't be moved onto the desktop: use Create a shortcut" under the Move entry, and Move counts and moves only the files; with only folders there is no Move entry. |

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: Every drop that holds folders tells the user, before they choose, that folders won't move.

## Assumptions

- Moving whole folders onto the desktop stays out of scope (ITEM-045: folders are not moved).
