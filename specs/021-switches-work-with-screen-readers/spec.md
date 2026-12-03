# Feature Specification: Switches work the same with screen readers and voice control

**Feature Branch**: `021-switches-work-with-screen-readers`

**Created**: 2026-12-03

**Status**: Implemented

**Input**: User description: "Settings switches only apply and save when clicked; toggled by a screen reader or voice control they change on screen but nothing is applied or saved"

## User Scenarios & Testing *(mandatory)*

### User Story 1 - A switch toggled without a mouse takes effect (Priority: P1)

A Narrator or Voice Access user turns a Settings switch on (for example "Start with Windows"). The switch flips, the
setting takes effect and is saved, exactly as when someone clicks it. Today the switch flips on screen, but nothing
is applied or saved, so the setting silently reverts on the next start.

**Why this priority**: the constitution (principle VI) promises that everything works from the keyboard and with
screen readers; a setting that silently doesn't stick fails those users.

**Independent Test**: toggle a switch through UI Automation and check its click handler ran.

**Acceptance Scenarios**:

1. **Given** a Settings switch that is off, **When** a screen reader toggles it, **Then** it is on and the setting is
   applied and saved, as with a click.
2. **Given** the same switch, **When** it is clicked, **Then** it behaves as before (no double apply).
3. **Given** the Pickets window, **Then** every switch in it behaves this way, the monitor tile editor's Graph switch
   included.

### Edge Cases

- A disabled switch can't be toggled through UI Automation either (as with a click).
- Loading the Settings page must not apply or save anything (no change from today).

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: Every switch in the Pickets window MUST act on a UI Automation toggle the same as on a click (→ A11Y-035).

## Living Spec Changes *(mandatory)*

| Requirement | Area file | Change | Text in docs/specs |
|-------------|-----------|--------|--------------------|
| A11Y-035 | docs/specs/access.md | new | Every switch in the Pickets window (Settings and the monitor tile editor) does the same when a screen reader or voice control toggles it (UI Automation Toggle) as when it is clicked: it flips, and its setting is applied and saved. |

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: 100% of the window's switches apply their setting when toggled by a screen reader.

## Assumptions

- Keyboard Space on a focused switch already counts as a click and is unchanged.
