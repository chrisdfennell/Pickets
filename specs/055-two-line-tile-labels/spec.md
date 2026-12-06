# Feature Specification: Tile labels show two full lines before they are cut

**Feature Branch**: `055-two-line-tile-labels`

**Created**: 2026-12-06

**Status**: Implemented

**Input**: User description: "Fix GitHub issue #28: in icon view, tile labels are cut to one line with an ellipsis even when the name would fit on two lines (e.g. \"test shortcut 123 abc\" shows as \"test shortcut…\"). The label's MaxHeight is 28 but two lines of 11 pt Segoe UI need about 29.3, and the tile (icon + 50 px tall) is also too short for two lines. Labels must show up to two full lines before trimming, and the tile must be tall enough for them."

## User Scenarios & Testing *(mandatory)*

### User Story 1 - A longer name shows on two lines (Priority: P1)

The user has a shortcut named "test shortcut 123 abc" in a fence in icon view. Today the tile shows
"test shortcut…" although there is room for "123 abc" on a second line: the label is cut after one line whatever
the name. The user wants to read the whole name on the tile, as the two-line label was meant to allow.

**Why this priority**: it is the whole bug; most long names are cut to half their text and look alike.

**Independent Test**: open a fence in icon view at each icon size with an item whose name takes two lines at the
label's width; the label shows both lines in full with no ellipsis, and the tile is tall enough to hold them.

**Acceptance Scenarios**:

1. **Given** an item whose name wraps to two lines at the tile's width, **When** the fence shows it in icon view,
   **Then** both lines show in full, with no ellipsis.
2. **Given** an item whose name needs three or more lines, **When** the fence shows it, **Then** the label shows two
   lines and ends the second with "…"; the full name is in the tooltip (unchanged).
3. **Given** any icon size (Small, Medium, Large), **When** a tile shows a two-line label, **Then** the label sits
   inside the tile: it doesn't run into the tile below.

### Edge Cases

- A name of one word longer than the tile's width wraps inside the word (as today) and is cut after two lines.
- A short name still takes one line; tiles are the same height whatever their labels, so rows stay aligned.
- Names in scripts drawn with a fallback font (Japanese, Chinese, Korean) get the same two lines: the line height
  is fixed, not taken from whichever font draws the text.
- Tiles get 5 px taller at every size, so a fence of a given height may show one row fewer than before; auto-fit
  (FENCE-071) follows the new size.
- List view is unchanged.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: In icon view a tile's label MUST show up to two full lines of its name and cut only from the third,
  with "…" (→ ITEM-008).
- **FR-002**: A tile MUST be tall enough for the icon and a two-line label: the icon plus 55 px (→ STYLE-060,
  changed from plus 50 px).

## Living Spec Changes *(mandatory)*

| Requirement | Area file | Change | Text in docs/specs |
|-------------|-----------|--------|--------------------|
| ITEM-008 | docs/specs/items.md | new | In icon view a tile's label wraps onto at most two lines of 15 px each, shown in full; a name that needs more is cut at the end of the second line with "…". |
| STYLE-060 | docs/specs/style.md | changed | Icon size: Small, Medium and Large (saved as `IconSize`, ticked in the menu) show 32, 48 and 64 px icons; a tile is the icon plus 44 px wide and plus 55 px tall, room for a two-line label (see ITEM-008), and List rows show 16, 20 and 24 px icons. |

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: A name that fits on two lines at the tile's width is shown with 0 characters cut, at all 3 icon sizes.
- **SC-002**: A label never reaches past its tile's bottom edge, at all 3 icon sizes.

## Assumptions

- STYLE-060 keeps its number: it still says how big a tile is; only the height was wrong for the label it holds.
- The label's font (11 px) and the tile's width stay as they are; only the line height and the tile's height change.
- The reporter's analysis (issue #28) is right: one line of 11 px Segoe UI is about 14.6 px, two need about 29.3,
  more than the label's cap of 28 px.
