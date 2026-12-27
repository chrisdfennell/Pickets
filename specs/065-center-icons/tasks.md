# Tasks: Centered icons

## Phase 1: Living spec
- [x] T001 Write STYLE-063 to STYLE-066 and extend STYLE-001 in docs/specs/style.md; ITEM-024 in items.md; FENCE-020 in fences.md

## Phase 2: Tests
- [x] T002 [US1] tests/Pickets.Tests/Specs/AlignmentSpecTests.cs: saving, menu, equal room, columns, scrollbar, monitor, list; StyleSpecTests, FenceSpecTests and LayoutTests for the default, the menu and layouts
- [x] T003 [US2] AlignmentSpecTests: where a drop left of a row goes
- [x] T004 See them fail with the centering switched off

## Phase 3: Code
- [x] T005 [US1] `Alignment` in Pickets/Models/FenceModel.cs, `TileWrapPanel`, the panels and the menu in Pickets/FenceWindow.xaml and FenceWindow.xaml.cs
- [x] T006 [US2] `RowStartRightOf` in Pickets/FenceWindow.xaml.cs
- [x] T007 [US1] Texts in all Pickets/Resources/Strings catalogs; README.md

## Phase 4: Validate
- [x] T008 `pwsh tools/spec-check.ps1` and `dotnet test tests/Pickets.Tests -c Release` pass
- [x] T009 Compare pictures of a fence before and after
- [x] T010 Converge: spec, plan, tasks and code agree
