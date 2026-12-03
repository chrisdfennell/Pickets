# Feature Specification: Curly quotes in the drop menu

**Feature Branch**: `010-drop-menu-curly-quotes`

**Created**: 2026-12-03

**Status**: Implemented

**Input**: User description: "The drop menu quotes a file name with straight quotes while every other menu uses curly quotes"

## User Scenarios & Testing *(mandatory)*

### User Story 1 - The drop menu reads like the rest of Pickets (Priority: P1)

A user drops one file from outside the desktop onto a fence. The menu that asks what to do names the file in the
same curly quotes every other Pickets menu and question uses (“Notes.txt”).

**Why this priority**: consistency of the text people read; a small polish fix.

**Independent Test**: drop one file from a folder that isn't the desktop and read the first menu entry.

**Acceptance Scenarios**:

1. **Given** one file dropped from outside the desktop, **When** the menu opens, **Then** its first entry reads
   Move “Notes.txt” to the desktop, with curly quotes.

### Edge Cases

- Several files keep "Move N … to the desktop" without quotes (no name to quote).

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: The drop menu MUST quote a single item's name with curly quotes “ ” (→ ITEM-044).

## Living Spec Changes *(mandatory)*

| Requirement | Area file | Change | Text in docs/specs |
|-------------|-----------|--------|--------------------|
| ITEM-044 | docs/specs/items.md | changed | Files dropped from anywhere else open a menu at the drop point: `Move “name” to the desktop` (curly quotes, as everywhere in Pickets; or "Move N items to the desktop"), "Create a shortcut on the desktop" and "Cancel". |

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: No Pickets menu entry quotes a name with straight quotes.

## Assumptions

- Only the quote marks change; the rest of the menu stays as it is (folder handling is feature 011).
