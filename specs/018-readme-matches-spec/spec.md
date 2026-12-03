# Feature Specification: README agrees with the living spec

**Feature Branch**: `018-readme-matches-spec`

**Created**: 2026-12-03

**Status**: Implemented

**Input**: User description: "README says things the app doesn't do: rolled-up monitors read nothing, updates are checked at startup, three shortcuts can be changed, CI builds installers only on tagged releases"

## User Scenarios & Testing *(mandatory)*

### User Story 1 - README tells the truth (Priority: P1)

A user or contributor reads README.md and gets what the app and CI actually do, word for word with the living spec.

**Why this priority**: constitution principle I: README follows the living spec, never the other way around.

**Independent Test**: compare each changed README sentence with its requirement.

**Acceptance Scenarios**:

1. **Given** README's "Light on your PC", **When** read, **Then** it says a rolled-up monitor only keeps its graphs up
   to date, reads nothing while hidden, closed, the PC is locked or a fullscreen app is in front (MON-153, MON-157).
2. **Given** README's "Global shortcuts", **When** read, **Then** it says all four shortcuts can be changed (KEY-001).
3. **Given** README's "Updates itself", **When** read, **Then** it says GitHub is checked shortly after start and
   once a day (UPD-002).
4. **Given** README's "Build and run", **When** read, **Then** it says CI builds the installers on every push and pull
   request and publishes them for tagged releases (REL-001, REL-040).

### Edge Cases

- No requirement changes: the code was right and README was not, except the rolled-up monitor, where the maintainer
  chose to keep the code's behavior (graphs stay continuous).

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: README MUST describe rolled-up monitors as in MON-153 and the fullscreen pause as in MON-157.
- **FR-002**: README MUST say four shortcuts can be changed (KEY-001).
- **FR-003**: README MUST say the first update check comes shortly after start (UPD-002).
- **FR-004**: README MUST say CI builds installers on every push and publishes them for tagged releases (REL-001,
  REL-040).

## Living Spec Changes *(mandatory)*

| Requirement | Area file | Change | Text in docs/specs |
|-------------|-----------|--------|--------------------|
| MON-153 | docs/specs/monitor.md | unchanged (README now matches) | as it reads today |
| MON-157 | docs/specs/monitor.md | unchanged (README now matches) | as it reads today |
| KEY-001 | docs/specs/shortcuts.md | unchanged (README now matches) | as it reads today |
| UPD-002 | docs/specs/updates.md | unchanged (README now matches) | as it reads today |
| REL-001 | docs/specs/release.md | unchanged (README now matches) | as it reads today |
| REL-040 | docs/specs/release.md | unchanged (README now matches) | as it reads today |

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: The four README sentences each agree with their requirements.

## Assumptions

- Decided by the maintainer (2026-12-03): a rolled-up monitor keeps its graphs going; README follows.
