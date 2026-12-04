# Feature Specification: A profile can be renamed to its own name in another letter case

**Feature Branch**: `049-profile-rename-case`

**Created**: 2026-12-04

**Status**: Implemented

**Input**: User description: "Renaming the profile \"work\" to \"Work\" says \"There's already a profile called “Work”.\": the duplicate check counts the profile being renamed"

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Fixing a profile name's letter case (Priority: P1)

A user named a profile "work" and wants it to read "Work". Today Rename answers that a profile called "Work"
already exists, because names are compared ignoring case and the profile being renamed is compared with itself.
After this change only the other profiles count, as PROF-014 says.

**Why this priority**: the user can't fix a typo in a profile's name without deleting the profile.

**Independent Test**: check a name against a list of profiles, leaving out the one being renamed.

**Acceptance Scenarios**:

1. **Given** profiles "work" and "Home", **When** "work" is renamed to "Work", **Then** it is renamed.
2. **Given** the same profiles, **When** "work" is renamed to "HOME", **Then** Pickets says "There's already a profile
   called “HOME”." and renames nothing (unchanged).
3. **Given** profiles "Main" and "Work", **When** a new profile is named "main", **Then** Pickets says it exists
   (unchanged: a new profile has no own name).

### Edge Cases

- Renaming to exactly the same name renames it to that name (nothing visible changes).

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: The duplicate-name check of a rename MUST leave out the profile being renamed (→ PROF-014).

## Living Spec Changes *(mandatory)*

| Requirement | Area file | Change | Text in docs/specs |
|-------------|-----------|--------|--------------------|
| PROF-014 | docs/specs/profiles.md | changed | Names are trimmed; an empty name is ignored. A name another profile already has (ignoring case) shows "There's already a profile called “<name>”." and adds or renames nothing; the profile being renamed doesn't count, so it can take its own name in another letter case ("work" to "Work"). |

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: Renaming a profile to its own name in any letter case succeeds 100% of the time.

## Assumptions

- The message and its wording are unchanged.
