---

description: "Tasks for 003-age-rule-limits (recorded after the fact; commit 9a1e55a)"
---

# Tasks: Age rules with a huge number or a vanished item

**Input**: Design documents from `/specs/003-age-rule-limits/`

**Prerequisites**: plan.md (required), spec.md (required, with its Living Spec Changes table)

**Tests**: MANDATORY. Pickets constitution, principle III: the living spec changes first, then a test that names
each requirement ID and is seen failing, then the code.

**Organization**: Tasks are grouped by user story so each story can be built and checked on its own.

## Format: `[ID] [P?] [Story] Description`

- **[P]**: Can run in parallel (different files, no dependencies)
- **[Story]**: Which user story this task belongs to (e.g., US1, US2, US3)
- Include exact file paths in descriptions

## Path Conventions

- App: `Pickets/` (WPF: `FenceWindow*`, `MainWindow*`, `Services/`, `Models/`, `Controls/`, `Dialogs/`, `Themes/`)
- Living spec: `docs/specs/<area>.md` (the map from source to area is in CLAUDE.md)
- Unit tests: `tests/Pickets.Tests/` (`Specs/<Area>SpecTests.cs` for new ones)
- UI tests (only when a real window is needed): `tests/Pickets.UiTests/` (`Specs/<Area>SpecUiTests.cs`)
- Installer: `Pickets.Installer/`; CI: `.github/workflows/build.yml`

## Phase 1: Living spec

**Purpose**: Write the requirements from the spec's Living Spec Changes table into `docs/specs/` before any code.

- [x] T001 Change ORG-006 in docs/specs/organize.md exactly as the Living Spec Changes table says

**Checkpoint**: `pwsh tools/spec-check.ps1 -Report` shows no new untested IDs (ORG-006 was already tested)

---

## Phase 2: User Story 1 - A huge number of days doesn't break the other rules (Priority: P1) MVP

**Goal**: An age rule reaching back before the year 1 matches nothing and the next rule runs.

**Independent Test**: `A_huge_number_of_days_matches_nothing_and_the_next_rule_still_runs`.

### Tests for User Story 1 (write first, see them fail)

- [x] T002 [US1] Unit test `A_huge_number_of_days_matches_nothing_and_the_next_rule_still_runs` (3,000,000, infinity, the largest double) naming ORG-006 at its assertion in tests/Pickets.Tests/RulesTests.cs
- [x] T003 [US1] Run the new test and record that it fails for the right reason

### Implementation for User Story 1

- [x] T004 [US1] Add `AgeCutoff(now, days)` and use it for "Not changed in" rules in Pickets/Services/DesktopRules.cs
- [x] T005 [US1] Run the story's tests: they pass

**Checkpoint**: User Story 1 works and its tests pass

---

## Phase 3: User Story 2 - An item that is gone is never "old" (Priority: P2)

**Goal**: A path that no longer exists never matches an age rule.

**Independent Test**: `An_item_that_is_gone_is_never_old`.

### Tests for User Story 2 (write first, see them fail)

- [x] T006 [US2] Unit test `An_item_that_is_gone_is_never_old` naming ORG-006 at its assertion in tests/Pickets.Tests/RulesTests.cs
- [x] T007 [US2] Run the new test and record that it fails for the right reason

### Implementation for User Story 2

- [x] T008 [US2] Make `LastWrite` return "never old" for a file or folder that doesn't exist in Pickets/Services/DesktopRules.cs
- [x] T009 [US2] Run the story's tests: they pass

**Checkpoint**: User Story 2 works and its tests pass

---

## Phase 4: Validate

**Purpose**: The constitution's quality gates

- [x] T010 `pwsh tools/spec-check.ps1` passes (strict: 0 untested, 0 problems)
- [x] T011 `dotnet test tests/Pickets.Tests -c Release` passes
- [x] T012 Mutation check: undo the fix once and see the new tests fail
- [x] T013 Record the change after the fact in specs/003-age-rule-limits/ (spec, checklist, plan, tasks)

---

## Dependencies & Execution Order

- **Living spec (Phase 1)**: first; nothing else starts before it
- **User stories (Phase 2+)**: after Phase 1; inside each story the tests come first and must fail before the code
- **Validate (last)**: after every story is done

## Notes

- [P] tasks = different files, no dependencies
- A test cites an ID only at an assertion that fails without the behavior
- Commit after each story; the commit message names the requirement IDs
- American English in everything people read
- No UI tests: no window, start-up or desktop code changed.
- Both stories were done in one commit, 9a1e55a, before Spec Kit was adopted, so `/speckit-analyze` and
  `/speckit-converge` did not exist for it; T013 is the after-the-fact record.
