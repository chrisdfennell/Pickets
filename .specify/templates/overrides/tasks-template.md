---

description: "Task list template for a Pickets change"
---

# Tasks: [FEATURE NAME]

**Input**: Design documents from `/specs/[###-feature-name]/`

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

<!--
  ============================================================================
  IMPORTANT: The tasks below are SAMPLES. /speckit-tasks MUST replace them with
  the real tasks from spec.md and plan.md, keeping the phase order:
  living spec -> failing tests -> implementation -> validate.
  ============================================================================
-->

## Phase 1: Living spec

**Purpose**: Write the requirements from the spec's Living Spec Changes table into `docs/specs/` before any code.

- [ ] T001 Add/change/retire [PREFIX-NNN] in docs/specs/[area].md exactly as the Living Spec Changes table says
- [ ] T002 [P] Update README.md where it states the changed behavior or number

**Checkpoint**: `pwsh tools/spec-check.ps1 -Report` lists the new IDs as untested (nothing else changed)

---

## Phase 2: User Story 1 - [Title] (Priority: P1) 🎯 MVP

**Goal**: [Brief description of what this story delivers]

**Independent Test**: [How to verify this story works on its own]

### Tests for User Story 1 (write first, see them fail) ⚠️

- [ ] T003 [P] [US1] Unit test naming [PREFIX-NNN] at its assertion in tests/Pickets.Tests/Specs/[Area]SpecTests.cs
- [ ] T004 [P] [US1] UI test naming [PREFIX-NNN] in tests/Pickets.UiTests/Specs/[Area]SpecUiTests.cs (only if a real window is needed)
- [ ] T005 [US1] Run the new tests and record that they fail for the right reason

### Implementation for User Story 1

- [ ] T006 [US1] [Change] in Pickets/[path]/[file].cs
- [ ] T007 [US1] Run the story's tests: they pass

**Checkpoint**: User Story 1 works and its tests pass

---

[Add more user story phases as needed, following the same pattern]

---

## Phase N: Validate

**Purpose**: The constitution's quality gates

- [ ] TXXX `pwsh tools/spec-check.ps1` passes (strict: 0 untested, 0 problems)
- [ ] TXXX `dotnet test tests/Pickets.Tests -c Release` passes
- [ ] TXXX `dotnet test tests/Pickets.UiTests -c Release` passes (when windows, start-up or the desktop changed)
- [ ] TXXX Mutation check: undo the fix once and see the new tests fail
- [ ] TXXX `/speckit-converge` reports "Converged"

---

## Dependencies & Execution Order

- **Living spec (Phase 1)**: first; nothing else starts before it
- **User stories (Phase 2+)**: after Phase 1; inside each story the tests come first and must fail before the code
- **Validate (last)**: after every story is done

## Notes

- [P] tasks = different files, no dependencies
- A test cites an ID only at an assertion that fails without the behavior
- Commit after each story; the commit message names the requirement IDs
- American English in source text and documentation. Bundled UI translations keep US English as the fallback.
