---

description: "Task list for an endless rule number that can't stop the settings from being saved"
---

# Tasks: An endless rule number can't stop the settings from being saved

**Input**: Design documents from `/specs/044-rule-amount-finite/`

**Prerequisites**: plan.md, spec.md (Living Spec Changes: ORG-037 added, CFG-006 added)

**Tests**: MANDATORY (constitution III).

## Format: `[ID] [P?] [Story] Description`

## Phase 1: Living spec

- [x] T001 Add ORG-037 to docs/specs/organize.md and CFG-006 to docs/specs/config.md exactly as the Living Spec
  Changes table says

## Phase 2: User Story 1 - The rules dialog refuses a number that is too large (Priority: P1) 🎯 MVP

- [x] T002 [US1] Unit test in tests/Pickets.Tests/Specs/OrganizeSpecTests.cs: RulesDialog.AmountProblem refuses
  `1e400`, the region's infinity sign and 36501 with the new warnings, and keeps 36500 and 30 (ORG-037)
- [x] T003 [US1] Move today's check into AmountProblem in Pickets/Dialogs/RulesDialog.xaml.cs; run: the test fails
- [x] T004 [US1] Give AmountProblem the 36500 limit; TrySave uses it; run: it passes

## Phase 3: User Story 2 - A number that JSON can't hold never stops saving (Priority: P2)

- [x] T005 [US2] Unit test in tests/Pickets.Tests/Specs/ConfigSpecTests.cs: SaveConfig with a rule of infinity
  and a NaN window position writes config.json with both as 0 (CFG-006); run: it fails
- [x] T006 [US2] FiniteNumberConverter in Pickets/Models/AppConfig.cs, added to MainWindow's JsonOpts; run: it passes

## Phase 4: Validate

- [x] T007 `pwsh tools/spec-check.ps1` passes (strict)
- [x] T008 `dotnet test tests/Pickets.Tests -c Release` passes
- [x] T009 Mutation check: the failing runs in T003 and T005
- [x] T010 Converge: spec, plan, tasks and code agree

## Converge

- Converged on 2026-12-04; the mutation checks are the failing runs in T003 (ORG-037: `1e400` was accepted) and T005
  (CFG-006: no config.json was written). The existing ORG-033 UI test keeps its messages unchanged.
