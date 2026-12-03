# Feature Specification: Pickets' own shortcuts clashing are named as such

**Feature Branch**: `027-shortcut-clash-message`

**Created**: 2026-12-03

**Status**: Implemented

**Input**: User description: "Setting two Pickets shortcuts to the same keys says the second is already used by another app, though Pickets itself holds it"

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Settings says which Pickets shortcut already has the keys (Priority: P1)

A user sets "Next desktop profile" to Ctrl+Alt+F, which "Search fences" already uses. Settings says
"Ctrl+Alt+F is already used for “Search fences”. Pick a different shortcut." instead of blaming another app, so the
user knows what to change.

**Why this priority**: the old message sends the user hunting for an app that isn't there.

**Independent Test**: plan two shortcuts with the same keys and read the message.

**Acceptance Scenarios**:

1. **Given** Search fences `Ctrl+Alt+F` and Next desktop profile `ctrl + alt + f`, **When** shortcuts are set up,
   **Then** Search fences keeps them and Next desktop profile is flagged "Ctrl+Alt+F is already used for “Search
   fences”." (the text as the user wrote it).
2. **Given** four different shortcuts, **Then** nothing is flagged for a clash.

### Edge Cases

- A shortcut that isn't valid is flagged as before (KEY-023) and doesn't count as taking any keys.
- A shortcut another app holds is still "already used by another app" (KEY-023).

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: A later Pickets shortcut with the same keys as an earlier one MUST be flagged as used for that earlier
  shortcut's box, not registered, and not blamed on another app (→ KEY-024).

## Living Spec Changes *(mandatory)*

| Requirement | Area file | Change | Text in docs/specs |
|-------------|-----------|--------|--------------------|
| KEY-024 | docs/specs/shortcuts.md | new | Two Pickets shortcuts set to the same keys (compared as read back, KEY-013): the first in the order hide or show, search, in front, next profile keeps them, and each later one is flagged `<shortcut> is already used for “<box name>”.` (then `Pick a different shortcut.`, as in KEY-023) instead of being blamed on another app. |

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: A clash between Pickets' own shortcuts is never reported as another app.

## Assumptions

- The order follows KEY-001 and the boxes' names follow KEY-020.
