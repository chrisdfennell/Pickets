---

description: "Task list for two-line tile labels (issue #28)"
---

# Tasks: Tile labels show two full lines before they are cut

**Input**: Design documents from `/specs/055-two-line-tile-labels/`

**Prerequisites**: plan.md, spec.md (Living Spec Changes: ITEM-008 added, STYLE-060 changed)

**Tests**: MANDATORY (constitution III).

## Format: `[ID] [P?] [Story] Description`

## Phase 1: Living spec

- [x] T001 [P] Write ITEM-008 into docs/specs/items.md ("Which items a fence shows") exactly as the Living Spec
  Changes table says
- [x] T002 [P] Change STYLE-060 in docs/specs/style.md to the table's text (plus 55 px tall)

## Phase 2: User Story 1 - A longer name shows on two lines (Priority: P1) 🎯 MVP

- [x] T003 [US1] UI test `Tile_labels_show_two_full_lines_inside_the_tile` in
  tests/Pickets.UiTests/Specs/StyleSpecUiTests.cs: a fence with one folder whose name needs three or more lines, at
  Small, Medium and Large. ITEM-008: with the label's font and line settings one line is 15 px for Latin text and for
  text a fallback font draws (日本語), two lines fit under the label's height cap and a third doesn't, and the label
  wraps and trims with an ellipsis. STYLE-060: the tile's card, measured at the tile's width with the label at its
  full two lines, fits in `TileHeight`. Change the STYLE-060 size assertion in
  `Icon_sizes_set_the_icon_tile_and_row_sizes` from plus 50 to plus 55
- [x] T004 [US1] Run the tests against today's code: they fail
- [x] T005 [US1] Pickets/FenceWindow.xaml `TileTemplate` label: `LineHeight="15"`,
  `LineStackingStrategy="BlockLineHeight"`, `MaxHeight="30"`; Pickets/FenceWindow.xaml.cs `TileHeight => IconPx + 55`;
  the tests pass

## Phase 3: Validate

- [x] T006 `pwsh tools/spec-check.ps1` passes (strict)
- [x] T007 `dotnet test tests/Pickets.Tests -c Release` passes
- [x] T008 `dotnet test tests/Pickets.UiTests -c Release` passes (windows changed); one run had a timing failure in the APP-002 start-up test, which passed on two reruns and touches nothing here
- [x] T009 Mutation check: the failing run in T004
- [x] T010 Converge: spec, plan, tasks and code agree

## Dependencies

T001, T002 → T003 → T004 → T005 → T006–T010. T001 and T002 touch different files and can run together.
