# Feature Specification: A case-only rename in Explorer is followed

**Feature Branch**: `041-case-only-rename`

**Created**: 2026-12-04

**Status**: Implemented

**Input**: User description: "A case-only rename in Explorer isn't followed. Renaming 'report.docx' to 'Report.docx' on the desktop: the old name still 'exists' on the case-insensitive file system, so the rename is taken for a save in place and the fence keeps the old path and label for good. Contradicts DESK-062 and ITEM-087 (under its new name). Pickets' own case-only rename already works."

## User Scenarios & Testing *(mandatory)*

### User Story 1 - The tile shows the new capitals (Priority: P1)

A user renames "report.docx" to "Report.docx" on the desktop in Explorer (with Windows' icons showing, or in the
Desktop folder). The tile in its fence should read "Report.docx" once the rename has settled, as it does for any
other rename. Today it keeps "report.docx" until the next start, and config.json keeps the old spelling.

**Why this priority**: the rename looks ignored, and the saved path never catches up.

**Independent Test**: rename a fenced desktop file changing only its case and look at the tile after 2 seconds.

**Acceptance Scenarios**:

1. **Given** "report.docx" in a fence, **When** it is renamed to "Report.docx" outside Pickets, **Then** after the
   rename settles the fence holds "Report.docx" in the same place.
2. **Given** an app that saves by renaming the original away and back (a save in place), **When** it saves,
   **Then** the item stays as it was (DESK-062, unchanged).

### Edge Cases

- A case-only rename that is renamed back within the 2 seconds stays as it was (DESK-062).
- Renaming in Pickets (ITEM-087) is unchanged.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: A rename outside Pickets whose old and new names differ only in case MUST be followed like any other
  rename (→ DESK-062).

## Living Spec Changes *(mandatory)*

| Requirement | Area file | Change | Text in docs/specs |
|-------------|-----------|--------|--------------------|
| DESK-062 | docs/specs/desktop.md | changed | A renamed desktop item stays in its fence, in the same place, under its new name, once the rename has settled (2 seconds after the last delete or rename on the desktop), also when only the case of its name changed ("report.docx" to "Report.docx"). Renamed back within that time (a save by renaming), it stays as it was; renamed and then gone, it leaves its fence. An item renamed while in no fence counts as a new item (DESK-060). |

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: After a case-only rename settles, the fence's tile and config.json show the new spelling, every time.

## Assumptions

- Windows file names are case-insensitive, so an old name that differs only in case from the new one always
  "exists"; that existence is not a save in place.
