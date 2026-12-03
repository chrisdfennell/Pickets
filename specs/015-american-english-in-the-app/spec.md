# Feature Specification: American English in the app

**Feature Branch**: `015-american-english-in-the-app`

**Created**: 2026-12-03

**Status**: Implemented

**Input**: User description: "The app's own text and code still have British spellings (greyed, cancelled, neighbours); fix them and have CI scan the app's source so they can't come back"

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Everything the user reads is American English (Priority: P1)

A user reads Pickets' messages and settings in American English throughout: "grayed out", "canceled".

**Why this priority**: the constitution (principle VI) makes American English a rule for everything people read.

**Independent Test**: read the delete-failure message and the "Add a tile" hint in Settings → System monitor.

**Acceptance Scenarios**:

1. **Given** items that couldn't be deleted, **When** Pickets lists them, **Then** the message starts "These items couldn't be deleted (they may be in use, need admin rights, or the delete was canceled):".
2. **Given** Settings → System monitor, **When** the user reads the "Add a tile" row, **Then** it says "Readings this PC can't give are grayed out. You can also right-click a tile on the monitor."

### User Story 2 - British spellings can't come back (Priority: P2)

A contributor writes "colour" in a message, a comment or a test. CI fails and names the word, the way the spec
check already does for the README and specs.

**Why this priority**: without a gate the fix in story 1 drifts back.

**Independent Test**: add a British word to a C# file and run the check.

**Acceptance Scenarios**:

1. **Given** a British spelling in the app's C#, XAML, installer, website or tests, **When** CI runs, **Then** the
   build fails naming the file, line and American word.
2. **Given** the same check run locally with `tools/spec-check.ps1`, **Then** it fails the same way.

### Edge Cases

- Settings keys and other names stored in config.json are never renamed for spelling (none are affected here).

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: The delete-failure message MUST read "These items couldn't be deleted (they may be in use, need admin rights, or the delete was canceled):" followed by the names (→ ITEM-094).
- **FR-002**: The "Add a tile" row in Settings → System monitor MUST read "Readings this PC can't give are grayed out. You can also right-click a tile on the monitor." (→ MON-177).
- **FR-003**: CI and `tools/spec-check.ps1` MUST fail on British spellings in the app's C# and XAML, the installer, the
  website and the tests (→ REL-053).

## Living Spec Changes *(mandatory)*

| Requirement | Area file | Change | Text in docs/specs |
|-------------|-----------|--------|--------------------|
| ITEM-094 | docs/specs/items.md | changed | Items that couldn't be deleted stay in their fence and are listed afterwards under "These items couldn't be deleted (they may be in use, need admin rights, or the delete was canceled):", at most 10 names and then "…and N more". |
| MON-177 | docs/specs/monitor.md | new | The "Add a tile" row in Settings → System monitor says "Readings this PC can't give are grayed out. You can also right-click a tile on the monitor." |
| REL-053 | docs/specs/release.md | new | In the x64 build, CI runs `american_english.py` on every C# and XAML file of the app, the installer's `.wxs`, the website's HTML and the tests' C# (as git lists them): any British spelling fails the build. `tools/spec-check.ps1` runs the same scan. |

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: 0 British spellings in the app's source, installer, website and tests, checked on every build.

## Assumptions

- The word list is DTM-Mods/.github `ci/american_english.py`, the same one the spec check uses.
