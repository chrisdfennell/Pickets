# Feature Specification: Fit to contents shrinks a fence, not only grows it

**Feature Branch**: `fix/spec-bugs` (feature folder `specs/004-fit-to-contents-shrinks/`)

**Created**: 2026-12-03

**Status**: Implemented (recorded after the fact; see commit 6619fb9)

**Input**: User description: "Fit to contents and Keep fitted shrink a fence with room to spare, not only grow it" (commit 6619fb9)

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Fit to contents makes a roomy fence shorter (Priority: P1)

A fence is much taller than its few tiles need. The user picks Fit to contents in the fence menu and nothing
happened: the fence could only ever grow, because the tiles' area was measured at the height the fence had stretched
it to. After the fix the fence becomes just tall enough for its tiles, and picking Fit to contents again changes
nothing.

**Why this priority**: Fit to contents is the menu item's whole promise; half of the cases did nothing.

**Independent Test**: A 600 px tall fence with 6 tiles: Fit to contents makes it shorter with no scrollbar; a second
Fit to contents keeps the height.

**Acceptance Scenarios**:

1. **Given** a fence with room to spare below its tiles, **When** the user picks Fit to contents, **Then** it gets
   shorter, just tall enough to show every tile without a scrollbar.
2. **Given** a fence that was just fitted, **When** the user picks Fit to contents again, **Then** its height
   doesn't change.
3. **Given** a fence whose tiles don't all fit, **When** the user picks Fit to contents, **Then** it grows to show
   them all, as before.

---

### User Story 2 - Keep fitted to contents shrinks too (Priority: P2)

A fence with Keep fitted to contents on gets wider, so its tiles need fewer rows (or items leave it). It used to keep
its old height with empty space below; now it shrinks to fit.

**Why this priority**: The same bug seen through the automatic refit; it follows once story 1 is fixed.

**Independent Test**: A fence with Keep fitted on and 12 tiles; make it twice as wide: it gets shorter and still has
no scrollbar.

**Acceptance Scenarios**:

1. **Given** Keep fitted to contents on, **When** the fence is made wider and its tiles need fewer rows, **Then** it
   gets shorter and still shows every tile without a scrollbar.

### Edge Cases

- Never under 120 px and never past the bottom of the fence's monitor's work area (unchanged).
- A rolled-up fence opens first; an empty fence keeps its size on Fit to contents and becomes 120 px with Keep fitted
  on (unchanged).
- System monitor fences are measured the same way, so they shrink too.
- No refit while the fence is rolled up or being moved or resized (unchanged).

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: Fit to contents MUST make a fence just tall enough to show all its tiles without a scrollbar: taller
  when they don't fit, shorter when it has room to spare (→ FENCE-070).
- **FR-002**: Fit to contents on a fitted fence MUST change nothing (→ FENCE-070).
- **FR-003**: Keep fitted to contents MUST grow and shrink the fence to fit its tiles on every refit (→ FENCE-072).

## Living Spec Changes *(mandatory)*

| Requirement | Area file | Change | Text in docs/specs |
|-------------|-----------|--------|--------------------|
| FENCE-070 | docs/specs/fences.md | changed | Fit to contents (fence menu) makes a fence just tall enough to show all its tiles without a scrollbar: taller when they don't fit, shorter when it has room to spare, and unchanged when it is fitted already (fitting twice changes nothing). At least 120 px and never past the bottom of its monitor's work area. A rolled-up fence opens first; an empty fence keeps its size. |
| FENCE-072 | docs/specs/fences.md | changed | Keep fitted to contents (fence menu, ticked while on, saved as `AutoHeight`) refits the height whenever items come or go, the icon size, view, tabs or width change, or a move or resize ends: the fence grows and shrinks to fit its tiles (FENCE-070), and a fence without items becomes 120 px tall. Never while the fence is rolled up or being moved or resized. |

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: After Fit to contents, the space left below the last row of tiles is under 8 px, whether the fence was
  too short or too tall before (unless the 120 px minimum or the bottom of the work area sets the height).
- **SC-002**: A second Fit to contents in a row changes the height by 0 px.
- **SC-003**: With Keep fitted on, a fence that needs fewer rows gets shorter after the change, with no scrollbar.

## Assumptions

- The width rule (FENCE-071) and the 120 px minimum are unchanged.
- "Room to spare" means space below the last row of tiles; space at the side is FENCE-071's business.
