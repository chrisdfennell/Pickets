# Implementation Plan: Centered icons

**Branch**: `065-center-icons` | **Date**: 2026-12-27 | **Spec**: [spec.md](spec.md)

## Summary

`FenceModel.Alignment` (enum `FenceAlignment`: Left, Centered) is saved with the fence. The tile panels of fences
and monitors become a `TileWrapPanel`: a `WrapPanel` that, when `Centered`, moves the arranged tiles to the right by
half the room left over, rounded down to a whole screen pixel. Wrapping stays WPF's own, so rows, heights and
the number of tiles the arrow keys count don't change. The fence menu gets Alignment after Icon size. A drop on
empty room asks `RowStartRightOf` for the row it is left of.

Rejected: `HorizontalAlignment="Center"` on the plain panel. Without layout rounding icons blur on half pixels; with
it WPF rounds the available width too and at some widths fits one more tile in a row than the arrow keys count.

## Technical Context

**Language/Version**: C# 12 on .NET 8, WPF

**Storage**: `Alignment` per fence in config.json and saved layouts; absent means Left, so no migration

**Testing**: xUnit in `tests/Pickets.Tests`: a `FenceWindow` that is laid out but never shown needs no desktop

## Constitution Check

- **I. Living spec**: STYLE-063 to STYLE-066 and ITEM-024 added, STYLE-001 and FENCE-020 extended. Pass.
- **II. Spec Kit flow**: this folder. Pass.
- **III. Test-first, cited**: every requirement is named by a unit test that fails without the change. Pass.
- **IV. User's files and desktop**: only where tiles are drawn. Pass.
- **V. Private and quiet**: no effect. Pass.
- **VI. Accessible and clear**: an ordinary menu entry, usable from the keyboard; texts in all languages. Pass.
- **VII. Simple**: one small panel class, no dependency. Pass.

## Project Structure

```text
Pickets/Controls/TileWrapPanel.cs                     # new: wraps as before, centers the block
Pickets/Models/FenceModel.cs                          # Alignment
Pickets/FenceWindow.xaml, FenceWindow.xaml.cs         # panels, menu, drop left of a row
Pickets/Resources/Strings*.resx                       # Alignment, Left, Centered
docs/specs/style.md, items.md, fences.md, README.md
tests/Pickets.Tests/Specs/AlignmentSpecTests.cs       # and StyleSpecTests, FenceSpecTests, LayoutTests
```

## Complexity Tracking

None.
