# Tasks for Simplified Chinese

## Phase 1. Living specs

- [x] T001 Update APP-122 and add APP-125 through APP-129 in docs/specs/app.md. Clarify MON-031 in docs/specs/monitor.md.

## Phase 2. Test first

- [x] T002 [US1] [US2] Cover captions, the update prompt and switching languages in LocalizationTests.cs and AppSpecUiTests.cs.
- [x] T003 [US3] Require complete Simplified Chinese coverage in LocalizationTests.cs and allow partial catalogs for other languages.
- [x] T004 [US2] Confirm an unchanged default tile name in MonitorSpecUiTests.cs and check the saved label.

## Phase 3. Implementation

- [x] T005 [US1] Translate the main window, tray, accessible names, dialogs and messages. Match UI tests to the Windows language on first start.
- [x] T006 [US2] Translate fence and monitor commands, tile text and spoken feedback. Keep automatic labels in both rename dialogs.
- [x] T007 [US3] Complete both resources in Pickets/Resources and update README.md and docs/TRANSLATING.md.

## Phase 4. Validation

- [x] T008 Check catalog references, placeholders and partial language fallback. Run the Release unit and sandbox UI suites.
- [x] T009 Exercise language switching in the Windows folder and single-file builds.
- [x] T010 Run the strict spec check and compare the implementation with the spec and plan.
