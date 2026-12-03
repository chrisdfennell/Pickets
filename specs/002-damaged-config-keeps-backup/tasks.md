---

description: "Tasks for 002-damaged-config-keeps-backup (recorded after the fact; commit 9d1a5dc)"
---

# Tasks: A damaged settings file never costs the last good backup

**Input**: Design documents from `/specs/002-damaged-config-keeps-backup/`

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

- [x] T001 Change CFG-011 and add CFG-014 in docs/specs/config.md exactly as the Living Spec Changes table says

**Checkpoint**: `pwsh tools/spec-check.ps1 -Report` lists CFG-014 as untested (nothing else changed)

---

## Phase 2: User Story 1 - The backup survives a damaged file that can't be set aside (Priority: P1) MVP

**Goal**: The first save after a failed rename leaves config.json.bak alone.

**Independent Test**: `A_damaged_config_that_stayed_in_place_never_becomes_the_backup` in a temp folder.

### Tests for User Story 1 (write first, see them fail)

- [x] T002 [US1] Unit test `A_damaged_config_that_stayed_in_place_never_becomes_the_backup` naming CFG-014 at its assertions in tests/Pickets.Tests/Specs/ConfigSpecTests.cs
- [x] T003 [US1] Run the new test and record that it fails for the right reason

### Implementation for User Story 1

- [x] T004 [US1] Add `_skipBackupOnce`, set it in `LoadConfig` when the rename fails, and have `SaveConfig` skip the backup once and then clear it, in Pickets/MainWindow.xaml.cs
- [x] T005 [US1] Run the story's tests: they pass

**Checkpoint**: User Story 1 works and its tests pass

---

## Phase 3: User Story 2 - Every damaged copy gets its own name (Priority: P2)

**Goal**: A second damaged copy in the same second gets `-2`, then `-3`.

**Independent Test**: `A_damaged_copy_never_overwrites_an_earlier_one` in a temp folder.

### Tests for User Story 2 (write first, see them fail)

- [x] T006 [US2] Unit test `A_damaged_copy_never_overwrites_an_earlier_one` naming CFG-011 at its assertions in tests/Pickets.Tests/Specs/ConfigSpecTests.cs
- [x] T007 [US2] Run the new test and record that it fails for the right reason

### Implementation for User Story 2

- [x] T008 [US2] Add `FreeDamagedPath(dir, now)` and use it in `LoadConfig` in Pickets/MainWindow.xaml.cs
- [x] T009 [US2] Run the story's tests: they pass

**Checkpoint**: User Story 2 works and its tests pass

---

## Phase 4: Validate

**Purpose**: The constitution's quality gates

- [x] T010 `pwsh tools/spec-check.ps1` passes (strict: 0 untested, 0 problems)
- [x] T011 `dotnet test tests/Pickets.Tests -c Release` passes
- [x] T012 `dotnet test tests/Pickets.UiTests -c Release` passes (start-up changed: `LoadConfig`)
- [x] T013 Mutation check: undo the fix once and see the new tests fail
- [x] T014 Record the change after the fact in specs/002-damaged-config-keeps-backup/ (spec, checklist, plan, tasks)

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
- Both stories were done in one commit, 9d1a5dc, before Spec Kit was adopted, so `/speckit-analyze` and
  `/speckit-converge` did not exist for it; T014 is the after-the-fact record.
