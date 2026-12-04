# Feature Specification: Only the Start with Windows switch changes the startup entry

**Feature Branch**: `046-startup-entry-own-switch`

**Created**: 2026-12-04

**Status**: Implemented

**Input**: User description: "Any Settings switch points Start with Windows at whichever copy is running: every switch on the Settings page writes the startup entry again, so turning on thumbnails in a portable copy makes Windows start the portable copy instead of the installed one"

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Other switches leave the startup entry alone (Priority: P1)

A user has Pickets installed with "Start with Windows" on and runs a portable copy, which shares its settings. The
portable copy shows the switch on (the entry exists) and leaves the entry alone at start (CFG-041). But today any
switch the user flips in its Settings, say "Snap to a grid", writes the entry again with the portable copy's path,
and from then on Windows starts the portable copy. After this change only the "Start with Windows" switch itself
writes or deletes the entry.

**Why this priority**: the user ends up running a copy they didn't choose, the very thing spec 016 set out to stop.

**Independent Test**: decide, for the switch's value before and after a Settings change, whether the entry is
written.

**Acceptance Scenarios**:

1. **Given** "Start with Windows" shows on, **When** another switch is flipped, **Then** the startup entry isn't
   written.
2. **Given** "Start with Windows" shows off, **When** another switch is flipped, **Then** nothing is deleted or
   written.
3. **Given** it shows off, **When** the user turns it on, **Then** the entry is written for this copy (CFG-040).
4. **Given** it shows on, **When** the user turns it off, **Then** the entry is deleted (CFG-040).

### Edge Cases

- Turning the switch on in a portable copy still points the entry at that copy: the user's explicit choice (CFG-040).

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: Only a change of the "Start with Windows" switch itself MUST write or delete the startup entry; any
  other Settings change MUST leave it as it is (→ CFG-042).

## Living Spec Changes *(mandatory)*

| Requirement | Area file | Change | Text in docs/specs |
|-------------|-----------|--------|--------------------|
| CFG-042 | docs/specs/config.md | added | Only turning "Start with Windows" itself on or off writes or deletes the startup entry; changing any other setting leaves it as it is, also when it points at another copy (CFG-041). |

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: Flipping any Settings switch other than "Start with Windows" changes the startup entry 0 times.

## Assumptions

- The switch still shows on whenever an entry exists (CFG-041, unchanged).
