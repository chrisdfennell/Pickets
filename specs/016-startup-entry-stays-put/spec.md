# Feature Specification: The startup entry stays with the copy that owns it

**Feature Branch**: `016-startup-entry-stays-put`

**Created**: 2026-12-03

**Status**: Implemented

**Input**: User description: "Starting a portable copy once makes Windows start the portable copy instead of the installed one; a copy should only rewrite the startup entry when it is its own, missing, or points at a file that is gone"

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Trying a portable copy doesn't take over startup (Priority: P1)

A user has Pickets installed with "Start with Windows" on, and runs a portable copy once to try something. The
installed and portable copies share their settings, so today the portable copy rewrites the startup entry to its
own path at start, and from then on Windows starts the portable copy. After this change the installed copy keeps
starting with Windows.

**Why this priority**: the user ends up running a copy they didn't choose, often an older or test build.

**Independent Test**: decide, for a given startup entry and running copy, whether the entry is rewritten.

**Acceptance Scenarios**:

1. **Given** an entry pointing at the installed Pickets.exe (which exists), **When** a portable copy starts, **Then**
   the entry is left alone.
2. **Given** an entry pointing at this copy, **When** it starts, **Then** the entry is written again (unchanged path).
3. **Given** an entry pointing at a Pickets.exe that no longer exists (moved or updated), **When** a copy starts,
   **Then** the entry now points at this copy.
4. **Given** no entry while "Start with Windows" is on, **When** a copy starts, **Then** the entry is written for it.
5. **Given** no entry and the setting off, **When** a copy starts, **Then** nothing is written.

### Edge Cases

- Turning "Start with Windows" on in a copy's Settings still points the entry at that copy: that is the user's
  explicit choice (CFG-040, unchanged).
- Paths are compared without regard to case, with or without the quotes around them.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: At start, a copy MUST rewrite the startup entry only when it is missing while the setting is on, points
  at this copy, or points at a file that no longer exists; otherwise it MUST leave it alone (→ CFG-041).

## Living Spec Changes *(mandatory)*

| Requirement | Area file | Change | Text in docs/specs |
|-------------|-----------|--------|--------------------|
| CFG-041 | docs/specs/config.md | changed | At start, the startup entry is written again with the running Pickets.exe's path only when it belongs to this copy: when it is missing while the setting is on, when it already points at this Pickets.exe, or when the file it points at no longer exists (a moved or updated copy). An entry that points at another Pickets.exe that still exists (the installed copy, when a portable one starts) is left alone. The switch shows on whenever the entry exists. |

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: Starting a portable copy changes the startup entry of an existing installed copy 0 times.

## Assumptions

- Decided by the maintainer (2026-12-03): a copy only keeps its own entry up to date; another copy's entry is left
  alone unless the user turns the switch on in this copy.
