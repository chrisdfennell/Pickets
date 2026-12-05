# Global shortcuts and keyboard help (KEY)
Pickets' system-wide shortcuts work from any app, even while the Pickets window is in the tray, and can be changed
in Settings. F1 lists every shortcut. This area specs how the shortcuts are registered, written, read back and
flagged when they can't be used; what each one does once pressed is in its own area (APP-025, FIND, PROF).

## The shortcuts
- **KEY-001** There are four global shortcuts, saved in `config.json`: hide or show all fences `Ctrl+Alt+H`
  (`ToggleFencesHotkey`), search every fence `Ctrl+Alt+F` (`SearchHotkey`), fences in front of your windows
  `Ctrl+Alt+Space` (`FrontHotkey`) and the next desktop profile `Ctrl+Alt+P` (`ProfileHotkey`). They are on by
  default (`GlobalHotkeys`).
- **KEY-002** A shortcut is registered with Windows for the Pickets window, which stays alive while hidden in the
  tray, so it works whichever app has focus; when Windows reports it, its action runs. Each shortcut gets its own
  id, counting up from `0xB000`, and closing Pickets (or re-registering) releases them all.
- **KEY-003** Each shortcut runs its action: hide or show all fences (APP-025), search (FIND), fences in front
  (FIND), next profile (PROF); holding the keys down runs it once, not repeatedly. [manual]
- **KEY-004** With `Use global shortcuts` off, none is registered and the four shortcut boxes in Settings are
  disabled.
- **KEY-005** A Pickets running in a sandbox (CFG) never registers global shortcuts: the installed Pickets owns them.

## How a shortcut is written
- **KEY-010** A shortcut is written as its modifiers in the order `Ctrl`, `Alt`, `Shift`, `Win`, then the key, joined
  by `+` (`Ctrl+Alt+Shift+F`).
- **KEY-011** Digit keys are written as the digit (`Ctrl+Alt+1`), the key left of 1 as `OemTilde`, and every other
  key by its WPF key name (`Space`, `F5`, `Home`, `OemPlus`).
- **KEY-012** A key press is only a shortcut with Ctrl, Alt or Win held: Shift alone or no modifier doesn't count,
  and a press of a modifier key on its own isn't a shortcut yet.
- **KEY-013** Reading a shortcut back ignores case and spaces around each `+` (` ctrl + alt + f `) and takes a digit
  key as `1` or `D1`. It fails for empty text, a lone key, an unknown modifier or key name, a key Windows has no
  code for, or no Ctrl, Alt or Win (`Shift+F`).
- **KEY-014** Read back, the modifiers become Windows' flags (Alt `0x1`, Ctrl `0x2`, Shift `0x4`, Win `0x8`) and the
  key its virtual-key code (`F` is `0x46`, `Space` `0x20`, `1` `0x31`).
- **KEY-015** Where a shortcut is shown in running text it never breaks across two lines (a word joiner on each
  side of every `+`).

## Changing them in Settings
- **KEY-020** Settings → Keyboard shortcuts has a box for each shortcut, `Search fences`,
  `Hide or show all fences`, `Bring fences in front of windows` and `Next desktop profile`, showing its current
  text.
- **KEY-021** Clicking a box shows `Press a shortcut…`; leaving it without a usable press (KEY-012), or pressing
  Esc, shows the saved shortcut again and changes nothing.
- **KEY-022** The first usable press in a box becomes that shortcut: it is saved to `config.json` at once, all
  shortcuts are registered again, and the box shows the new text. Turning `Use global shortcuts` on or off also
  takes effect at once. [manual]
- **KEY-023** A shortcut that can't be registered is flagged below the boxes, one sentence each:
  `<shortcut> is already used by another app.` or
  `“<text>” isn't a valid shortcut.`, followed by `Pick a different shortcut.`; the other shortcuts still
  register. With no problems, or with global shortcuts off, nothing is shown there.
- **KEY-024** Two Pickets shortcuts set to the same keys (compared as read back, KEY-013): the first in the order hide
  or show, search, in front, next profile keeps them, and each later one is flagged `<shortcut> is already used for
  “<box name>”.` (then `Pick a different shortcut.`, as in KEY-023) instead of being blamed on another app.
- **KEY-025** While a shortcut box has keyboard focus, Pickets' global shortcuts are released, so every combination
  reaches the box, the box's own shortcut and Pickets' other shortcuts included (a repeat is then flagged as in
  KEY-024); when the box loses focus they are registered again.
- **KEY-026** Tab and Shift+Tab in a shortcut box move the keyboard focus on, as anywhere else (leaving the box as in
  KEY-021); with Ctrl, Alt or Win held, Tab is recorded like any other key.
- **KEY-027** A shortcut another app took while Pickets had let go of its shortcuts (KEY-025) stays off when the box
  loses focus, and Pickets doesn't hold its keys again by itself: later focus changes don't take them back, even once
  that app has let them go, so other apps can use them. It comes back when the shortcuts are next registered
  (KEY-022) or Pickets starts.

## Keyboard help (F1)
- **KEY-030** F1 in the Pickets window or in any fence opens the `Keyboard shortcuts` window. [manual]
- **KEY-031** About → `Keyboard shortcuts` opens the same `Keyboard shortcuts` window; only one is open at a time,
  and asking again brings the open one to the front.
- **KEY-032** It starts with `Press F1 in a fence or in the Pickets window to see this list. The shortcuts that work
  everywhere can be changed in Settings.` and ends with a `Close` button that Enter and Esc also press.
- **KEY-033** Its first section, `Anywhere`, lists the four global shortcuts as they are currently set, with what each
  does; with global shortcuts off the heading reads `Anywhere (turned off in Settings)`.
- **KEY-034** Then `In a fence` (arrow keys, Home, End; Shift + arrow keys; a letter or number; Ctrl+A; Enter;
  Space; F2; Delete; Ctrl+Z; Ctrl+Tab, Ctrl+Shift+Tab; Ctrl + mouse wheel; Backspace, Alt+Left; Esc; F6, Shift+F6;
  F1), `In a system monitor` (arrow keys, Home, End; Enter; Delete; Menu key), `Quick Look` (arrow keys; Enter;
  Esc, Space) and `With the mouse` (double-click a title; drag a title; Alt while dragging; Ctrl+double-click; drag
  on the desktop; double-click a monitor tile; right-click a monitor tile), each key with what it does.
