# Feature Specification: Centered icons

**Feature Branch**: `065-center-icons`

**Created**: 2026-12-27

**Status**: Implemented

**Input**: User description: "It'd be nice if we could center the icons if it's not fully filled out." A wide fence
with six icons shows them all on the left and leaves the right third empty.

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Center the icons of a fence (Priority: P1)

The user has a wide fence with a few icons and wants them in the middle instead of at the left edge.

**Why this priority**: it is the whole wish.

**Independent Test**: lay out a wide fence with six icons, choose Alignment → Centered, and measure the room on both
sides.

**Acceptance Scenarios**:

1. **Given** a fence whose icons don't fill a row, **When** the user picks Alignment → Centered, **Then** the icons
   move to the middle at once, the choice is saved for that fence and ticked in the menu.
2. **Given** a centered fence with several rows, **When** the last row isn't full, **Then** its icons line up under
   the columns above.
3. **Given** a centered fence, **When** the user resizes it or changes its icon size, **Then** the icons stay in the
   middle, with as many in a row as with Left.
4. **Given** settings or a saved layout from an older version, **When** Pickets loads them, **Then** every fence is
   Left and looks as before.

### User Story 2 - Rearrange icons in a centered fence (Priority: P2)

**Why this priority**: the new empty room on the left is a place to drop icons that hardly existed before.

**Independent Test**: ask a centered fence with three rows where a drop left of each row goes.

**Acceptance Scenarios**:

1. **Given** a centered fence, **When** the user drops an icon in the room left of a row, **Then** it goes before
   that row's first icon.
2. **Given** a centered fence, **When** the user drops an icon right of or below the icons, **Then** it goes to the
   end, as in a Left fence.

### Edge Cases

- List view: rows span the fence, so the option is grayed out and kept for later.
- A fence narrower than one tile: the tile starts at the left edge, as with Left.
- A scrollbar: the icons are centered in the room beside it.
- Tabs share the fence's alignment. Rolling up and opening a fence doesn't change it.
- Rubber band, lasso, Quick Look and screen readers use the tiles' real places and need no change.
- System monitors use the same menu; their tiles are centered the same way.
- Pickets has no right-to-left language; "Left" is the left edge in every language it speaks.
- Tiles don't slide when the option changes: Pickets doesn't animate tiles.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: Each fence MUST have an alignment, Left (default) or Centered, in its menu (STYLE-001, STYLE-063,
  FENCE-020).
- **FR-002**: Centered MUST leave equal room on both sides without changing rows or heights (STYLE-064, STYLE-065).
- **FR-003**: List view MUST ignore the alignment (STYLE-066).
- **FR-004**: A drop left of a centered row MUST go before that row (ITEM-024).
- **FR-005**: The option's texts MUST ship in every bundled language (APP-131, unchanged).

## Living Spec Changes *(mandatory)*

| Requirement | Area file | Change | Text in docs/specs |
|-------------|-----------|--------|--------------------|
| STYLE-001 | docs/specs/style.md | changed | A new fence has no color (`AccentColor` empty), title size 12, transparency 0.92, no frosted glass, no background picture or video, background fit Fill, darkening 0.35, video sound off, Medium icons, Icons view and Left alignment. |
| STYLE-063 | docs/specs/style.md | new | Alignment → Left or Centered (saved per fence as `Alignment`, ticked in the menu) sets where the tiles sit across the fence. Left is the default, also for a fence saved before the option existed: its tiles start at the left edge. |
| STYLE-064 | docs/specs/style.md | new | Centered puts the block of tiles in the middle of the fence, with the same room on the left and on the right (within one pixel), at every icon size, on every tab, in folder portals and for a system monitor's tiles. It keeps its place in the middle while the fence is resized and when a scrollbar shows (in the room beside it). |
| STYLE-065 | docs/specs/style.md | new | Centered moves tiles sideways only: every row holds as many tiles as with Left, at the same height. With several rows, the tiles of a last row that isn't full line up under the columns above, so tiles keep their columns and the arrow keys (ITEM-110) go straight up and down. |
| STYLE-066 | docs/specs/style.md | new | Alignment has no effect in List view, where rows span the fence, and is grayed out in the menu there; the choice is kept for when the fence shows icons again. |
| ITEM-024 | docs/specs/items.md | new | In a fence whose tiles are centered (STYLE-064), tiles dropped in the empty room to the left of a row move to just before that row's first tile; dropped on any other empty space they go to the end (ITEM-020). |
| FENCE-020 | docs/specs/fences.md | changed | Right-clicking a fence's title bar, or clicking its ✎ button, opens the fence menu. Among its entries: Rename…, Add tab…, Lock position and size, Fit to contents, Keep fitted to contents, View, Icon size, Alignment, Color, Title size, Background, Transparency, Delete Fence… and Close Fence. |

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: Six medium icons in an 860 px wide fence have the same room left and right, within one pixel each.
- **SC-002**: At every width and icon size, each row holds the same number of icons as with Left.
- **SC-003**: A settings file without the option loads with every fence Left.

## Assumptions

- The option is per fence, like icon size, view and color: Pickets has no app-wide defaults for the look of a fence.
- A last row that isn't full lines up under the columns above instead of being centered on its own. Centered on its
  own, every added icon would shift that row by half a tile, icons would sit between columns, and Up and Down would
  land on an icon that isn't straight above or below.
