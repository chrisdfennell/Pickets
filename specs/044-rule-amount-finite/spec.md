# Feature Specification: An endless rule number can't stop the settings from being saved

**Feature Branch**: `044-rule-amount-finite`

**Created**: 2026-12-04

**Status**: Implemented

**Input**: User description: "An infinite rule number stops config.json from being saved for the rest of the session: the rules dialog accepts `1e400`, `Infinity` and `∞` as a number of days or MB, and every later save fails because JSON can't hold infinity"

## User Scenarios & Testing *(mandatory)*

### User Story 1 - The rules dialog refuses a number that is too large (Priority: P1)

A user types `1e400` (or `∞`, or `99999999`) as the number of a "Not changed in (days)…" or "Larger than (MB)…"
rule and saves. Today the dialog accepts it; `1e400` and `∞` become infinity, which can't be written to
`config.json`, so that save and every later one fails quietly: fence moves, settings and the save on quit are lost.
After this change the dialog says the number is too large and stays open, as it does for any other problem.

**Why this priority**: one typo silently loses every change made for the rest of the session.

**Independent Test**: ask the dialog's number check about `1e400`, `∞`, `36501`, `36500` and `30`.

**Acceptance Scenarios**:

1. **Given** a "Not changed in (days)…" rule with `1e400`, **When** Save is pressed, **Then** the warning
   "Rule N needs a number of days up to 36500." shows and nothing is saved.
2. **Given** a "Larger than (MB)…" rule with the region's infinity sign (`∞`), **When** Save is pressed, **Then** the
   warning "Rule N needs a size in MB up to 36500." shows and nothing is saved.
3. **Given** `36500`, **When** Save is pressed, **Then** the rule is saved with 36500 (the limit itself is allowed).

---

### User Story 2 - A number that JSON can't hold never stops saving (Priority: P2)

A number that isn't finite is already in memory (from an older Pickets' rules dialog in the same session, or any
other way). Today every save throws and nothing is written again. After this change such a number is saved as 0
and the rest of the settings are saved as usual.

**Why this priority**: a safety net: whatever puts such a number in memory, the user's fences are still saved.

**Independent Test**: save a config whose rule number is infinity and whose window position is NaN.

**Acceptance Scenarios**:

1. **Given** a rule whose number is infinity, **When** the settings are saved, **Then** config.json is written and
   the rule's `Amount` is 0.
2. **Given** a saved window position that is NaN, **When** the settings are saved, **Then** it is written as 0.

### Edge Cases

- `NaN` typed in the dialog isn't a number above 0: the usual "needs a number of days, like 30." (ORG-033).
- 36500 matches the limit an imported layout already uses for rule numbers (LAYOUT-028).
- A rule number of 0 matches nothing (ORG-008), the same as infinity did (ORG-006), so saving infinity as 0 changes
  no sorting.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: The rules dialog MUST refuse a "Not changed in" or "Larger than" number above 36500, infinity
  included, with its own warning (→ ORG-037).
- **FR-002**: Saving config.json MUST NOT fail because a number isn't finite; such a number MUST be saved as 0
  (→ CFG-006).

## Living Spec Changes *(mandatory)*

| Requirement | Area file | Change | Text in docs/specs |
|-------------|-----------|--------|--------------------|
| ORG-037 | docs/specs/organize.md | added | A "Not changed in (days)…" or "Larger than (MB)…" number above 36500, infinity included (`1e400`, `∞`), is refused with "Rule N needs a number of days up to 36500." or "Rule N needs a size in MB up to 36500."; 36500 itself is allowed (the same limit as LAYOUT-028). |
| CFG-006 | docs/specs/config.md | added | A number that JSON can't hold (infinity or NaN) is saved in config.json as 0, so it never stops the settings from being saved; for a rule's number, 0 matches nothing (ORG-008), as infinity did. |

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: No number typed in the rules dialog can make a later save of config.json fail.
- **SC-002**: A config holding infinity or NaN anywhere is saved 100% of the time.

## Assumptions

- Decided (reversible, recorded here): the limit is 36500 for both days and MB, the limit LAYOUT-028 already applies
  to imported rule numbers, so a rule never changes on its way through an export and import.
- Decided (reversible, recorded here): rather than refusing to save, config.json writes a number that isn't finite as
  0. Only the save changes; reading config.json is as before (JSON never holds infinity).
