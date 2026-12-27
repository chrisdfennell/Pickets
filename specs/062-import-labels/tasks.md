# Tasks for Auto-Import fence labels

## Phase 1. Living spec
- [x] T001 Update ORG-029 and add ORG-068, ORG-069 and FENCE-014 in docs/specs/organize.md and fences.md.

## Phase 2. Failing tests
- [x] T002 [US1] Check labels and copies in tests/Pickets.Tests/Specs and creation and reuse in OrganizeSpecUiTests.cs.
- [x] T003 [US2] Exercise collisions and rename in FenceSpecUiTests.cs and rule input in OrganizeSpecUiTests.cs.

## Phase 3. Implementation
- [x] T004 [US1] Record the ID in Pickets/Models/FenceModel.cs and the Auto-Import creation path in MainWindow.xaml.cs.
- [x] T005 [US1] Resolve labels in the desktop services and fence windows. Supply all Pickets/Resources/Strings catalogs.
- [x] T006 [US2] Refresh on conflicts, handle renames in FenceWindow.xaml.cs and preserve rule targets in Dialogs/RulesDialog.xaml.cs.
- [x] T007 [US1] Update first-run expectations in tests/Pickets.UiTests, README.md and docs/TRANSLATING.md.

## Phase 4. Validation
- [x] T008 Check both Release suites, the catalogs, sandbox restarts and tools/spec-check.ps1.
- [x] T009 Compare the result with every story, requirement, plan decision and task.
