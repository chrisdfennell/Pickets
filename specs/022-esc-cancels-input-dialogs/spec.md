# Feature Specification: Esc cancels input dialogs

**Feature Branch**: `022-esc-cancels-input-dialogs`

**Created**: 2026-12-03

**Status**: Implemented

**Input**: User description: "Esc doesn't cancel input dialogs (naming a layout, a tab, a fence); only the X closes them"

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Esc backs out of an input dialog (Priority: P1)

A user opens "Rename Fence" or "Save Layout" by mistake and presses Esc. The dialog closes and nothing changes, as in
every other Windows dialog and in Pickets' own message dialogs (APP-092).

**Why this priority**: keyboard users expect Esc to cancel; today they must reach for the mouse.

**Independent Test**: open an input dialog and press Esc.

**Acceptance Scenarios**:

1. **Given** an input dialog, **When** the user presses Esc, **Then** it closes without an answer.
2. **Given** an input dialog, **When** the user presses Enter, **Then** OK is pressed (unchanged).

### Edge Cases

- Esc while the text box has text still cancels (the text is not used).

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: Esc in an input dialog MUST act as its Cancel button (→ APP-097).

## Living Spec Changes *(mandatory)*

| Requirement | Area file | Change | Text in docs/specs |
|-------------|-----------|--------|--------------------|
| APP-097 | docs/specs/app.md | new | Esc in an input dialog does what its `Cancel` does: it closes the dialog without an answer and nothing is changed. |

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: Every input dialog can be left with Esc.

## Assumptions

- Matches the message dialogs' Esc behavior (APP-092).
