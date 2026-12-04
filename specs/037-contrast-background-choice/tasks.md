---

description: "Task list for choosing a background under high contrast"
---

# Tasks: A background can be chosen under high contrast

**Input**: Design documents from `/specs/037-contrast-background-choice/`

**Prerequisites**: plan.md, spec.md (Living Spec Changes: STYLE-080 new)

**Tests**: MANDATORY (constitution III).

## Format: `[ID] [P?] [Story] Description`

## Phase 1: Living spec

- [x] T001 Add the section "Background under high contrast" with STYLE-080 to docs/specs/style.md exactly as the
  Living Spec Changes table says

## Phase 2: User Story 1 - The choice is kept and shows once contrast is off (Priority: P1) 🎯 MVP

- [x] T002 [US1] Unit test in tests/Pickets.Tests/Specs/StyleSpecTests.cs: `CanShowAsBackground` takes a picture
  and a video, refuses a broken picture and a missing file (STYLE-080)
- [x] T003 [US1] UI test in tests/Pickets.UiTests/Specs/StyleSpecUiTests.cs: high contrast on, `UseBackground` with a
  picture saves it without a message and shows no picture; contrast off, the picture shows; a broken picture is
  refused with the message (STYLE-080)
- [x] T004 [US1] Run them: they fail
- [x] T005 [US1] UseBackground and CanShowAsBackground in Pickets/FenceWindow.xaml.cs; ChooseBackground_Click calls
  UseBackground
- [x] T006 [US1] Run the style tests: they pass

## Phase 3: Validate

- [x] T007 `pwsh tools/spec-check.ps1` passes (strict)
- [x] T008 `dotnet test tests/Pickets.Tests -c Release` passes
- [x] T009 Mutation check: the failing runs in T004
- [x] T010 Converge: spec, plan, tasks and code agree

## Converge

- Converged on 2026-12-04. T004: with `UseBackground` split off unchanged, the UI test failed at "under high
  contrast a picture can still be chosen" (the false refusal); with `CanShowAsBackground` only checking that the file
  is there, the unit test failed at "a picture that doesn't decode can't be shown". The style unit and UI tests pass.
