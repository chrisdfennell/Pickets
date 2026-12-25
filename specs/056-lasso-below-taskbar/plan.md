# Implementation Plan: The lasso and the right-drag box leave the taskbar alone

**Branch**: `056-lasso-below-taskbar` | **Date**: 2026-12-25 | **Spec**: [spec.md](spec.md)

## Summary

Cause, measured by enumerating windows on a two-monitor PC (Windows 11): as soon as `ScreenOverlay` (a window over
the whole virtual screen) shows, the shell takes it for a full-screen app. The taskbars lose `WS_EX_TOPMOST` and drop
to the bottom of the z-order, and get it back when the window closes. The topmost lasso drops both taskbars; the
right-drag box (not topmost) drops the primary one.

Tried and rejected, same measurement: a window region of the monitors' work areas, `WS_EX_TRANSPARENT` with
`WS_EX_NOACTIVATE`, and only placing the window below the taskbars. None stops the drop.

Fix, in `Pickets/Services/ScreenOverlay.cs`:
- set the `NonRudeHWND` window property before the window shows, the documented opt-out from full-screen detection
  (ITaskbarList2::MarkFullscreenWindow, Remarks), and remove it on close;
- with the taskbars now staying on top, put the topmost overlay (the lasso) just below the lowest topmost taskbar
  after showing it, and move fences lifted above a taskbar just below the overlay.

## Technical Context

C# on .NET 8, WPF, user32. No storage, no new dependency. Testing: xUnit UI test with real windows.

## Constitution Check

- I. Living spec: DESK-123 added. II. Spec Kit flow: this folder. III. Test-first: the test failed on the old code.
- IV. User's files and desktop: no effect. V. Private: no effect. VI. Accessible: no effect.
- VII. Simple: one class. Pass.

## Project Structure

```text
Pickets/Services/ScreenOverlay.cs
docs/specs/desktop.md
tests/Pickets.UiTests/Specs/DesktopSpecUiTests.cs
```

## Complexity Tracking

None.
