# Feature Specification: After a silent sign-in the window opens on a screen

**Feature Branch**: `fix/tray-window-on-screen`

**Created**: 2026-12-31

**Status**: Implemented

**Input**: Found while reading pull request #47: with "Start silently" on, the window gets its place at sign-in but may open hours later. If the monitor it was placed on has been unplugged by then, it opens where nobody can see it.

## User Scenarios & Testing *(mandatory)*

### User Story 1 - The window opens where I can see it (Priority: P1)

A laptop signs in silently while docked, with the Pickets window saved on the external monitor. The laptop is
undocked, and only then is Pickets opened from the tray.

**Why this priority**: a window off every screen looks like Pickets doesn't open at all.

**Independent Test**: create a window far off every screen without showing it, open it, read its position.

**Acceptance Scenarios**:

1. **Given** a silent sign-in and a monitor unplugged since, **When** the window is opened for the first time,
   **Then** it is on the nearest screen.
2. **Given** a silent sign-in and the same monitors, **When** the window is opened, **Then** it is at the saved
   position, maximized if it was.

### Edge Cases

- No saved position: the window opens centered, as before.
- A window that has been open since the start keeps its place when it comes back from the tray, as before.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: The first opening after a silent sign-in MUST place the window against the screens that are there at
  that moment (→ APP-013).

## Living Spec Changes *(mandatory)*

| Requirement | Area file | Change | Text in docs/specs |
|-------------|-----------|--------|--------------------|
| APP-013 | docs/specs/app.md | new | A window that hasn't been open since a silent sign-in is placed when it first opens: at the saved position, or, when its title bar is no longer on any screen by then (a monitor was unplugged since), moved onto the nearest screen. |

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: The first opening after a silent sign-in is on a screen 100% of the time.

## Assumptions

- Starting by hand places the window right before it opens (APP-011, APP-012) and needs no change.
