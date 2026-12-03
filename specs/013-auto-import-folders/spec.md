# Feature Specification: Auto-Import puts folders in Documents

**Feature Branch**: `013-auto-import-folders`

**Created**: 2026-12-03

**Status**: Implemented

**Input**: User description: "Auto-Import treats a folder named like a program (Tools.exe) as an app; folders always belong in Documents, as the Apps rule already says"

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Folders never land in Apps (Priority: P1)

A user runs Auto-import desktop. A folder whose name happens to end in ".exe" or ".url" ("Tools.exe") is a folder,
not a program, and goes to Documents with the other folders, the same way the "Apps and app shortcuts" rule never
matches folders (ORG-002).

**Why this priority**: two ways of sorting the same desktop disagreeing is confusing; a folder among the apps is
simply wrong.

**Independent Test**: put a folder named "Tools.exe" on the desktop, run Auto-import, see it in Documents.

**Acceptance Scenarios**:

1. **Given** a folder "Tools.exe" on the desktop, **When** Auto-import runs, **Then** it goes into `Documents`.
2. **Given** a program "Setup.exe" and a web link "Site.url", **When** Auto-import runs, **Then** they go into `Apps`.
3. **Given** a folder "Projects", **When** Auto-import runs, **Then** it goes into `Documents` (unchanged).

### Edge Cases

- Windows items (This PC, Recycle Bin) still go into `System` (ORG-061).

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: Auto-import MUST put apps (as in ORG-002, which never matches a folder) into `Apps` and everything else,
  every folder included, into `Documents` (→ ORG-060).

## Living Spec Changes *(mandatory)*

| Requirement | Area file | Change | Text in docs/specs |
|-------------|-----------|--------|--------------------|
| ORG-060 | docs/specs/organize.md | changed | "Auto-import desktop" on the Home page puts every desktop item into a fence: apps (as in ORG-002, never a folder, whatever its name) into `Apps` and everything else, folders too, into `Documents`; the user's rules aren't used. |

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: After Auto-import, `Apps` holds 0 folders.

## Assumptions

- Only folders named like programs change fence; everything else sorts as before.
