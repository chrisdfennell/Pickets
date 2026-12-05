# Feature Specification: A background can be chosen under high contrast

**Feature Branch**: `037-contrast-background-choice`

**Created**: 2026-12-04

**Status**: Implemented

**Input**: User description: "Under a Windows high-contrast theme, choosing a background picture is refused with a false error: high contrast shows no picture, so the check thinks the file can't be shown and the choice isn't saved"

## User Scenarios & Testing *(mandatory)*

### User Story 1 - The choice is kept and shows once contrast is off (Priority: P1)

A user works under a high-contrast theme now and then. While it is on, they choose a picture as a fence's
background. Pickets doesn't claim the file can't be used: it saves the choice, keeps showing the fence in the
theme's colors while contrast is on, and shows the picture once contrast is off.

**Why this priority**: the error is false and the choice is lost; the user can't set a background while high
contrast is on at all.

**Independent Test**: turn high contrast on, choose a picture, check the saved background and the message; turn
contrast off and check the picture shows.

**Acceptance Scenarios**:

1. **Given** high contrast on, **When** the user chooses a picture that can be shown, **Then** no message appears,
   it is saved as the fence's background and the fence still shows no picture.
2. **Given** that fence, **When** high contrast goes off, **Then** the picture shows.
3. **Given** high contrast on, **When** the user chooses a file that isn't a picture (a broken image), **Then** it
   is refused with `That file couldn't be used as a background.` and nothing is saved, as without high contrast.

### Edge Cases

- A video is taken as it is (it is played once it shows), as without high contrast.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: Under high contrast, choosing a background MUST save a file that can be shown, show no picture while
  contrast is on, and show it once contrast is off (→ STYLE-080).
- **FR-002**: Only a file that can't be shown MUST be refused, with or without high contrast (→ STYLE-080,
  STYLE-050 unchanged).

## Living Spec Changes *(mandatory)*

| Requirement | Area file | Change | Text in docs/specs |
|-------------|-----------|--------|--------------------|
| STYLE-080 | docs/specs/style.md | new | Under a Windows high-contrast theme a fence shows no background picture or video, yet choosing one still works: a file that can be shown is saved as `BackgroundMedia` without a message and shows once contrast is off; only a file that can't be shown (a picture that doesn't decode, a file that is gone) is refused, as in STYLE-050. |

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: The same file is accepted or refused the same way with high contrast on or off.

## Assumptions

- The "Background picture or video" section of style.md is full (STYLE-050 to STYLE-059), so STYLE-080 starts a new
  section, "Background under high contrast", at the next free multiple of ten (decided and recorded, 2026-12-04).
