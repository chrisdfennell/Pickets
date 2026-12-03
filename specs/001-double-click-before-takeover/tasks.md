---

description: "Tasks for 001-double-click-before-takeover (recorded after the fact; commit 58ad0a7)"
---

# Tasks: Desktop double-click leaves Windows' icons alone before the takeover

**Input**: Design documents from `/specs/001-double-click-before-takeover/`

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

- [x] T001 Change DESK-091 and add DESK-095 in docs/specs/desktop.md exactly as the Living Spec Changes table says
- [x] T002 [P] Reword the "Desktop icons missing after a crash" line in README.md: exiting brings back the icons Pickets hid

**Checkpoint**: `pwsh tools/spec-check.ps1 -Report` lists DESK-095 as untested (nothing else changed)

---

## Phase 2: User Story 1 - A fresh install never hides my desktop icons (Priority: P1) MVP

**Goal**: Before the takeover a desktop double-click never hides or shows Windows' icons.

**Independent Test**: The unit test below, plus by hand: on a fresh start double-click empty desktop, the icons stay.

### Tests for User Story 1 (write first, see them fail)

- [x] T003 [US1] Unit test `Before_the_takeover_a_double_click_never_touches_the_desktop_icons` naming DESK-095 and DESK-091 at its assertions in tests/Pickets.Tests/Specs/DesktopSpecTests.cs
- [x] T004 [US1] Run the new test and record that it fails for the right reason

### Implementation for User Story 1

- [x] T005 [US1] Add `DoubleClickTogglesIcons` and `WatchDoubleClicks` in Pickets/Services/DesktopTakeover.cs
- [x] T006 [US1] Use them in `ApplyDoubleClickSetting` and `OnDesktopDoubleClick`, and call `ApplyDoubleClickSetting` after the takeover (`TakeOverIfNeeded`) and after Delete all fences (`DeleteAllFences_Click`) in Pickets/MainWindow.xaml.cs
- [x] T007 [US1] Run the story's tests: they pass

**Checkpoint**: User Story 1 works and its tests pass

---

## Phase 3: Validate

**Purpose**: The constitution's quality gates

- [x] T008 `pwsh tools/spec-check.ps1` passes (strict: 0 untested, 0 problems)
- [x] T009 `dotnet test tests/Pickets.Tests -c Release` passes
- [x] T010 `dotnet test tests/Pickets.UiTests -c Release` passes (the desktop changed)
- [x] T011 Mutation check: undo the fix once and see the new tests fail
- [x] T012 Record the change after the fact in specs/001-double-click-before-takeover/ (spec, checklist, plan, tasks)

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
- Done in one commit, 58ad0a7, before Spec Kit was adopted, so `/speckit-analyze` and `/speckit-converge` did not
  exist for it; T012 is the after-the-fact record.
