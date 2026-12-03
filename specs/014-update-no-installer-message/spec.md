# Feature Specification: The right update message for an installed copy

**Feature Branch**: `014-update-no-installer-message`

**Created**: 2026-12-03

**Status**: Implemented

**Input**: User description: "An installed copy offered a release without its installer is told it wasn't installed with the installer, which is wrong; it should say the release has no installer for this copy"

## User Scenarios & Testing *(mandatory)*

### User Story 1 - The update window tells an installed copy the truth (Priority: P1)

A user who installed Pickets (just for them, or for everyone) is offered a release that has no installer of their
kind (for example an older release without the just-for-me installer). Today the window says the copy "wasn't
installed with the installer", which is false and confusing. It should say the release has no installer for this
copy and point to the release page.

**Why this priority**: a wrong reason makes users doubt their install.

**Independent Test**: build the window's text for a portable copy, an installed copy with an installer and an
installed copy without one.

**Acceptance Scenarios**:

1. **Given** a portable copy, **When** an update is offered, **Then** it says "You have <x.y.z>. This copy wasn't
   installed with the installer, so download the new version from the release page." (unchanged).
2. **Given** an installed copy and a release without its installer, **When** the update is offered, **Then** it says
   "You have <x.y.z>. This release has no installer for this copy, so download the new version from the release page." and the button is "Open download page".
3. **Given** an installed copy and a release with its installer, **When** the update is offered, **Then** it offers
   "Install now" (unchanged).

### Edge Cases

- The button and what it does ("Open download page" opens the release page and closes the window) are the same for
  portable copies and installed copies without an installer.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: A portable copy MUST keep its message and button (→ UPD-011).
- **FR-002**: An installed copy offered a release without its installer MUST say "You have <x.y.z>. This release has no installer for this copy, so download the new version from the release page." and offer "Open download
  page" (→ UPD-015).

## Living Spec Changes *(mandatory)*

| Requirement | Area file | Change | Text in docs/specs |
|-------------|-----------|--------|--------------------|
| UPD-011 | docs/specs/updates.md | changed | A portable copy says "You have <x.y.z>. This copy wasn't installed with the installer, so download the new version from the release page." and its button "Open download page" opens the release page and closes the window. |
| UPD-015 | docs/specs/updates.md | new | An installed copy offered a release without an installer for this copy says "You have <x.y.z>. This release has no installer for this copy, so download the new version from the release page.", with the same "Open download page" button. |

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: No installed copy is ever told it wasn't installed with the installer.

## Assumptions

- Which installer belongs to which copy is unchanged (UPD-031).
