# Implementation Plan: The desktop icons always come back

**Branch**: `fix/icons-after-crash` | **Date**: 2026-12-31 | **Spec**: [spec.md](spec.md)

## Summary

`DesktopIcons` hides Explorer's icon window with `ShowWindowAsync` instead of sending Explorer's saved toggle. It is
also the only place that sends the toggle, to give Explorer its icons back. `DesktopIconKeeper` decides when, keeps the
note `Options.DesktopIconsHidden`, hides a new icon window after an Explorer restart, and lets `FreezeWatch` show the
icons when the UI thread stops responding. Everything that asks Explorer runs on one `SerialWorker` that recovers.

`IconLoader` replaces the thread each redraw started: at most three threads for all fences, one list per fence, a watch
that gives up on a stuck item. Items leaving a fence together are removed in one go.

Other programs' plug-ins: `IconHelper` asks `IShellItemImageFactory` for the icon only, which loads no overlay plug-ins,
instead of `SHGetFileInfo`. `ShellContextMenu` builds, shows and carries out Windows' menu on a `MenuThread` with a window of
its own; after 5 seconds the fence shows Pickets' own menu. Opening items and Quick Look's picture leave the UI thread too.

Rejected:

- Keeping the saved toggle with a repair at sign-in. It needs an autostart entry that works without a healthy Pickets,
  for portable copies and deleted folders too; hiding the window needs nothing.
- A second process that watches Pickets. A process that can't be ended never "ends" for the watcher either, and nothing
  runs that the user didn't start (principle V).
- Loading icons in a separate process. It would be the only full protection from a call stuck inside Windows; a
  larger change of its own.

## Technical Context

**Language/Version**: C# 12 on .NET 8, WPF

**Storage**: `Options.DesktopIconsHidden` in config.json: true, false, or absent (up to 1.19.1)

**Testing**: xUnit. A stand-in Explorer (real windows, a registry key of its own, a thread that can stop answering) and
stand-in folders. Never the real desktop, setting or Explorer.

## Constitution Check

- **I. Living spec**: see the table in spec.md. Pass.
- **II. Spec Kit flow**: this folder. Pass.
- **III. Test-first, cited**: each new requirement is named by a test. Pass.
- **IV. User's files and desktop**: this is what the change is for. Pass.
- **V. Private and quiet**: no new process, autostart entry or network access. Pass.
- **VI. Accessible and clear**: no new texts. Pass.
- **VII. Simple**: five small classes, no dependency. Pass.

## Project Structure

```text
Pickets/Services/DesktopIcons.cs, DesktopIconKeeper.cs, FreezeWatch.cs, IconLoader.cs, MenuThread.cs   # new
Pickets/Services/IconHelper.cs, ShellThumbnail.cs, ShellContextMenu.cs   # plug-ins kept away from the UI thread
Pickets/Services/SerialWorker.cs                      # can recover
Pickets/Services/DesktopHelper.cs                     # the Explorer worker; no toggle of its own
Pickets/Services/Desktop*Monitor/Selector, SystemMonitor.cs, DesktopIconManager.cs      # ask on the worker
Pickets/MainWindow.xaml.cs, FenceWindow.xaml.cs, App.xaml.cs, Models/AppConfig.cs
docs/specs/desktop.md, items.md, README.md
tests/Pickets.Tests/Specs/DesktopIconsSpecTests.cs, IconLoaderSpecTests.cs, ForeignPluginSpecTests.cs
tests/Pickets.UiTests/Specs/ManyItemsUiTests.cs
```

## Complexity Tracking

None.
