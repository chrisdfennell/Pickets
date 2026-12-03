# Feature Specification: Layout details say "1 fence", not "1 fences"

**Feature Branch**: `fix/spec-bugs` (feature folder `specs/006-layout-fence-count-wording/`)

**Created**: 2026-12-03

**Status**: Implemented (recorded after the fact; see commit a1217dc)

**Input**: User description: "Layout details say \"1 fence\", not \"1 fences\"" (commit a1217dc)

## User Scenarios & Testing *(mandatory)*

### User Story 1 - The layouts list counts fences in plain English (Priority: P1)

In Settings → Layouts each saved layout shows its details, ending in the number of fences. A layout with one fence
said "1 fences". After the fix it says "1 fence"; every other number keeps "fences".

**Why this priority**: It is the only story: a wording mistake people see every time they open the list.

**Independent Test**: Ask for the fence count text of 1, 2 and 0: "1 fence", "2 fences", "0 fences".

**Acceptance Scenarios**:

1. **Given** a saved layout with one fence, **When** the user opens Settings → Layouts, **Then** its details end in
   "1 fence".
2. **Given** a saved layout with two fences, **When** the user opens the list, **Then** its details end in
   "2 fences".

### Edge Cases

- A layout with no fences says "0 fences".
- Automatic layouts keep their "Saved automatically · " prefix and the date format (unchanged).

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: A layout's details MUST end in "1 fence" for one fence and "<n> fences" for any other number
  (→ LAYOUT-004).

## Living Spec Changes *(mandatory)*

| Requirement | Area file | Change | Text in docs/specs |
|-------------|-----------|--------|--------------------|
| LAYOUT-004 | docs/specs/layouts.md | changed | The Layouts list shows the saved layouts newest first, each with its name and the details "Saved automatically · " (automatic ones only), the date as "MMM d, yyyy h:mm tt" and "1 fence" or "<n> fences". |

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: 0 layouts in the list read "1 fences".
- **SC-002**: Layouts with 0 or 2 and more fences read exactly as before.

## Assumptions

- Only the fence count's wording changes; the order of the list, the name and the date are unchanged.
