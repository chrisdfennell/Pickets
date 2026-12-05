# Feature Specification: Shortcut boxes let Tab through and can record Pickets' own keys

**Feature Branch**: `047-shortcut-box-keys`

**Created**: 2026-12-04

**Status**: Implemented

**Input**: User description: "Settings → Keyboard shortcuts boxes swallow Tab and Shift+Tab, so keyboard focus is trapped; and a combination Pickets has registered right now (the box's own shortcut, or another Pickets shortcut like Ctrl+Alt+H) can't be recorded: Windows hands it to Pickets as a global shortcut, which runs its action (all fences hide) instead"

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Tab leaves a shortcut box (Priority: P1)

A keyboard or screen-reader user tabs through Settings. Today, once Tab lands in a shortcut box, the box takes every
key, Tab and Shift+Tab included, and the user can't get out without Esc (which they may not know). After this
change Tab and Shift+Tab move on as everywhere else, and the box shows its saved shortcut again.

**Why this priority**: a keyboard trap is an accessibility failure; everything must work from the keyboard.

**Independent Test**: press Tab in a shortcut box and see that the box lets it through.

**Acceptance Scenarios**:

1. **Given** a shortcut box has focus, **When** Tab is pressed, **Then** the box doesn't take it and focus moves on.
2. **Given** a shortcut box has focus, **When** Shift+Tab is pressed, **Then** focus moves back.
3. **Given** a shortcut box has focus, **When** Ctrl+Alt+Tab is pressed, **Then** it is recorded like any other key.

---

### User Story 2 - Pickets' own shortcuts can be recorded (Priority: P1)

A user wants "Search fences" on Ctrl+Alt+H, which "Hide or show all fences" has now, or wants to press the box's
current shortcut again. Today Windows delivers that press to Pickets as a global shortcut: the fences hide and the
box never sees the keys, so the "already used for" message (KEY-024) can never show. After this change Pickets
releases its global shortcuts while a shortcut box has keyboard focus and registers them again when it loses focus.

**Why this priority**: changing a shortcut to a combination Pickets uses is impossible, and pressing it does
something unexpected.

**Independent Test**: focus a box and check that another program could take Pickets' shortcut; leave it and check
that Pickets holds it again and its action runs.

**Acceptance Scenarios**:

1. **Given** Pickets holds its shortcuts, **When** a shortcut box gets keyboard focus, **Then** they are released.
2. **Given** a box with focus, **When** it loses focus, **Then** the shortcuts are registered again and run their
   actions.
3. **Given** Ctrl+Alt+H is "Hide or show all fences", **When** it is pressed in the "Search fences" box, **Then** the
   box records it and Settings flags `Ctrl+Alt+H is already used for “Hide or show all fences”.` (KEY-024).

### Edge Cases

- Switching to another app while a box has focus takes keyboard focus away from it, so the shortcuts work there.
- Esc still leaves the box without changing anything (KEY-021).

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: Pickets' global shortcuts MUST be released while a shortcut box has keyboard focus and registered again
  when it loses it (→ KEY-025).
- **FR-002**: Tab and Shift+Tab without Ctrl, Alt or Win MUST move focus out of a shortcut box (→ KEY-026).

## Living Spec Changes *(mandatory)*

| Requirement | Area file | Change | Text in docs/specs |
|-------------|-----------|--------|--------------------|
| KEY-025 | docs/specs/shortcuts.md | added | While a shortcut box has keyboard focus, Pickets' global shortcuts are released, so every combination reaches the box, the box's own shortcut and Pickets' other shortcuts included (a repeat is then flagged as in KEY-024); when the box loses focus they are registered again. |
| KEY-026 | docs/specs/shortcuts.md | added | Tab and Shift+Tab in a shortcut box move the keyboard focus on, as anywhere else (leaving the box as in KEY-021); with Ctrl, Alt or Win held, Tab is recorded like any other key. |

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: Every Settings control can be reached and left with Tab and Shift+Tab alone.
- **SC-002**: Each of Pickets' four shortcuts can be recorded in any box.

## Assumptions

- Decided (reversible, recorded here): the shortcuts are released for as long as a box has keyboard focus, not only
  while it waits for a press; that is the moment Windows would otherwise take the keys.
