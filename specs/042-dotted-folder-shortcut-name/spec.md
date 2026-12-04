# Feature Specification: Shortcuts to folders keep the folder's whole name

**Feature Branch**: `042-dotted-folder-shortcut-name`

**Created**: 2026-12-04

**Status**: Implemented

**Input**: User description: "Dropping a folder with a dot in its name on a fence and choosing Create a shortcut names the shortcut wrong: 'Project.Alpha' becomes 'Project.lnk', 'v1.2' becomes 'v1.lnk', 'Node.js apps' becomes 'Node.lnk', and unrelated drops can collide into '(2)' names. ITEM-046 says the shortcut is named after the item."

## User Scenarios & Testing *(mandatory)*

### User Story 1 - The tile reads like the folder (Priority: P1)

A user drops the folder "Project.Alpha" from another drive on a fence and picks "Create a shortcut on the desktop".
The new tile should read "Project.Alpha". Today it reads "Project", as if ".Alpha" were a file extension, and a
second folder "Project.Beta" turns into "Project (2)".

**Why this priority**: the user can't tell the shortcuts apart, and the names don't match the folders they open.

**Independent Test**: drop a folder with a dot in its name, create a shortcut, and read the file name.

**Acceptance Scenarios**:

1. **Given** the folder "Project.Alpha", **When** a shortcut to it is created by a drop, **Then** it is named
   "Project.Alpha.lnk".
2. **Given** the folders "v1.2" and "Node.js apps", **When** shortcuts are created, **Then** they are "v1.2.lnk" and
   "Node.js apps.lnk".
3. **Given** the file "Report.pdf", **When** a shortcut is created, **Then** it is still "Report.lnk" (unchanged).

### Edge Cases

- A name that is already taken on the desktop still gets the first free name (ITEM-047, unchanged).

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: A shortcut created to a dropped folder MUST be named after the folder's whole name, dots included;
  one to a file keeps the file's name without its extension (→ ITEM-046).

## Living Spec Changes *(mandatory)*

| Requirement | Area file | Change | Text in docs/specs |
|-------------|-----------|--------|--------------------|
| ITEM-046 | docs/specs/items.md | changed | Create a shortcut puts a shortcut named after the item on the user's desktop, pointing at the item where it is (folders too), and adds it to the fence: a file's name without its extension plus `.lnk` ("Report.pdf" gives "Report.lnk"), a folder's whole name, dots included ("Project.Alpha.lnk", "v1.2.lnk"). |

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: Every shortcut made to a dropped folder reads exactly like the folder's name.

## Assumptions

- Files keep today's rule (the extension is dropped) so their tiles don't change.
