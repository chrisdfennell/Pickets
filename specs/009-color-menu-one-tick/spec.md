# Feature Specification: One tick in the Color menu

**Feature Branch**: `009-color-menu-one-tick`

**Created**: 2026-12-03

**Status**: Implemented

**Input**: User description: "The fence Color menu ticks both Default and Custom when the fence has no color; only the chosen entry should be ticked"

## User Scenarios & Testing *(mandatory)*

### User Story 1 - The Color menu shows the fence's one color (Priority: P1)

A user opens a fence's Color menu to see which color it has. Only the entry for that color is ticked.

**Why this priority**: two ticks (Default and Custom…) for a fence without a color make the menu contradict itself.

**Independent Test**: open the Color menu of a fence without a color, of one with a preset and of one with a custom
color, and count the ticks.

**Acceptance Scenarios**:

1. **Given** a fence without a color, **When** the Color menu opens, **Then** only Default is ticked.
2. **Given** a fence with a preset color, **When** the Color menu opens, **Then** only that preset is ticked.
3. **Given** a fence with a custom color (not a preset), **When** the Color menu opens, **Then** no entry is ticked.

### Edge Cases

- Custom… is an action that opens the color picker, not a color, so it is never ticked.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: The Color menu MUST tick only the entry for the fence's saved color: Default for none, the matching
  preset otherwise; Custom… MUST never be ticked (→ STYLE-010).

## Living Spec Changes *(mandatory)*

| Requirement | Area file | Change | Text in docs/specs |
|-------------|-----------|--------|--------------------|
| STYLE-010 | docs/specs/style.md | changed | The Color menu offers Default (no color) and the presets Blue `#3B82F6`, Teal `#14B8A6`, Green `#22C55E`, Amber `#F59E0B`, Red `#EF4444`, Pink `#EC4899` and Purple `#8B5CF6`, each with a swatch. The choice is saved as `AccentColor` (Default saves none) and ticked in the menu. Only that one entry is ticked: Custom… never is, so a custom color leaves every entry unticked. |

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: For every saved color (none, each preset, a custom one) the menu shows at most one tick, on the right
  entry.

## Assumptions

- Showing a tick next to Custom… for a custom color is out of scope; Custom… stays an action.
