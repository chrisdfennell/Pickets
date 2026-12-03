---

description: "Task list for the Search tile's name following its hint"
---

# Tasks: The Search tile's name follows its hint

**Input**: Design documents from `/specs/026-search-tile-name-follows/`

**Prerequisites**: plan.md, spec.md (Living Spec Changes: A11Y-036 new)

**Tests**: MANDATORY (constitution III).

## Format: `[ID] [P?] [Story] Description`

## Phase 1: Living spec

- [x] T001 Add A11Y-036 to docs/specs/access.md exactly as the Living Spec Changes table says

## Phase 2: User Story 1 - A screen reader hears the tile's current hint (Priority: P1) 🎯 MVP

- [x] T002 [US1] In `Settings_apply_right_away` (tests/Pickets.UiTests/Specs/AppSpecUiTests.cs): turn "Use global
  shortcuts" on, go Home, the tile's name holds "Find any item (Ctrl+Alt+F)" (A11Y-036)
- [x] T003 [US1] Run it: it fails
- [x] T004 [US1] Accessibility.NameFromWords; x:Name="SearchTile"; call it in RefreshHome after the hint
- [x] T005 [US1] Run the app and accessibility UI tests: they pass

## Phase 3: Validate

- [x] T006 `pwsh tools/spec-check.ps1` passes (strict)
- [x] T007 `dotnet test tests/Pickets.Tests -c Release` passes
- [x] T008 Mutation check: the failing run in T003
- [x] T009 Converge: spec, plan, tasks and code agree

## Converge

- Converged on 2026-12-03; the mutation check is the failing run in T003.
