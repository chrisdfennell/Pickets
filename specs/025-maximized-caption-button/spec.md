# Feature Specification: The caption button is right when the window opens maximized

**Feature Branch**: `025-maximized-caption-button`

**Created**: 2026-12-03

**Status**: Implemented

**Input**: User description: "When the Pickets window opens maximized its caption button still says Maximize (wrong glyph, tooltip and name) and its content overhangs the screen until the state changes"

## User Scenarios & Testing *(mandatory)*

### User Story 1 - A maximized window offers Restore from the start (Priority: P1)

A user left the Pickets window maximized. Next time it opens maximized, and its caption button shows the restore
glyph, its tooltip and screen-reader name say "Restore", and the content keeps clear of the screen edges, exactly as
after maximizing it by hand.

**Why this priority**: a button that says Maximize on a maximized window is wrong for everyone and misleading for
screen-reader users.

**Independent Test**: start Pickets with the window saved maximized and read the caption button.

**Acceptance Scenarios**:

1. **Given** the window was saved maximized, **When** Pickets starts, **Then** the caption button is read as
   `Restore`.
2. **Given** that window, **When** it is restored to normal, **Then** the button is read as `Maximize` (unchanged).

### Edge Cases

- Opening normal is unchanged (`Maximize`).

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: The caption button and margin MUST match the window state from the moment it opens (→ APP-002).

## Living Spec Changes *(mandatory)*

| Requirement | Area file | Change | Text in docs/specs |
|-------------|-----------|--------|--------------------|
| APP-002 | docs/specs/app.md | changed | Its own title bar has three buttons, read as `Minimize to tray`, `Maximize` (`Restore` while maximized, also when it opened maximized) and `Quit Pickets`; the sidebar has a `Hide to tray` button. |

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: The caption button never says Maximize on a maximized window.

## Assumptions

- The look of the glyphs is unchanged.
