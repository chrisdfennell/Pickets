---

description: "Task list for the scrollbar keeping the selection"
---

# Tasks: Clicking a fence's scrollbar keeps the selection

**Input**: Design documents from `/specs/033-scrollbar-click-keeps-selection/`

**Prerequisites**: plan.md, spec.md (Living Spec Changes: ITEM-037 new)

**Tests**: MANDATORY (constitution III).

## Format: `[ID] [P?] [Story] Description`

## Phase 1: Living spec

- [x] T001 Add ITEM-037 to the Selection section of docs/specs/items.md exactly as the Living Spec Changes table says

## Phase 2: User Story 1 - Scrolling doesn't touch the selection (Priority: P1) 🎯 MVP

- [x] T002 [US1] UI test in tests/Pickets.UiTests/Specs/ItemSpecUiTests.cs: tiles selected in two fences, a press on
  a scrolling fence's thumb keeps both selections and starts no rubber band (ITEM-037)
- [x] T003 [US1] Run it: it fails
- [x] T004 [US1] Scroller_PreviewMouseLeftButtonDown in Pickets/FenceWindow.xaml.cs returns early on the scrollbar
- [x] T005 [US1] Run the selection UI tests: they pass

## Phase 3: Validate

- [x] T006 `pwsh tools/spec-check.ps1` passes (strict)
- [x] T007 `dotnet test tests/Pickets.Tests -c Release` passes
- [x] T008 Mutation check: the failing run in T003
- [x] T009 Converge: spec, plan, tasks and code agree

## Converge

- Converged on 2026-12-04. T003: on the unchanged code the press on the thumb cleared both fences' selection, and
  (with that assert set aside) the scroll area took the mouse for a rubber band; both asserts fail without the fix.
  A real press tunnels as PreviewMouseDown, so the test raises that on the real thumb (PreviewMouseLeftButtonDown
  is raised per element along that route by WPF).
