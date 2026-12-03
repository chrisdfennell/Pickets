# Feature Specification: Spec Kit gates in CI

**Feature Branch**: `008-spec-kit-gates`

**Created**: 2026-12-03

**Status**: Implemented

**Input**: User description: "CI must enforce the Spec Kit flow: complete feature folders, and every pull request that changes the app has one"

## User Scenarios & Testing *(mandatory)*

### User Story 1 - A change without its feature folder can't merge (Priority: P1)

A contributor (person or AI agent) opens a pull request that changes the app but skips Spec Kit. CI fails and says
why, so the change can't slip in without its spec, plan and tasks.

**Why this priority**: the constitution makes the Spec Kit flow non-negotiable; without a gate it depends on
everyone remembering.

**Independent Test**: a pull request touching `Pickets/` with no change under `specs/NNN-name/` fails the build;
adding the feature folder makes it pass.

**Acceptance Scenarios**:

1. **Given** a pull request that changes a file under `Pickets/` or `Pickets.Installer/`, **When** it adds or changes
   nothing under `specs/NNN-name/`, **Then** CI fails with a message pointing to the constitution.
2. **Given** the same pull request, **When** it also adds or changes a feature folder, **Then** that check passes.
3. **Given** a pull request that only changes docs, tests or CI, **When** CI runs, **Then** no feature folder is
   required.

---

### User Story 2 - Feature folders are complete and point at real requirements (Priority: P1)

Every feature folder that is merged is a usable record: it has a spec with a Living Spec Changes table, a plan and
tasks; once its spec says Implemented, every task is ticked; and each requirement its table names exists in
`docs/specs` (struck through if it retired one).

**Why this priority**: an incomplete or wrong record is worse than none; this keeps the trail trustworthy.

**Independent Test**: the unit tests fail for a folder missing a file, an implemented spec with an open task, an
unknown requirement ID, or a `[NEEDS CLARIFICATION]` left in a planned spec.

**Acceptance Scenarios**:

1. **Given** a folder `specs/NNN-name/`, **When** the tests run, **Then** it must hold `spec.md`, `plan.md` and
   `tasks.md`, and `spec.md` must have a Living Spec Changes table with at least one requirement.
2. **Given** a spec whose Status starts with "Implemented", **When** the tests run, **Then** `tasks.md` must have no
   unticked task.
3. **Given** a Living Spec Changes table naming `FENCE-070`, **When** the tests run, **Then** `FENCE-070` must be
   defined in an area file in `docs/specs`.
4. **Given** a feature folder with a plan, **When** the tests run, **Then** its spec must hold no
   `[NEEDS CLARIFICATION` marker.

### Edge Cases

- Folder names must be three digits, a dash and a lowercase name (`007-monitor-empty-hint`).
- A retired requirement (`~~**ID**~~`) still counts as defined.
- The CI spec check that was added before Spec Kit (`spec_coverage.py --strict`) gets its own requirement too, so
  every gate is in the living spec.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: CI MUST run the strict spec check and fail on any untested requirement or problem (→ REL-050).
- **FR-002**: Feature folders MUST be complete and point at real requirements, checked by the unit tests
  (→ REL-051).
- **FR-003**: CI MUST fail a pull request that changes the app without a feature folder (→ REL-052).

## Living Spec Changes *(mandatory)*

| Requirement | Area file | Change | Text in docs/specs |
|-------------|-----------|--------|--------------------|
| REL-050 | docs/specs/release.md | new | In the x64 build, before anything is built, CI fetches `spec_coverage.py` and `american_english.py` from DTM-Mods/.github and runs `spec_coverage.py --strict`: an untested requirement or any problem (including British English) fails the build. `tools/spec-check.ps1` runs the same check locally. |
| REL-051 | docs/specs/release.md | new | Every feature folder `specs/NNN-name/` (three digits, a dash, a lowercase name) holds `spec.md`, `plan.md` and `tasks.md`; its spec has a Living Spec Changes table naming at least one requirement, each defined (or retired) in `docs/specs`; a spec whose Status starts with "Implemented" has no unticked task; a planned spec has no `[NEEDS CLARIFICATION` marker outside a code span. The unit tests check every folder, so CI fails otherwise. |
| REL-052 | docs/specs/release.md | new | On a pull request that changes a file under `Pickets/` or `Pickets.Installer/`, CI fails with "This pull request changes the app but has no Spec Kit feature folder" unless the pull request also adds or changes a file under `specs/NNN-name/`. |

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: 100% of pull requests that change the app carry a feature folder, or fail CI.
- **SC-002**: Every merged feature folder passes the completeness check.

## Assumptions

- Pull requests are the way changes reach `master` (the release flow); direct pushes are not gated by REL-052.
- Changes only to tests, docs or CI don't need a feature folder; their own living-spec requirements (REL, etc.)
  still go through the spec check.
