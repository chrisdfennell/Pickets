---

description: "Task list for the Spec Kit gates in CI"
---

# Tasks: Spec Kit gates in CI

**Input**: Design documents from `/specs/008-spec-kit-gates/`

**Prerequisites**: plan.md, spec.md (Living Spec Changes: REL-050, REL-051, REL-052 new)

**Tests**: MANDATORY (constitution III).

## Format: `[ID] [P?] [Story] Description`

## Phase 1: Living spec

- [x] T001 Add the section "Spec-driven gates" with REL-050, REL-051, REL-052 to docs/specs/release.md, word for word

**Checkpoint**: `pwsh tools/spec-check.ps1 -Report` lists REL-050..052 as untested

---

## Phase 2: User Story 2 - Feature folders are complete (Priority: P1)

### Tests (write first, see them fail) ⚠️

- [x] T002 [US2] tests/Pickets.Tests/Specs/SpecKitSpecTests.cs: the folder check as a pure function over a folder
  path, with tests on temp folders (missing file, no table, unknown ID, implemented with an open task, clarification
  left after planning, bad folder name, retired ID counts) naming REL-051
- [x] T003 [US2] A test that runs the folder check over every real folder under specs/ (REL-051)
- [x] T004 [US2] Run them: the temp-folder tests fail until the check exists

### Implementation

- [x] T005 [US2] Write the folder check in the test file (test-only code; the app doesn't change)
- [x] T006 [US2] Run: all pass, including every real feature folder

---

## Phase 3: User Story 1 - A change without its feature folder can't merge (Priority: P1)

### Tests (write first, see them fail) ⚠️

- [x] T007 [US1] Tests in SpecKitSpecTests.cs that read .github/workflows/build.yml: the spec-check step (REL-050) and
  the pull request feature-folder step (REL-052: runs on pull_request, checks Pickets/ and Pickets.Installer/,
  looks for specs/NNN-name/, prints the message, exits 1), and checkout fetch-depth 2
- [x] T008 [US1] Run them: the REL-052 test fails

### Implementation

- [x] T009 [US1] Add `fetch-depth: 2` to the checkout and the "Spec Kit feature folder" step to build.yml
- [x] T010 [US1] Run: they pass

---

## Phase 4: Validate

- [x] T011 `pwsh tools/spec-check.ps1` passes (strict)
- [x] T012 `dotnet test tests/Pickets.Tests -c Release` passes
- [x] T013 Mutation check: break a real folder (untick nothing, remove plan.md) and break the step; tests fail
- [x] T014 Run the step's bash locally against a fake diff (with and without a feature folder) to see it pass and fail
- [x] T015 Converge: spec, plan, tasks and code agree

## Dependencies & Execution Order

- T001 first; then US2 (T002–T006), then US1 (T007–T010); validate last.

## Converge

- Converged on 2026-12-03. Two findings fixed on the way: the clarification check first flagged a marker quoted in a code span (REL-051 now says code spans do not count, with a test), and the unknown-ID fixture used a real prefix, which the spec check read as a typo.
