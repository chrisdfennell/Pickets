# Feature specification: Localize the Desktop fence label

**Branch**: `058-desktop-label` | **Status**: Implemented | **Input**: #34

## User stories

### US1. Find the Desktop fence (P1)

1. **Given** an existing layout, **when** I switch to Simplified Chinese and restart, **then** the Desktop fence reads 桌面 and keeps the same files.
2. **Given** a custom fence called 桌面, **when** I open that layout, **then** the two titles are distinct and new unassigned items go to Desktop.
3. **Given** that I remove the name conflict, **when** I return to the fence, **then** its translated title is back without a restart.

### US2. Edit names and rules (P1)

1. **Given** the translated fence title, **when** I accept Rename unchanged, **then** my layout still contains Desktop.
2. **Given** a rule, **when** I choose the translated Desktop entry, **then** saving and reopening the rule keeps its original target.
3. **Given** a typed target, **when** I save, **then** Pickets keeps the name I typed even if it matches the translated title.

## Functional requirements

- **FR-001** Use one display label for the catch-all and keep stored names and assignment unchanged (DESK-042).
- **FR-002** Resolve conflicts in the active layout only, including hidden windows (DESK-043).
- **FR-003** Preserve the saved name when confirming the displayed name (FENCE-013).
- **FR-004** Distinguish picked targets from typed names (ORG-029).

## Living Spec Changes

| Requirement | Area file | Change | Text in docs/specs |
|-------------|-----------|--------|--------------------|
| DESK-042 | docs/specs/desktop.md | new | The ordinary Desktop fence uses its translated label (桌面 in Simplified Chinese) on its title bar, in Home, search, move menus, prompts and screen-reader names. Its saved name, icon ownership and routing still use Desktop (DESK-040). |
| DESK-043 | docs/specs/desktop.md | new | If another fence in the current layout already has the translated name, ignoring case, the built-in fence shows Desktop instead. Closed fences, folder portals and monitors count. Creating, renaming, deleting or restoring a fence updates the label without renaming any other fence. |
| FENCE-013 | docs/specs/fences.md | new | Rename starts with the displayed Desktop label (DESK-042). Accepting it unchanged leaves the saved name alone. An explicit different name still follows FENCE-010 through FENCE-012. |
| ORG-029 | docs/specs/organize.md | new | The rules dialog shows the Desktop label (DESK-042, DESK-043) in the fence menu, existing targets and sort instructions. Picking it saves the original fence name. Typing a target saves that text, trimmed, even when it matches the translation. |

## Edge cases and scope

Keep the case of existing stored targets. A missing translation falls back to US English.
A portal or monitor named Desktop never becomes the catch-all. Leave Apps, Documents, System,
custom names, files, profile contents and the configuration format alone.

## Success criteria

- **SC-001** Across languages and collisions, each test icon belongs to the same fence and stays on disk.
- **SC-002** The menu, accessible titles, search results and prompts agree with the visible title.
- **SC-003** Rules round-trip through the editor including manual targets and the reserved name.
