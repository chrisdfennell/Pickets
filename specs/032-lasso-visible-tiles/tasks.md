---

description: "Task list for the desktop lasso selecting only tiles you can see"
---

# Tasks: The desktop lasso selects only tiles you can see

**Input**: Design documents from `/specs/032-lasso-visible-tiles/`

**Prerequisites**: plan.md, spec.md (Living Spec Changes: DESK-082 changed)

**Tests**: MANDATORY (constitution III).

## Format: `[ID] [P?] [Story] Description`

## Phase 1: Living spec

- [x] T001 Rewrite DESK-082 in docs/specs/desktop.md exactly as the Living Spec Changes table says

## Phase 2: User Stories 1 and 2 - Only visible tiles (Priority: P1) 🎯 MVP

- [x] T002 [US1] Unit test in tests/Pickets.Tests/Specs/DesktopSpecTests.cs: `LassoTouchesTile` for a tile in view,
  a tile out of view, a tile cut by the edge touched on its hidden and on its visible part (DESK-082)
- [x] T003 [US1] [US2] UI test in tests/Pickets.UiTests/Specs/DesktopSpecUiTests.cs: a scrolling fence, a lasso below
  it selects no hidden tile and deselects a hidden selected one; a rolled-up fence, a lasso under its title bar
  selects nothing (DESK-082)
- [x] T004 Run them: they fail
- [x] T005 `LassoTouchesTile` and the viewport clip in SelectItemsInScreenRectPx (Pickets/FenceWindow.xaml.cs)
- [x] T006 Run the desktop tests: they pass

## Phase 3: Validate

- [x] T007 `pwsh tools/spec-check.ps1` passes (strict)
- [x] T008 `dotnet test tests/Pickets.Tests -c Release` passes
- [x] T009 Mutation check: the failing runs in T004
- [x] T010 Converge: spec, plan, tasks and code agree

## Converge

- Converged on 2026-12-04. T004: the unit test failed against a `LassoTouchesTile` that ignored what the fence shows
  ("a tile scrolled out of view is never selected"); the UI test failed on the unchanged code at the scrolled fence,
  and, with those asserts set aside, at the rolled-up fence. The window clip also keeps a rolled-up fence's tiles out
  when the scroll area's visibility check is removed (checked), so both guards are covered.
