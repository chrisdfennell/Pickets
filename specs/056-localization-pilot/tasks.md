# Tasks for built-in language selection

## Phase 1. Requirements

- [x] T001 Record the scope of the principle VI amendment in the constitution, CLAUDE.md and task template.
- [x] T002 Update docs/specs/app.md and config.md with the exact living spec changes.

## Phase 2. Tests first

- [x] T003 [US1] Add failing config and UI assertions for APP-030, APP-031, APP-120 to APP-122 and CFG-023.
- [x] T004 [US2] Add failing discovery, fallback and resource validation tests for APP-120, APP-121 and APP-123.

## Phase 3. Implementation

- [x] T005 [US2] Add the English and Simplified Chinese catalogs, build metadata, resource lookup and XAML extension.
- [x] T006 [US1] Resolve the preference from the recovered config at launch and save language changes without changing the running UI.
- [x] T007 [US1] Connect sidebar, General, accessible names, tray and formatted version to the catalogs.
- [x] T008 [US2] Document how to add a partial language and check it with a disposable build.

## Phase 4. Validation

- [x] T009 Run the unit and sandbox UI suites and check the published resources.
- [x] T010 Run the upstream strict spec check and verify the changed requirements.
- [x] T011 Review spec, plan, tests and code using the Spec Kit convergence procedure.

## Phase 5. Font fallback

- [x] T012 Add APP-124 to the living spec and feature specification.
- [x] T013 Verify that General hints select the right size without changing the base style.
- [x] T014 Resolve the active catalog, set the window language and check the rendered settings in both languages.

## Phase 6. Review

- [x] T015 Include the Principle VI amendment with the pilot and align the contributor guidance and spec index.
- [x] T016 Check the pilot on a non-English Windows desktop, including native dialogs and regional dates.
- [x] T017 Check fallback in a disposable partial catalog and test language switching in both x64 release formats.
