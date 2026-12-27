# Feature Specification: 25 more interface languages

**Feature Branch**: `059-more-languages`
**Created**: 2026-12-27
**Status**: In progress
**Input**: Offer Pickets in the languages players of Farming Simulator know from their game, next to US English and Simplified Chinese.

## User Scenarios & Testing

### User Story 1 - Use Pickets in my own language (Priority: P1)

1. **Given** a new installation on a Windows in one of the bundled languages, **when** Pickets starts, **then** its windows, menus, dialogs and screen reader text are in that language.
2. **Given** an existing installation, **when** the user picks a language in Settings and restarts Pickets, **then** the interface changes and every fence, name, path and rule is as before.
3. **Given** a Windows in Spanish as spoken in Mexico, **when** Pickets follows the Windows display language, **then** it uses Latin American Spanish and not the Spanish of Spain.

### User Story 2 - Read dates the way my PC shows them (Priority: P2)

**Given** a translated interface, **when** Quick Look or the list of saved layouts shows a date, **then** it has the order and the clock of the Windows regional settings. The English texts keep their format.

### User Story 3 - Keep the translations complete (Priority: P2)

**Given** a new message, **when** one of the bundled languages has no translation for it, **then** a test names the language and the key.

## Requirements

- **FR-001** Bundle Czech, Danish, German, Latin American Spanish, Spanish, Finnish, French, Canadian French, Hungarian, Indonesian, Italian, Japanese, Korean, Norwegian Bokmål, Dutch, Polish, Brazilian Portuguese, Portuguese, Romanian, Russian, Swedish, Turkish, Ukrainian, Vietnamese and Traditional Chinese (APP-130).
- **FR-002** Supply every English message in every bundled language (APP-131).
- **FR-003** Use Latin American Spanish for the Spanish-speaking Americas (APP-132).
- **FR-004** Follow the Windows regional settings for dates in translated texts (APP-133).
- **FR-005** Give Japanese, Korean and Traditional Chinese the larger descriptions Simplified Chinese has (APP-134).

## Living Spec Changes

| Requirement | Area file | Change | Text in docs/specs |
|-------------|-----------|--------|--------------------|
| APP-129 | docs/specs/app.md | retired | Replaced by APP-131: every bundled translation is complete, not only Simplified Chinese. |
| APP-130 | docs/specs/app.md | new | The bundled translations and their culture names. |
| APP-131 | docs/specs/app.md | new | Every bundled translation supplies every English key. |
| APP-132 | docs/specs/app.md | new | Spanish-speaking countries of the Americas use Latin American Spanish. |
| APP-133 | docs/specs/app.md | new | Dates in translated texts follow the Windows regional settings. |
| APP-134 | docs/specs/app.md | new | Japanese, Korean and Traditional Chinese descriptions in General use 14 units. |

## Success Criteria

- **SC-001** All 26 translations have the same keys and placeholders as the English catalog.
- **SC-002** In isolated starts, look at the main window, Settings and a fence in German, Finnish, Russian and Japanese for text that is cut off.
- **SC-003** The unit suite, the sandbox UI suite and the strict spec check pass.

## Edge Cases

The switch time of a profile only knows the English word `weekdays`, so every translation shows it as something to type. The names Desktop, Apps, Documents and System that rules refer to are unchanged. A translation someone adds later can start out partial (APP-123).
