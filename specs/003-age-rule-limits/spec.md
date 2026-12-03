# Feature Specification: Age rules with a huge number or a vanished item

**Feature Branch**: `fix/spec-bugs` (feature folder `specs/003-age-rule-limits/`)

**Created**: 2026-12-03

**Status**: Implemented (recorded after the fact; see commit 9a1e55a)

**Input**: User description: "Age rules: a huge number of days matches nothing instead of breaking routing; a vanished item is never old" (commit 9a1e55a)

## User Scenarios & Testing *(mandatory)*

### User Story 1 - A huge number of days doesn't break the other rules (Priority: P1)

Someone writes a "Not changed in (days)…" rule with a very large number (3,000,000 or 1e308), which the rules
dialog accepts. Reaching back that far is before the year 1, so working out the cutoff failed with an error:
a new desktop item was then placed in no fence at all, and the rules below it were never checked. After the fix such
a rule simply matches nothing and the next rules run as usual.

**Why this priority**: One odd rule silently stopped every new desktop item from being sorted.

**Independent Test**: Rules "Not changed in 3,000,000 days → Ancient" then "Any → Everything"; a file changed 45 days
ago goes to Everything.

**Acceptance Scenarios**:

1. **Given** a "Not changed in" rule of 3,000,000 days above an "Any" rule, **When** an item is sorted, **Then** the
   age rule doesn't match and the item goes to the "Any" rule's fence.
2. **Given** the same with infinity or the largest possible number as the rule's number, **When** an item is
   sorted, **Then** the result is the same.

---

### User Story 2 - An item that is gone is never "old" (Priority: P2)

An item is deleted or renamed just before the rules look at it. Windows reports a last change in the year 1601 for a
path that no longer exists, so a "Not changed in 30 days" rule matched it as very old. After the fix an item that
no longer exists never matches an age rule.

**Why this priority**: A wrong match for an item that's gone does little harm, but it is wrong and easy to rule out.

**Independent Test**: A "Not changed in 30 days" rule and a path that doesn't exist: no fence is picked.

**Acceptance Scenarios**:

1. **Given** a "Not changed in 30 days → Archive" rule, **When** the rules are checked for a path that no longer
   exists, **Then** no rule matches.

### Edge Cases

- A number of days that reaches back exactly to the year 1 or further matches nothing.
- An item whose last change can't be read never matches (unchanged).
- 0 and negative numbers match nothing (ORG-008, unchanged).
- Part days and the "exactly that long ago doesn't match" boundary are unchanged.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: A "Not changed in" rule whose number of days reaches back before the year 1 MUST match nothing (→ ORG-006).
- **FR-002**: Such a rule MUST NOT stop the rules after it from being checked (→ ORG-006).
- **FR-003**: An item that no longer exists or can't be read MUST NOT match a "Not changed in" rule (→ ORG-006).

### Key Entities

- **Age rule**: a "Not changed in (days)…" rule: a number of days (part days allowed) and a target fence.

## Living Spec Changes *(mandatory)*

| Requirement | Area file | Change | Text in docs/specs |
|-------------|-----------|--------|--------------------|
| ORG-006 | docs/specs/organize.md | changed | "Not changed in (days)…" matches files and folders whose last change (last write time) is more than the rule's number of days ago; part days count (1.5 days), and an item changed exactly that long ago or later doesn't match. A number of days reaching back before the year 1 matches nothing (and never stops the other rules from being checked), and an item that no longer exists or can't be read never matches. |

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: With any positive number of days in an age rule, 100% of new desktop items still reach a fence through
  the remaining rules or the Desktop fence.
- **SC-002**: 0 items that no longer exist are matched by an age rule.

## Assumptions

- Nobody needs a rule reaching back before the year 1, so "matches nothing" is the right answer for it rather than a
  message in the rules dialog.
- The dialog keeps accepting any positive number; the limit is handled where rules are checked.
