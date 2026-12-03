---

description: "Task list for curly quotes in the drop menu"
---

# Tasks: Curly quotes in the drop menu

**Input**: Design documents from `/specs/010-drop-menu-curly-quotes/`

**Prerequisites**: plan.md, spec.md (Living Spec Changes: ITEM-044 changed)

**Tests**: MANDATORY (constitution III).

## Format: `[ID] [P?] [Story] Description`

## Phase 1: Living spec

- [x] T001 Rewrite ITEM-044 in docs/specs/items.md exactly as the Living Spec Changes table says

## Phase 2: User Story 1 - The drop menu reads like the rest of Pickets (Priority: P1) 🎯 MVP

- [x] T002 [US1] Change the ITEM-044 assertion in tests/Pickets.UiTests/Specs/ItemSpecUiTests.cs to curly quotes
- [x] T003 [US1] Run it: it fails (straight quotes)
- [x] T004 [US1] Use “name” in PromptOffDesktopDrop in Pickets/FenceWindow.xaml.cs
- [x] T005 [US1] Run it: it passes

## Phase 3: Validate

- [x] T006 `pwsh tools/spec-check.ps1` passes (strict)
- [x] T007 `dotnet test tests/Pickets.Tests -c Release` passes
- [x] T008 Mutation check: undo T004 and see the ITEM-044 test fail
- [x] T009 Converge: spec, plan, tasks and code agree

## Converge

- Converged on 2026-12-03; the mutation check is the failing run in T003 (the old string).
