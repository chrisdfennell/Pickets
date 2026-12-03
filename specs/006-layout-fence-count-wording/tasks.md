---

description: "Tasks for 006-layout-fence-count-wording (recorded after the fact; commit a1217dc)"
---

# Tasks: Layout details say "1 fence", not "1 fences"

**Input**: Design documents from `/specs/006-layout-fence-count-wording/`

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

- [x] T001 Change LAYOUT-004 in docs/specs/layouts.md exactly as the Living Spec Changes table says

**Checkpoint**: `pwsh tools/spec-check.ps1 -Report` shows no new untested IDs (LAYOUT-004 was already tested)

---

## Phase 2: User Story 1 - The layouts list counts fences in plain English (Priority: P1) MVP

**Goal**: One fence reads "1 fence"; any other number "<n> fences".

**Independent Test**: `The_layout_details_count_fences_in_plain_english` for 1, 2 and 0.

### Tests for User Story 1 (write first, see them fail)

- [x] T002 [P] [US1] Unit test `The_layout_details_count_fences_in_plain_english` naming LAYOUT-004 above its `Assert.Equal` in tests/Pickets.Tests/Specs/LayoutSpecTests.cs
- [x] T003 [P] [US1] Change the expected details of the one-fence automatic layout to "... · 1 fence" in tests/Pickets.UiTests/Specs/LayoutSpecUiTests.cs
- [x] T004 [US1] Run the new tests and record that they fail for the right reason

### Implementation for User Story 1

- [x] T005 [US1] Add `FenceCount(n)` in Pickets/Services/LayoutSnapshots.cs
- [x] T006 [US1] Use it for the details in `RefreshLayouts` in Pickets/MainWindow.Hub.cs
- [x] T007 [US1] Run the story's tests: they pass

**Checkpoint**: User Story 1 works and its tests pass

---

## Phase 3: Validate

**Purpose**: The constitution's quality gates

- [x] T008 `pwsh tools/spec-check.ps1` passes (strict: 0 untested, 0 problems)
- [x] T009 `dotnet test tests/Pickets.Tests -c Release` passes
- [x] T010 `dotnet test tests/Pickets.UiTests -c Release` passes (the Settings window's text changed)
- [x] T011 Mutation check: undo the fix once and see the new tests fail
- [x] T012 Record the change after the fact in specs/006-layout-fence-count-wording/ (spec, checklist, plan, tasks)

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
- Done in one commit, a1217dc, before Spec Kit was adopted, so `/speckit-analyze` and `/speckit-converge` did not
  exist for it; T012 is the after-the-fact record.
