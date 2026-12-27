# Plan for fences that don't get stuck in front

## Cause

- `SetWindowPos` with an always-on-top window as the one to go behind makes the moved window always on top too. Measured
  with windows of our own.
- After Show desktop `ShowDesktopWatcher` first took "always on top" off each fence and then put it right behind the
  desktop window. While that was still on top (a busy PC), this put the fence back on top; fences handled after Windows
  lowered the desktop were fine. That gives some up and some down, with no error.
- `Lifted` was cleared before the loop and nothing read the result back, so no later event repaired it. An exception
  in the loop, swallowed, would have ended the same way.
- `RaiseAbove` spread it: a clicked fence was put behind an always-on-top window above its neighbor.

The first two points and `RaiseAbove` are proven on test windows. That the desktop was still on top when the report was
made wasn't observed; it fits what was measured then.

## Design

- `FenceLayer` (new) is the only place that decides: from the window in front, the desktop's place and what the user
  asked for, it works out for each shown fence whether it belongs on top, moves those that aren't right, and reads the
  result back. It works against `IFenceScreen`, so the decision is tested without windows.
- `ShowDesktopWatcher` says when to look: each foreground change, and 8 looks over a second after a change. While
  fences are lifted, also every 2 seconds, in case the next event never comes.
- `FencesInFront`, the search and finding a fence no longer move windows: they say what was asked for.
- `DesktopHelper.SendToDesktopLayer` goes to the very bottom while the desktop is on top. It is one move, so a fence
  isn't above the app for a moment on its way down.

## Constitution check

- I-III. Living requirements, then tests seen failing, then code.
- IV-VI. No files, settings, network or texts.
- VII. One new class and one interface, in place of three owners of the same window property; no packages.

## Complexity tracking

| Addition | Why | Simpler option not taken |
|----------|-----|--------------------------|
| `IFenceScreen` | The decision needs tests with failing and late windows | Only UI tests: they can't make Windows fail or be late |

## Validation

Unit tests and the strict spec check. UI tests in CI. By hand: Win+D, then open an app from the taskbar, on a busy PC.
