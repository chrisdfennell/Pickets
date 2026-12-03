---

description: "Task list for one tick in the Color menu"
---

# Tasks: One tick in the Color menu

**Input**: Design documents from `/specs/009-color-menu-one-tick/`

**Prerequisites**: plan.md, spec.md (Living Spec Changes: STYLE-010 changed)

**Tests**: MANDATORY (constitution III).

## Format: `[ID] [P?] [Story] Description`

## Phase 1: Living spec

- [x] T001 Rewrite STYLE-010 in docs/specs/style.md exactly as the Living Spec Changes table says

---

## Phase 2: User Story 1 - The Color menu shows the fence's one color (Priority: P1) 🎯 MVP

### Tests (write first, see them fail) ⚠️

- [x] T002 [US1] In tests/Pickets.UiTests/Specs/StyleSpecUiTests.cs, a test that reads the ticked Color menu entries
  by header (untagged ones included) for no color, a preset and a custom color, naming STYLE-010
- [x] T003 [US1] Run it: it fails for a fence without a color (Default and Custom… both ticked)

### Implementation

- [x] T004 [US1] CheckByTag in Pickets/FenceWindow.xaml.cs: an entry without a tag is never ticked
- [x] T005 [US1] Run the style and fence UI tests: they pass (the other menus keep their ticks)

---

## Phase 3: Validate

- [x] T006 `pwsh tools/spec-check.ps1` passes (strict)
- [x] T007 `dotnet test tests/Pickets.Tests -c Release` passes
- [x] T008 Mutation check: undo T004 and see the STYLE-010 test fail
- [x] T009 Converge: spec, plan, tasks and code agree

## Dependencies & Execution Order

- T001, then T002–T003, then T004–T005, then validate.

## Converge

- Converged on 2026-12-03. The old STYLE-010 test missed the bug because its helper skips untagged entries; the new test reads every entry by name.
