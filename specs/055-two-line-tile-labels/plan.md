# Implementation Plan: Tile labels show two full lines before they are cut

**Branch**: `055-two-line-tile-labels` | **Date**: 2026-12-06 | **Spec**: [spec.md](spec.md)

**Input**: Feature specification from `/specs/055-two-line-tile-labels/spec.md`, GitHub issue #28

## Summary

The icon-view label in `TileTemplate` (`Pickets/FenceWindow.xaml`) is an 11 px `TextBlock` with `TextWrapping="Wrap"`,
`TextTrimming="CharacterEllipsis"` and `MaxHeight="28"`. WPF gives Segoe UI a line height of about 1.33 em, 14.6 px,
so two lines need 29.3 px: the second never fits and the text is cut after the first. The tile itself
(`TileHeight => IconPx + 50` in `FenceWindow.xaml.cs`) is also short: margin 8 + border 2 + padding 10 + icon + gap 5 + label.

Fix:
- the label gets a fixed line height, `LineHeight="15"` with `LineStackingStrategy="BlockLineHeight"`, and
  `MaxHeight="30"`: exactly two lines whatever font draws the name (fallback fonts for Japanese, Chinese and Korean
  have taller natural lines);
- `TileHeight => IconPx + 55` (margin 8 + border 2 + padding 10 + gap 5 + 30).

## Technical Context

**Language/Version**: C# 12 on .NET 8

**Primary Dependencies**: WPF

**Storage**: none (`IconSize` in config.json is unchanged)

**Testing**: xUnit UI test in `tests/Pickets.UiTests/Specs/StyleSpecUiTests.cs` (a real fence window is needed to
lay out the tile template): a fence with an item whose name needs three or more lines, at each icon size. ITEM-008:
with the label's settings a line is 15 px (Latin and fallback-font text), two lines fit under the label's cap and
three don't. STYLE-060: the existing assertion moves from plus 50 to plus 55, and the tile's card measured at the
tile's width fits in `TileHeight` (the card's 1 px border counts too).

**Target Platform**: Windows 10/11, x64 and arm64

**Project Type**: desktop app

**Performance Goals**: n/a

**Constraints**: n/a

**Scale/Scope**: one XAML element, one property

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

- **I. Living spec**: ITEM-008 added, STYLE-060 text changed (same meaning, corrected number). Pass.
- **II. Spec Kit flow**: this folder. Pass.
- **III. Test-first, cited**: the ITEM-008 and STYLE-060 assertions fail on today's 28 px cap and plus-50 tile.
  A UI test, because the tile template only lays out in a real window. Pass.
- **IV. User's files and desktop**: no effect. Pass.
- **V. Private and quiet**: no effect. Pass.
- **VI. Accessible and clear**: more of each name is readable; the screen-reader name is unchanged. Pass.
- **VII. Simple**: two attributes changed, one added, one number. Pass.

## Project Structure

### Documentation (this feature)

```text
specs/055-two-line-tile-labels/
├── spec.md
├── checklists/requirements.md
├── plan.md              # This file
└── tasks.md
```

No research.md, data-model.md or contracts: the cause is known (issue #28), no data, no interface.

### Source Code (repository root)

```text
Pickets/FenceWindow.xaml                              # label: LineHeight 15, BlockLineHeight, MaxHeight 30
Pickets/FenceWindow.xaml.cs                           # TileHeight => IconPx + 55
docs/specs/items.md                                   # ITEM-008
docs/specs/style.md                                   # STYLE-060
tests/Pickets.UiTests/Specs/StyleSpecUiTests.cs       # ITEM-008, STYLE-060
```

**Structure Decision**: existing files only.

## Complexity Tracking

None.
