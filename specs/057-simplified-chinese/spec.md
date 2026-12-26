# Feature Specification: Complete the Simplified Chinese interface

**Feature Branch**: `057-simplified-chinese`
**Created**: 2026-12-25
**Status**: Implemented
**Input**: Extend the built-in language pilot to all Pickets windows without changing how a desktop is organized.

## User Scenarios & Testing

### User Story 1 - Navigate the app in Simplified Chinese (Priority: P1)

1. **Given** a Chinese first start, **when** the user opens the welcome tour, Home, Settings and About, **then** the instructions, actions and names read in Chinese.
2. **Given** a user returning to an existing layout, **when** the user switches to Chinese and restarts, **then** the tray, dialog buttons, layout descriptions and shortcut hints are translated and the saved names still match.

### User Story 2 - Manage a fence by keyboard (Priority: P1)

1. **Given** a fence with custom names, **when** the user opens its menu or searches for a file, **then** the commands and screen reader labels are in Chinese while file and fence names are unchanged.
2. **Given** a monitor or portal, **when** its configuration changes, **then** the new status and filter labels are translated without changing what is measured or filtered.
3. **Given** a tile with its default name, **when** the user confirms that name and switches languages, **then** the title still follows the language. A custom name stays as entered.

### User Story 3 - Maintain shared translations (Priority: P2)

**Given** an incomplete additional catalog, **when** a key is absent, **then** US English fills the gap. The same omission in the Simplified Chinese catalog fails a test.

## Requirements

- **FR-001** Localize the main window, tray and dialogs (APP-122, APP-125, APP-126).
- **FR-002** Localize fence and monitor actions and accessible names without translating identifiers (APP-127, APP-128).
- **FR-003** Preserve automatic tile names when the user confirms the default unchanged (MON-031).
- **FR-004** Keep full coverage for Simplified Chinese and allow partial catalogs for other languages (APP-129).

## Living Spec Changes

| Requirement | Area file | Change | Text in docs/specs |
|-------------|-----------|--------|--------------------|
| APP-122 | docs/specs/app.md | changed | In Simplified Chinese, the sidebar, Settings heading and General section, tray Restore Pickets command and version label use Chinese. Page IDs, user names for fences and profiles, paths and rules are unchanged. |
| APP-125 | docs/specs/app.md | new | Simplified Chinese covers Home, all Settings sections, About, title bar controls, profiles, layouts, tray commands and notifications. Settings descriptions use the same sizes as General (APP-124). |
| APP-126 | docs/specs/app.md | new | Welcome, keyboard help, search, preview, rules, folder filters, input, confirmation and update dialogs use localized controls, messages and accessible names. The update prompt describes the same installation steps in each language. |
| APP-127 | docs/specs/app.md | new | Fence windows, tabs, item actions, view and appearance menus, tooltips, confirmations and screen reader feedback use the selected language. File names and custom labels remain verbatim. |
| APP-128 | docs/specs/app.md | new | System monitor settings, metric names, readings, status and screen reader text use the selected language. Metric identifiers, drive letters, protocol names, shortcuts and file filters keep their meaning. |
| APP-129 | docs/specs/app.md | new | The Simplified Chinese catalog supplies every English key. Other translations may be partial (APP-123). Windows shell text, external errors, release notes and user content can keep their original language. |
| MON-031 | docs/specs/monitor.md | changed | Renaming a tile (Rename tile… on the tile, or the rename button in Settings) asks for a name in a "Rename Tile" dialog that holds the current name. The name is trimmed. An empty name goes back to the usual name (`Label` null). Accepting an unchanged default name keeps it automatic so it follows the language. |

## Success Criteria

- **SC-001** English and Simplified Chinese builds use the same binaries and the same catalog keys.
- **SC-002** In isolated starts, verify the main window, fences and dialogs in Chinese and the English path after switching back.
- **SC-003** Check placeholders, settings persistence, partial catalogs and the single-file Windows output.

## Edge Cases

A damaged configuration may need recovery before the saved language is known. Use the available display language for those prompts. Do not rewrite persisted names to make them look translated. The Desktop fence and Auto-Import targets keep their existing names. Shell menus, typed data, external content, installer UI and logs are outside the Pickets interface.
