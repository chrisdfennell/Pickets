# Feature Specification: The second click on Show desktop puts the fences behind the windows again

**Feature Branch**: `fix/show-desktop-corner`

**Created**: 2027-01-01

**Status**: Implemented

**Input**: Comment on pull request #44: clicking the far corner of the taskbar shows the desktop and the fences; clicking
it again brings the windows back, but the fences stay on top of them.

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Peek at the desktop and go back to work (Priority: P1)

With windows open over the fences, the user clicks the far corner of the taskbar, looks at the desktop, and clicks the
same corner again.

**Why this priority**: the fences cover the windows the user is working in, every time.

**Independent Test**: the two clicks with two windows open over a fence, in a virtual machine; the same steps on the
pretend screen of the unit tests.

**Acceptance Scenarios**:

1. **Given** windows over the fences, **When** the corner is clicked twice, **Then** the windows are back and every fence
   is behind them.
2. **Given** the same, **When** Win+D is pressed twice, or Win+D and then the corner, **Then** the result is the same.
3. **Given** the desktop is shown, **When** the windows come back and none of them comes to the front, **Then** the fences
   are down within a quarter second and don't go up again.

### Edge Cases

- Fences in front (Ctrl+Alt+Space), the search and finding a fence: what was asked for stays up.
- Windows on another virtual desktop, sleeping Store apps, always-on-top and tool windows don't count as "the windows are
  back": they can be there while the desktop is shown.
- With only always-on-top windows coming back, and none of them in front, the fences stay up until one is used.
- A window that is still above the desktop while Windows minimizes the rest: the fences wait, so they don't flash.
- A window that comes back on another monitor only: the desktop isn't shown anymore, so all fences go down.
- With the fences down nothing runs, as before.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: A fence that goes back down while the desktop is still shown MUST end up below the minimized windows too
  (→ DESK-116).
- **FR-002**: A fence that is above an app window without being asked for MUST be put below it at the next look
  (→ DESK-116).
- **FR-003**: Lifted fences MUST go down when an app window is above the desktop, whatever is in front (→ DESK-117,
  DESK-108).

## Living Spec Changes *(mandatory)*

| Requirement | Area file | Change | Text in docs/specs |
|-------------|-----------|--------|--------------------|
| DESK-108 | docs/specs/desktop.md | changed | Show desktop lifts every shown fence or none: one that is left behind, or was up already, is put with the others at the next look. While fences are lifted Pickets looks 4 times a second; when they are down it doesn't look until another window comes to the front or a fence is shown or clicked. |
| DESK-116 | docs/specs/desktop.md | new | When the desktop stops being shown (Win+D again, or a second click on the far corner of the taskbar), the fences are behind the windows Windows brings back, as desktop icons are, also when none of those windows comes to the front: a fence that goes back down goes below every app window, the minimized ones too, and one that is above an app window at a later look (DESK-107) is put below it. |
| DESK-117 | docs/specs/desktop.md | new | While fences are lifted, an app window above the desktop window means the desktop is no longer shown: they go back down at the next look (DESK-108), even when the desktop, or no window at all, is in front. They aren't lifted either while there is one. App windows are those that are on screen: not minimized, not on another virtual desktop or otherwise hidden by Windows, not always on top, and not a tool window or one that never takes the focus (the taskbar, fences). |

DESK-104 stays as it is: what comes to the front still puts the fences back.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: After the second click no fence is above a window that came back, a quarter second later, every time.
