# Feature Specification: Built-in language selection

**Feature Branch**: `056-localization-pilot`

**Created**: 2026-12-25

**Release**: Unreleased, based on 1.18.2

**Status**: Implemented

**Input**: [Issue #30](https://github.com/chrisdfennell/Pickets/issues/30#issuecomment-8080515063).
Include the Principle VI amendment with a small Simplified Chinese pilot. Leave the rest of the
translation and any change to the Desktop fence name for separate work.

## User Scenarios & Testing

### User Story 1 - Keep a language across launches (Priority: P1)

A user needs to find the language setting even when the rest of the interface is unfamiliar.
Test this with a fresh sandbox, an upgraded config and a recovered backup.

1. **Given** a first start on Simplified Chinese Windows, **when** Settings opens, **then** General uses Chinese and the language choice follows Windows.
2. **Given** a saved configuration without a language, **when** it opens, **then** the existing English interface and saved content remain intact.
3. **Given** an English interface, **when** the user selects 简体中文, **then** the preference is saved, the current UI stays in English and the next launch shows the translated controls and version. The same control can switch back.

### User Story 2 - Contribute a partial translation (Priority: P2)

A contributor can ship a language by adding one resource file. Test this by building with a partial translation.

1. **Given** a file with a language name and a translated caption, **when** the build ships, **then** the menu offers that language and missing captions fall back to English.
2. **Given** a translated message with a missing argument, **when** the tests run, **then** they report the offending language and key.

### Edge Cases

An unsupported saved language, a missing satellite, a missing translation and a damaged primary config must not strand the user. Existing backup recovery takes precedence over first-run defaults. Restart means quit and relaunch, not hiding to the tray.

## Requirements

### Functional Requirements

- **FR-001** Save the language with the other settings and apply it on launch (APP-030, APP-031, APP-120, CFG-023).
- **FR-002** Use the requested language where available and keep regional formats and persisted data intact (APP-121, APP-122).
- **FR-003** Discover bundled languages and validate translations without requiring full coverage (APP-120, APP-123).
- **FR-004** Match font fallback to the active catalog and enlarge Simplified Chinese hints in General (APP-124).

## Living Spec Changes

| Requirement | Area file | Change | Text in docs/specs |
|-------------|-----------|--------|--------------------|
| APP-030 | docs/specs/app.md | changed | Settings says `Changes are saved automatically.` There is no Save button. Each switch takes effect and saves to `config.json` when clicked. The language choice takes effect on the next launch (APP-120). |
| APP-031 | docs/specs/app.md | changed | General offers `Language` (APP-120), `Theme` (APP-100), `Start with Windows` (`RunAtStartup`, off), `Double-click the desktop to hide fences` (`DoubleClickPeekFences`, off) and `Double-click the desktop to show desktop icons` (`DoubleClickDesktopToToggleIcons`, on). |
| APP-120 | docs/specs/app.md | new | Settings → General → Language lists System default, English (US) and each bundled translation by its own name, including 简体中文. The current choice and restart instruction are accessible by keyboard and screen reader. Selecting a language saves it immediately and leaves the running interface in its current language until the next launch. |
| APP-121 | docs/specs/app.md | new | System default follows the Windows display language at launch. Pickets looks up a string in the requested language, then its parents, then US English. The UI language does not change regional number or date formatting. |
| APP-122 | docs/specs/app.md | new | In Simplified Chinese, the sidebar, Settings heading and General section, tray Restore Pickets command and version label use Chinese. Page IDs, user names for fences and profiles, paths and rules are unchanged. Other sections can still appear in English. |
| APP-123 | docs/specs/app.md | new | A translation can omit strings. Each supplied string must have a unique key from the English catalog, nonempty text and the same numbered placeholders as the English text, in any order. Each translation includes its language name. |
| APP-124 | docs/specs/app.md | new | The main window uses the active catalog's language for WPF font fallback. Simplified Chinese descriptions in General use 14 device-independent units. English descriptions keep their original size of 12.5. The choice takes effect on restart. |
| CFG-023 | docs/specs/config.md | new | Pickets saves `system`, `en-US` or a bundled tag such as `zh-Hans` in `Options.Language`. A first start without config.json or its backup uses `system`. A saved config or recovered backup with a missing, null or unknown language opens in English. |

## Success Criteria

- **SC-001** Both upgrade and first-start paths select the expected language. A sandbox restart shows the selected UI and preserves the saved page.
- **SC-002** A contributor adds a partial language without editing source or project files. The menu lists it and tests reject malformed translations.
- **SC-003** Installed and single-file builds resolve embedded translations offline.

## Assumptions

US English stays the source language. This pilot covers the surfaces in APP-122. Live switching, an online translation service and changes to the updater are out of scope.
