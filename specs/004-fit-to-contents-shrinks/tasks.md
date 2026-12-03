---

description: "Tasks for 004-fit-to-contents-shrinks (recorded after the fact; commit 6619fb9)"
---

# Tasks: Fit to contents shrinks a fence, not only grows it

**Input**: Design documents from `/specs/004-fit-to-contents-shrinks/`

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

- [x] T001 Change FENCE-070 and FENCE-072 in docs/specs/fences.md exactly as the Living Spec Changes table says

**Checkpoint**: `pwsh tools/spec-check.ps1 -Report` shows no new untested IDs (both were already tested)

---

## Phase 2: User Story 1 - Fit to contents makes a roomy fence shorter (Priority: P1) MVP

**Goal**: Fit to contents shrinks a fence with room to spare; fitting twice changes nothing.

**Independent Test**: `Fit_to_contents_shrinks_a_fence_with_room_to_spare_and_fitting_twice_changes_nothing`.

### Tests for User Story 1 (write first, see them fail)

- [x] T002 [US1] UI test `Fit_to_contents_shrinks_a_fence_with_room_to_spare_and_fitting_twice_changes_nothing` naming FENCE-070 at its assertions in tests/Pickets.UiTests/Specs/FenceSpecUiTests.cs (a real window: the bug is in WPF layout); the same edit re-indents the `FenceSpecUiTests` class inside its namespace block (whitespace only)
- [x] T003 [US1] Run the new test and record that it fails for the right reason

### Implementation for User Story 1

- [x] T004 [US1] Measure the tiles with `DesiredSize.Height` instead of `ActualHeight` in `FittedHeight` in Pickets/FenceWindow.xaml.cs
- [x] T005 [US1] Run the story's tests: they pass

**Checkpoint**: User Story 1 works and its tests pass

---

## Phase 3: User Story 2 - Keep fitted to contents shrinks too (Priority: P2)

**Goal**: Keep fitted to contents shrinks the fence when its tiles need fewer rows.

**Independent Test**: `Keep_fitted_shrinks_when_the_tiles_need_less_room`.

### Tests for User Story 2 (write first, see them fail)

- [x] T006 [US2] UI test `Keep_fitted_shrinks_when_the_tiles_need_less_room` naming FENCE-072 at its assertions in tests/Pickets.UiTests/Specs/FenceSpecUiTests.cs
- [x] T007 [US2] Run the new test: it passes with T004's fix and fails with it undone (Keep fitted shares `FittedHeight`)

**Checkpoint**: User Story 2 works and its tests pass

---

## Phase 4: Validate

**Purpose**: The constitution's quality gates

- [x] T008 `pwsh tools/spec-check.ps1` passes (strict: 0 untested, 0 problems)
- [x] T009 `dotnet test tests/Pickets.Tests -c Release` passes
- [x] T010 `dotnet test tests/Pickets.UiTests -c Release` passes (fence windows changed)
- [x] T011 Mutation check: undo the fix once and see the new tests fail
- [x] T012 Record the change after the fact in specs/004-fit-to-contents-shrinks/ (spec, checklist, plan, tasks)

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
- Both stories were done in one commit, 6619fb9, before Spec Kit was adopted, so `/speckit-analyze` and
  `/speckit-converge` did not exist for it; T012 is the after-the-fact record.
