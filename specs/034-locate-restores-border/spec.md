# Feature Specification: Locate gives the fence its own border back

**Feature Branch**: `034-locate-restores-border`

**Created**: 2026-12-04

**Status**: Implemented

**Input**: User description: "Clicking Locate twice within 2 seconds leaves a fence with a permanent blue border, and even one Locate leaves a border that no longer follows the light, dark or high-contrast theme"

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Locating twice leaves no blue border (Priority: P1)

A user can't find a fence and clicks Locate, then clicks it again a moment later. The fence pulses blue for
2 seconds and then has its own thin border again, not a blue one for good.

**Why this priority**: a stuck blue border looks like a bug and hides the fence's own look until Pickets restarts.

**Independent Test**: Locate a fence twice within 2 seconds, wait, read its border.

**Acceptance Scenarios**:

1. **Given** a fence, **When** the user clicks Locate and again within 2 seconds, **Then** after the pulse the
   fence's border is its own 1 px border again.

### User Story 2 - After Locate the border still follows the theme (Priority: P1)

A user located a fence, then switches Windows to a high-contrast theme (or Pickets between light and dark). The
fence's border changes with the theme like every other fence's.

**Why this priority**: high-contrast users rely on the border to see the fence (A11Y-040).

**Independent Test**: Locate a fence, wait for the pulse to end, change the fence's edge color, read the border.

**Acceptance Scenarios**:

1. **Given** a fence that was located, **When** the theme's edge color changes after the pulse, **Then** the
   fence's border takes the new color.

### Edge Cases

- Locate while the pulse runs shows a fence that was hidden in between, and doesn't restart the pulse.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: After the pulse the border MUST be the fence's own again, following the theme, however many times
  Locate was clicked (→ FENCE-086).

## Living Spec Changes *(mandatory)*

| Requirement | Area file | Change | Text in docs/specs |
|-------------|-----------|--------|--------------------|
| FENCE-086 | docs/specs/fences.md | changed | Locate (Pickets window) shows a hidden fence, lifts it above all windows and gives it a 3 px blue pulsing border for 2 seconds, then puts its border and place back: its own 1 px border, which follows the theme again (light, dark, high contrast). Locate again while it pulses doesn't start another pulse. |

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: 2 seconds after the last pulse started, a located fence's border is the same as a fence that was never
  located, whatever the theme.

## Assumptions

- The pulse's look and length are unchanged.
