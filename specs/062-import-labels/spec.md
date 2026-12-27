# Feature specification: Localize fences created by Auto-Import

**Branch**: `062-import-labels` | **Status**: Implemented | **Input**: [#34](https://github.com/chrisdfennell/Pickets/issues/34#issuecomment-8113616605)

## User stories

### US1. Recognize imported groups without renaming my fences (P1)

1. **Given** a new desktop, **when** Auto-Import creates Apps, Documents or System, **then** the title follows the selected language and the files stay in place.
2. **Given** a fence I named Apps or one created by a rule, **when** I run Auto-Import, **then** it reuses that fence without changing its name or marking it.
3. **Given** a saved layout or profile, **when** I reopen it in another language, **then** only marked groups follow the language and the same icons belong to them.

### US2. Keep control over names and rules (P1)

1. **Given** a translated title, **when** another fence takes that name, **then** the imported group shows its English name until the conflict ends.
2. **Given** Rename, **when** I confirm the translation unchanged, **then** the ID stays. **When** I choose a new name, **then** the name is mine in every language.
3. **Given** the rules editor, **when** I pick an imported fence, **then** it saves the original name. **When** I type a translation, **then** it keeps my text.

## Functional requirements

- **FR-001** Record only new Auto-Import groups and preserve their IDs in saved layouts (ORG-068).
- **FR-002** Display the label consistently and fall back on a collision (ORG-069).
- **FR-003** Clear the ID only on an actual rename (FENCE-014).
- **FR-004** Distinguish menu choices from typed rule targets (ORG-029).

## Living Spec Changes

| Requirement | Area file | Change | Text in docs/specs |
|-------------|-----------|--------|--------------------|
| ORG-068 | docs/specs/organize.md | new | Only a fence newly created by Auto-Import stores `AutoImportId` equal to its saved English name (`Apps`, `Documents` or `System`). Reusing or reopening an existing fence never adds an ID. Rule-created and older fences stay unmarked. Layouts and profiles keep the ID. |
| ORG-069 | docs/specs/organize.md | new | An ordinary fence with a matching Auto-Import ID shows the translated name in its title, Home, search, move menus and screen-reader names. Another fence with that name in the current layout (ignoring case, including closed fences, portals and monitors) makes it show its English name until the conflict ends. Unknown or mismatched IDs have no effect. Saved names and icon ownership do not change. |
| FENCE-014 | docs/specs/fences.md | new | Rename offers the displayed Auto-Import name (ORG-069). Accepting it unchanged keeps the saved name and ID. A successful rename drops the ID, even if the user later restores the original spelling. |
| ORG-029 | docs/specs/organize.md | changed | The rules dialog shows the Desktop label (DESK-042, DESK-043) in sort instructions and uses the display names of Desktop and Auto-Import fences (ORG-069) in the fence menu and existing targets. Picking a fence saves its original name. Typing a target saves that text, trimmed, even when it matches a translation. |

## Edge cases and scope

Check hidden fences, closed monitors and folder portals. Ignore unrecognized IDs. Leave Desktop,
unmarked names, matching by English name, file paths, default rules and existing layouts alone.
Use the bundled catalogs and the current US English fallback. No migration.

## Success criteria

- **SC-001** Each of the three categories has a label in every bundled catalog and keeps its saved English name.
- **SC-002** Importing twice creates no duplicate group and leaves unmarked fences unmarked.
- **SC-003** Renames, collisions, saved layouts and rule edits preserve the expected names and paths.
