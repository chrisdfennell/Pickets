# Implementation plan: after a silent sign-in the window opens on a screen

[Feature specification](spec.md)

## Summary

`RestoreFromTray` shows the window with `ShowOnScreen`, which places it again before its first `Show`, with the same code that places it at start
(`PlaceAsSaved`, taken out of `RestoreWindowPlacement`). `IsLoaded` is false until the window was shown once.

## Technical context

.NET 8 and WPF. With global shortcuts on, the unseen window already has a handle at sign-in (`EnsureHandle`), so
setting the place again must go through `DesktopHelper.PlaceWindow`, which works with and without one.

## Constitution check

Living spec and failing test first. No new setting, text, package or Windows function in the app. The wiring needs a
real window, so the test is in `tests/Pickets.UiTests`; the fitting itself is covered by the LAYOUT tests.

## Project structure

- Pickets/MainWindow.Hub.cs, Pickets/MainWindow.xaml.cs
- docs/specs/app.md, tests/Pickets.UiTests/Specs/AppSpecUiTests.cs
