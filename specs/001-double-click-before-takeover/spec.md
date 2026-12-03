# Feature Specification: Desktop double-click leaves Windows' icons alone before the takeover

**Feature Branch**: `fix/spec-bugs` (feature folder `specs/001-double-click-before-takeover/`)

**Created**: 2026-12-03

**Status**: Implemented (recorded after the fact; see commit 58ad0a7)

**Input**: User description: "Desktop double-click never hides Windows' icons before Pickets has taken over the desktop" (commit 58ad0a7)

## User Scenarios & Testing *(mandatory)*

### User Story 1 - A fresh install never hides my desktop icons (Priority: P1)

Someone has just installed Pickets and hasn't put any desktop items in a fence yet. Pickets promises to leave their
desktop alone until then, but "Double-click the desktop to show desktop icons" is on by default, so one double-click
on empty desktop hid all of Windows' own icons while no fence was holding them. After the fix a double-click never
touches the icons until Pickets has taken over the desktop; from then on the switch works as before.

**Why this priority**: It is the only story. Icons vanishing on a fresh install breaks the promise that Pickets
leaves the desktop alone until the user puts items in a fence.

**Independent Test**: With the icon switch on and the desktop not taken over, double-click empty desktop: the icons
stay. Put desktop items in a fence, double-click again: the icons toggle.

**Acceptance Scenarios**:

1. **Given** a first start (desktop not taken over) with "Double-click the desktop to show desktop icons" on,
   **When** the user double-clicks empty desktop, **Then** Windows' desktop icons stay as they are.
2. **Given** the desktop not taken over and "Double-click the desktop to hide fences" off, **When** Pickets runs,
   **Then** desktop double-clicks aren't watched at all.
3. **Given** the desktop not taken over and "Double-click the desktop to hide fences" on, **When** the user
   double-clicks empty desktop, **Then** the fences hide or show and the icons stay as they are.
4. **Given** the icon switch on, **When** Pickets takes over the desktop, **Then** from that moment a double-click on
   empty desktop hides or shows Windows' icons.
5. **Given** a taken-over desktop, **When** the user chooses Delete all fences, **Then** a double-click no longer
   hides or shows the icons.

### Edge Cases

- Icon switch off: a double-click never toggles the icons, taken over or not (unchanged).
- A settings file from before Pickets saved whether it had taken over counts as taken over when a fence holds desktop
  items; the icon toggle follows that answer.
- Both switches off: clicks aren't watched, taken over or not (unchanged).

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: Until Pickets has taken over the desktop, a double-click on empty desktop MUST NOT hide or show Windows'
  own desktop icons, whatever the icon switch says (→ DESK-095).
- **FR-002**: Until then, desktop double-clicks MUST only be watched when "Double-click the desktop to hide fences" is
  on (→ DESK-095).
- **FR-003**: The icon toggle MUST start working the moment the desktop is taken over and stop again after Delete all
  fences (→ DESK-095).
- **FR-004**: Once the desktop is taken over, the icon switch MUST toggle Windows' icons on a double-click on empty
  desktop, as before (→ DESK-091).

## Living Spec Changes *(mandatory)*

| Requirement | Area file | Change | Text in docs/specs |
|-------------|-----------|--------|--------------------|
| DESK-091 | docs/specs/desktop.md | changed | With the first on, a double-click on empty desktop hides or shows all fences, the same as Ctrl+Alt+H; with the second on and the desktop taken over (DESK-095), it toggles Windows' own desktop icons behind the fences. With neither on, clicks aren't watched; turning the first off while fences are hidden shows them again. [manual] |
| DESK-095 | docs/specs/desktop.md | new | Until Pickets has taken over the desktop (DESK-001), a double-click never hides or shows Windows' own desktop icons, whatever `DoubleClickDesktopToToggleIcons` says; clicks are then only watched when `DoubleClickPeekFences` is on. The icon toggle starts working the moment the desktop is taken over and stops again after Delete all fences. |

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: On a fresh install with default settings, 0 double-clicks on empty desktop change whether Windows'
  desktop icons show.
- **SC-002**: After the takeover, every double-click on empty desktop with the icon switch on hides or shows the
  icons, as before the fix.
- **SC-003**: After Delete all fences, the desktop shows Windows' icons and double-clicks leave them showing.

## Assumptions

- "Taken over" means what DESK-001 and the takeover rules already say: desktop items were first put in a fence
  (Auto-Import, dragging items in, restoring a layout).
- The switch's default stays on (DESK-090); the fix changes when the switch applies, not its default.
- Whether a double-click counts (empty desktop only, timing, Pickets windows excluded) is unchanged (DESK-092 to
  DESK-094).
