# Feature Specification: Remove dead code

**Feature Branch**: `020-remove-dead-code`

**Created**: 2026-12-03

**Status**: Implemented

**Input**: User description: "Remove code nothing uses: the never-started icon drop monitor, the unused desktop organizer and shell icon helpers, unused desktop icon methods, an empty setting hook and the HideIconsOnStartup option that changes nothing"

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Nothing changes for the user (Priority: P1)

A user notices no difference: every requirement in the living spec still holds. Contributors and AI agents stop
reading code that never runs and mistaking it for behavior (the spec work found three such files).

**Why this priority**: dead code invites wrong assumptions; two spec agents were misled by it.

**Independent Test**: the whole unit and UI test suites pass unchanged, and the spec check passes.

**Acceptance Scenarios**:

1. **Given** the cleanup, **When** all tests run, **Then** they pass without changes to any requirement.
2. **Given** an old config.json that still has `HideIconsOnStartup`, **When** Pickets loads it, **Then** it loads as
   before (the key is ignored) and the desktop icons behave as DESK-010 says.

### Edge Cases

- Windows' own icon drags are still not followed (DESK-114): the monitor that was meant for it never ran.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: Removing `DesktopIconDropMonitor`, `DesktopOrganizer`, `ShellIcon`, the unused `DesktopIconManager`
  methods, `DesktopHelper.AncestorHasClass`, `DesktopDoubleClickMonitor.DelayBeforeToggle`, the legacy icon aliases,
  `DesktopRules.IsDocumentExtension`, the empty `ApplyAutoOrganizeSetting` and the `HideIconsOnStartup` option MUST
  NOT change any behavior in the living spec (→ DESK-010, DESK-114, ORG-030).

## Living Spec Changes *(mandatory)*

| Requirement | Area file | Change | Text in docs/specs |
|-------------|-----------|--------|--------------------|
| DESK-010 | docs/specs/desktop.md | unchanged (must stay true) | as it reads today |
| DESK-114 | docs/specs/desktop.md | unchanged (must stay true) | as it reads today |
| ORG-030 | docs/specs/organize.md | unchanged (must stay true) | as it reads today |

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: The unit and UI test suites pass with no change to any test's expectations.

## Assumptions

- System.Text.Json ignores unknown keys, so old settings files with `HideIconsOnStartup` keep loading.
