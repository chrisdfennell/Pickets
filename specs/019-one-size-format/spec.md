# Feature Specification: One file size format everywhere

**Feature Branch**: `019-one-size-format`

**Created**: 2026-12-03

**Status**: Implemented

**Input**: User description: "File sizes read differently in list view (1023 B, 2 MB) and in Quick Look and tooltips (1023 bytes, 2.0 MB, 1 bytes); use one format everywhere"

## User Scenarios & Testing *(mandatory)*

### User Story 1 - A size reads the same wherever it shows (Priority: P1)

A user sees a file's size in list view, in its tooltip and in Quick Look. All three say the same thing, in plain
words: "1 byte", "1,023 bytes", "500 KB", "3.4 MB", "2 GB".

**Why this priority**: two formats for the same number look like two different numbers; "1 bytes" is a grammar
slip.

**Independent Test**: format the same sizes for list view and for Quick Look and compare.

**Acceptance Scenarios**:

1. **Given** a 1-byte file, **When** its size shows anywhere, **Then** it reads "1 byte".
2. **Given** 1,023 bytes, **Then** "1,023 bytes"; 1,024 bytes, **Then** "1 KB"; 3,565,158 bytes, **Then** "3.4 MB";
   2 GiB, **Then** "2 GB", in list view, the tooltip and Quick Look alike.

### Edge Cases

- 0 bytes reads "0 bytes".
- Below 1 KB the number keeps its thousands separator in the user's culture (US English: "1,023").

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: List view, the tooltip and Quick Look MUST show sizes in the one format of ITEM-122 (→ ITEM-122,
  FIND-022).

## Living Spec Changes *(mandatory)*

| Requirement | Area file | Change | Text in docs/specs |
|-------------|-----------|--------|--------------------|
| ITEM-122 | docs/specs/items.md | changed | Sizes read the same in list view, the tooltip and Quick Look: "1 byte", "N bytes" below 1 KB (with thousands separators, "1,023 bytes"), whole KB (at least 1) below 1 MB, and MB or GB with at most one decimal ("3.4 MB", "2 GB"). |
| FIND-022 | docs/specs/find.md | changed | Its header shows the item's name, icon and details: "<EXT> file · <size> · modified <date and time> · <folder>" ("File" without an extension), "Folder · modified <date and time> · <parent folder>" for folders, and "Windows item" for special items. Sizes read as in list view (ITEM-122); the date reads like "Mar 3, 2026 2:41 PM". |

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: For every size, list view and Quick Look show identical text.

## Assumptions

- Decided by the maintainer (2026-12-03): one format everywhere, in words below 1 KB.
