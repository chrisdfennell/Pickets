# Feature Specification: A maximized window stays maximized through the tray, quitting and a restart

**Feature Branch**: `048-maximized-remembered`

**Created**: 2026-12-04

**Status**: Implemented

**Input**: User description: "Quitting from the tray forgets that the window was maximized, because a window hidden in the tray counts as minimized; and starting Pickets again (or the tray's Restore Pickets) unmaximizes a maximized window that is open"

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Quitting from the tray remembers maximized (Priority: P1)

A user keeps the Pickets window maximized, hides it to the tray, and later quits with the tray's Exit (or Windows
signs out). Today the window counts as minimized at that moment, so `MainMaximized` is saved as false and it opens
normal next time. After this change the state it had before it was hidden is saved.

**Why this priority**: hiding to the tray is how the window normally sits, so the setting is lost almost every time.

**Independent Test**: open maximized, hide to the tray, quit, read config.json.

**Acceptance Scenarios**:

1. **Given** a maximized window hidden in the tray, **When** Pickets quits, **Then** `MainMaximized` is saved as true.
2. **Given** a normal window hidden in the tray, **When** Pickets quits, **Then** `MainMaximized` is saved as false.

---

### User Story 2 - Bringing the window back doesn't unmaximize it (Priority: P2)

The Pickets window is open and maximized, perhaps behind other windows. The user starts Pickets again (or picks
"Restore Pickets" in the tray) to bring it forward. Today it comes forward but no longer maximized. After this change
an open window keeps its state, and a window in the tray comes back as it was before it was hidden.

**Why this priority**: the user loses their window size just by bringing the window forward.

**Independent Test**: open maximized, start a second copy, read the window's state.

**Acceptance Scenarios**:

1. **Given** an open, maximized window, **When** Pickets is started again, **Then** the window is maximized.
2. **Given** a maximized window hidden in the tray, **When** Pickets is started again, **Then** it comes back
   maximized (unchanged).

### Edge Cases

- A window that was never maximized comes back normal, as before.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: Quitting while the window is hidden in the tray MUST save whether it was maximized before it was hidden
  (→ APP-010).
- **FR-002**: Bringing the window back MUST NOT change the state of a window that is open, and MUST bring a hidden
  one back in the state it had before it was hidden (→ APP-071).

## Living Spec Changes *(mandatory)*

| Requirement | Area file | Change | Text in docs/specs |
|-------------|-----------|--------|--------------------|
| APP-010 | docs/specs/app.md | changed | When the window closes (quitting), its position and size (as before maximizing, in device-independent pixels), whether it was maximized (while it is hidden in the tray: whether it was maximized before it was hidden) and the page it showed are saved in `config.json` as `MainLeft`, `MainTop`, `MainWidth`, `MainHeight`, `MainMaximized` and `MainPage` (`Home`, `Settings` or `About`). |
| APP-071 | docs/specs/app.md | changed | Starting Pickets again while it runs brings the running copy's window back as it was before it was hidden (maximized again if it was): shown, no longer minimized, in the taskbar and activated; a window that is already open keeps its state (a maximized one stays maximized). The new copy quits at once without changing anything. |

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: A window maximized before it went to the tray reopens maximized after a quit 100% of the time.
- **SC-002**: Bringing the window back unmaximizes it 0 times.

## Assumptions

- "Restore Pickets" and a double-click on the tray icon bring the window back the same way (APP-053, unchanged).
