# Feature Specification: The Search tile's name follows its hint

**Feature Branch**: `026-search-tile-name-follows`

**Created**: 2026-12-03

**Status**: Implemented

**Input**: User description: "The Search tile's screen-reader name keeps the hint it had at startup after the global shortcuts setting or the search shortcut changes"

## User Scenarios & Testing *(mandatory)*

### User Story 1 - A screen reader hears the tile's current hint (Priority: P1)

A Narrator user turns "Use global shortcuts" on, or changes the search shortcut. Back on Home, the Search tile is read
with its current hint ("Find any item (Ctrl+Alt+F)"), not the one it had when Pickets started.

**Why this priority**: a screen reader announcing a shortcut that isn't on (or an old one) sends the user wrong.

**Independent Test**: change the setting, go back to Home, read the tile's name.

**Acceptance Scenarios**:

1. **Given** global shortcuts off at start (name "… Find any item in any fence"), **When** the user turns them on,
   **Then** the tile is read with "Find any item (Ctrl+Alt+F)".
2. **Given** that, **When** the search shortcut changes, **Then** the name names the new shortcut.

### Edge Cases

- Other buttons keep the names they got at startup (A11Y-030, unchanged).

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: A button whose words change MUST be read by its current words (→ A11Y-036).

## Living Spec Changes *(mandatory)*

| Requirement | Area file | Change | Text in docs/specs |
|-------------|-----------|--------|--------------------|
| A11Y-036 | docs/specs/access.md | new | A button whose words change while the window is open (the Search tile's hint, APP-021) is read by its current words: its name follows the change. |

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: The Search tile's name always holds its visible hint.

## Assumptions

- The tile's visible hint already follows the setting (APP-021); only its accessible name lagged.
