---

description: "Task list for Add System Shortcuts on an unavailable portal"
---

# Tasks: Add System Shortcuts never recreates a missing portal folder

**Input**: Design documents from `/specs/039-shortcuts-unavailable-portal/`

**Prerequisites**: plan.md, spec.md (Living Spec Changes: ITEM-141 changed, PORTAL-024 added)

**Tests**: MANDATORY (constitution III).

## Format: `[ID] [P?] [Story] Description`

## Phase 1: Living spec

- [x] T001 Write ITEM-141 into docs/specs/items.md and PORTAL-024 into docs/specs/portals.md exactly as the Living
  Spec Changes table says

## Phase 2: User Story 1 - An unavailable portal stays unavailable (Priority: P1) 🎯 MVP

- [x] T002 [US1] Unit tests in tests/Pickets.Tests/Specs/ItemSpecTests.cs: TryAddToFolder on a missing folder creates
  nothing and gives the "can't be reached" message; on a folder that denies writes it gives "couldn't be added" and
  the reason (PORTAL-024); the ITEM-141 test makes its folder first
- [x] T003 [US1] Run them: they fail (the folder is created; TryAddToFolder is a stub)
- [x] T004 [US1] Drop CreateDirectory from SystemShortcuts.AddToFolder; add TryAddToFolder in
  Pickets/Services/SystemShortcuts.cs
- [x] T005 [US1] AddSystemShortcuts_Click uses TryAddToFolder and refuses on an unavailable portal; RefreshMenuChecks
  grays MiSystemShortcuts out while the portal is unavailable (Pickets/FenceWindow.xaml.cs)

## Phase 3: User Story 2 - Shortcuts land where the user is looking (Priority: P2)

- [x] T006 [US2] Extend In_a_portal_system_shortcuts_are_files_in_its_folder in
  tests/Pickets.UiTests/Specs/ItemSpecUiTests.cs: in a subfolder the shortcuts go there (ITEM-141); an unavailable
  portal grays the item out and creates nothing (PORTAL-024); see it fail, then pass with T005 (run with --filter)

## Phase 4: Validate

- [x] T007 `pwsh tools/spec-check.ps1` passes (strict)
- [x] T008 `dotnet test tests/Pickets.Tests -c Release` passes
- [x] T009 Mutation check: the failing runs in T003 and T006
- [x] T010 Converge: spec, plan, tasks and code agree

## Converge

- Converged on 2026-12-04; the mutation checks are the failing runs in T003 (the folder was created; the stub let
  the write error through) and T006 (the shortcuts went to the portal's own folder; with the IsEnabled line taken
  out the test fails at "Add System Shortcuts is grayed out"). The "can't be reached" message uses the information
  icon, a failed write the warning icon.
