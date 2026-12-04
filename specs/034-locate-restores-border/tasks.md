---

description: "Task list for Locate giving the fence its own border back"
---

# Tasks: Locate gives the fence its own border back

**Input**: Design documents from `/specs/034-locate-restores-border/`

**Prerequisites**: plan.md, spec.md (Living Spec Changes: FENCE-086 changed)

**Tests**: MANDATORY (constitution III).

## Format: `[ID] [P?] [Story] Description`

## Phase 1: Living spec

- [x] T001 Rewrite FENCE-086 in docs/specs/fences.md exactly as the Living Spec Changes table says

## Phase 2: User Stories 1 and 2 - The fence's own border, following the theme (Priority: P1) 🎯 MVP

- [x] T002 [US1] [US2] UI test in tests/Pickets.UiTests/Specs/FenceSpecUiTests.cs: Locate twice within 2 seconds;
  after the pulse the border is 1 px and not blue, and a new `Fence.Edge` color shows on the border (FENCE-086)
- [x] T003 Run it: it fails
- [x] T004 Locate in Pickets/FenceWindow.xaml.cs: ignored while pulsing; restores the border with a resource
  reference
- [x] T005 Run the Locate UI tests: they pass

## Phase 3: Validate

- [x] T006 `pwsh tools/spec-check.ps1` passes (strict)
- [x] T007 `dotnet test tests/Pickets.Tests -c Release` passes
- [x] T008 Mutation check: the failing run in T003, and each half of the fix taken out once
- [x] T009 Converge: spec, plan, tasks and code agree

## Converge

- Converged on 2026-12-04. T003: on the unchanged code the second Locate left the blue pulse brush on the border.
  T008: without the "one pulse at a time" check, "Locate again while it pulses doesn't start another pulse" fails;
  restoring a brush value instead of the resource reference, "the border follows the theme again" fails.
