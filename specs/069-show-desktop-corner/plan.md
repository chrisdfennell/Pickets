# Implementation plan: the second click on Show desktop

[Feature specification](spec.md)

## Cause

Seen in Windows Sandbox (Windows 11, build 26100) with Pickets as released, by writing down the order of the windows
every 15 ms during the clicks:

1. First click: Windows minimizes the windows and puts the desktop above them. Pickets lifts the fences.
2. Second click: the taskbar comes to the front, so Pickets puts the fences back, as it should. But the desktop is still
   shown then, and "right behind the desktop" is above every minimized window.
3. Windows brings the windows back where they were in the order, which is under the fences, and puts the desktop down.
   The front stays with the taskbar, or goes to one of the windows; the others stay under the fences.

Nothing noticed: the fences weren't always on top, and that was all Pickets looked at.

That the fences stay lifted because the desktop keeps the focus was the first idea. It was not seen: the taskbar came to
the front each time. DESK-117 covers it all the same, since nothing else would.

## Design

- `DesktopHelper.SendToDesktopLayer` goes to the very bottom whenever the desktop is shown, not only when it is always
  on top. Going down in order, the fences also keep their order, which they lost before.
- `FenceLayer` asks the screen two more things: is an app window above the desktop, and is this fence above an app window.
  The 8 looks after each change (DESK-102, DESK-107) repair what Windows moved after the fences went down.
- While lifted, a look every 250 ms instead of 2 seconds. A look stops at the first app window or the desktop, which is
  near the top then. No new hook: window events come by the hundred while Windows minimizes everything.

## Constitution check

- I-III. Living requirements, then tests seen failing on the old decisions, then code.
- IV-VI. No files, settings, network or texts.
- VII. No new class, package or setting.

## Validation

Unit tests, strict spec check, UI tests in CI, and the clicks in Windows Sandbox with the old and the new build.
Not tried: Windows 10, more than one monitor, virtual desktops.
