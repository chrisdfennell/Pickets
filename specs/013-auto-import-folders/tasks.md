---

description: "Task list for Auto-Import putting folders in Documents"
---

# Tasks: Auto-Import puts folders in Documents

**Input**: Design documents from `/specs/013-auto-import-folders/`

**Prerequisites**: plan.md, spec.md (Living Spec Changes: ORG-060 changed)

**Tests**: MANDATORY (constitution III).

## Format: `[ID] [P?] [Story] Description`

## Phase 1: Living spec

- [x] T001 Rewrite ORG-060 in docs/specs/organize.md exactly as the Living Spec Changes table says

## Phase 2: User Story 1 - Folders never land in Apps (Priority: P1) 🎯 MVP

- [x] T002 [P] [US1] Unit test in tests/Pickets.Tests/Specs/OrganizeSpecTests.cs: AutoImportFence gives Documents for
  folders "Tools.exe" and "Projects", Apps for "Setup.exe" and "Site.url", Documents for "Notes.txt", System for a
  special item (ORG-060)
- [x] T003 [P] [US1] Sandboxed UI test in tests/Pickets.UiTests/Specs/OrganizeSpecUiTests.cs: counts "Apps: 2,
  Documents: 3", Tools.exe in Documents (ORG-060)
- [x] T004 [US1] Run them: they fail
- [x] T005 [US1] Add DesktopRules.AutoImportFence in Pickets/Services/DesktopRules.cs and use it in
  AutoImportDesktop_Click in Pickets/MainWindow.xaml.cs
- [x] T006 [US1] Run them: they pass

## Phase 3: Validate

- [x] T007 `pwsh tools/spec-check.ps1` passes (strict)
- [x] T008 `dotnet test tests/Pickets.Tests -c Release` passes
- [x] T009 Mutation check: drop the folder check and see both tests fail
- [x] T010 Converge: spec, plan, tasks and code agree

## Converge

- Converged on 2026-12-03. The helper was first added with the old logic so both tests could be seen failing on behavior (Tools.exe in Apps; counts 3/2), then the folder check went in.
