# Feature Specification: Fitting a rolled-up fence moves its stack along

**Feature Branch**: `035-fit-rolled-up-in-stack`

**Created**: 2026-12-04

**Status**: Implemented

**Input**: User description: "Turning on Keep fitted (or Fit to contents) for a rolled-up fence with a fence stacked under it leaves it covering the fence below"

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Keep fitted on a rolled-up fence pushes the stack down (Priority: P1)

A user has a rolled-up fence with another fence stacked right under its title bar. They turn on Keep fitted to
contents for the rolled-up fence. It opens and fits its tiles, and the fence below moves down with it, staying
stacked under it instead of being covered.

**Why this priority**: a fence covering another hides its tiles; the user has to drag fences apart by hand.

**Independent Test**: stack a fence under a rolled-up one, turn on Keep fitted for the rolled-up one, check the
fence below.

**Acceptance Scenarios**:

1. **Given** a rolled-up fence with tiles and a fence stacked under its title bar, Keep stacked fences together on,
   **When** the user turns Keep fitted to contents on for the rolled-up fence, **Then** it opens and fits its
   tiles, and the fence below sits right under its new bottom edge.

### User Story 2 - Fit to contents on a rolled-up fence opens it like the title bar does (Priority: P1)

The same stack, and the user picks Fit to contents for the rolled-up fence. It opens the way a double-click on its
title bar opens it: the fence below moves down, and with One open fence per stack on, the other fences of the stack
roll up. Then it fits its tiles, and the stack follows.

**Why this priority**: same harm as story 1; and One open fence per stack was ignored.

**Independent Test**: as story 1 with Fit to contents, with and without One open fence per stack.

**Acceptance Scenarios**:

1. **Given** a rolled-up fence with tiles and a fence stacked under it, **When** the user picks Fit to contents,
   **Then** the fence opens and fits, and the fence below sits right under its new bottom edge.
2. **Given** One open fence per stack on and an open fence above the rolled-up one in its stack, **When** the user
   picks Fit to contents for the rolled-up fence, **Then** the fence above rolls up.

### Edge Cases

- A fence opened from a peek by Fit to contents is opened for good, as with a double-click (FENCE-066).
- Without Keep stacked fences together, nothing else moves (FENCE-091, unchanged).

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: Fit to contents on a rolled-up fence MUST open it the way its title bar does, then fit it
  (→ FENCE-070).
- **FR-002**: Turning Keep fitted on for a rolled-up fence MUST open it the way its title bar does, then fit it
  once it is open (→ FENCE-074).
- **FR-003**: The fences stacked below MUST move along through the opening and the fitting (FENCE-091, unchanged),
  and One open fence per stack MUST apply (FENCE-093, unchanged).

## Living Spec Changes *(mandatory)*

| Requirement | Area file | Change | Text in docs/specs |
|-------------|-----------|--------|--------------------|
| FENCE-070 | docs/specs/fences.md | changed | Fit to contents (fence menu) makes a fence just tall enough to show all its tiles without a scrollbar: taller when they don't fit, shorter when it has room to spare, and unchanged when it is fitted already (fitting twice changes nothing). At least 120 px and never past the bottom of its monitor's work area. A rolled-up fence first opens the way its title bar opens it (FENCE-060, with its stack: FENCE-091, FENCE-093), then fits; an empty fence keeps its size. |
| FENCE-074 | docs/specs/fences.md | changed | Turning Keep fitted to contents on for a rolled-up fence opens it the way its title bar does (with its stack: FENCE-091, FENCE-093) and fits it once it is open. |

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: After Fit to contents or Keep fitted on a rolled-up fence, no fence of its stack is covered by it.

## Assumptions

- The 160 ms opening animation stays; the fit follows it.
