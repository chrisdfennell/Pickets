# Undo (UNDO)
Ctrl+Z in a fence, or Undo in the tray menu, takes back the last organizing step: which fence and tab each item is
in and in what order, and fences deleted along the way. Positions, looks and files are not part of it.

## What is recorded
- **UNDO-001** Moving items into a fence or onto one of its tabs records a step named `Move 1 item to “<name>”` or
  `Move <n> items to “<name>”`, where the name is the fence's, or the tab's when they went onto a tab.
- **UNDO-002** Rearranging tiles by dragging them within a fence records `Rearrange items`.
- **UNDO-003** Adding and renaming a tab record `Add tab` and `Rename tab`; canceling the dialog records nothing.
- **UNDO-004** Deleting a fence records `Delete fence “<name>”` once its confirmation is answered with OK; Cancel
  records nothing.
- **UNDO-005** `Remove from fence` records `Remove from fence`, and `Move to new fence` records
  `Move 1 item to a new fence` or `Move <n> items to a new fence`.
- **UNDO-006** Auto-Import records `Auto-Import`, applying the rules to the Desktop fence records
  `Sort the Desktop fence` and Settings → Start over records `Delete all fences`. [manual]
- **UNDO-007** A step is recorded before its action runs, and an action made of smaller undoable ones (Auto-Import
  moving items into several fences, a drop that moves items) records one step only.
- **UNDO-008** Sending items to the Recycle Bin (Delete) is not a step: Undo never touches files. A file is brought
  back with Windows' Recycle Bin; once it is back on the desktop, undoing a step that had it in a fence puts it there
  again.
- **UNDO-009** Deleting a tab records `Delete tab “<name>”`, removing a folder portal `Remove portal “<name>”` and
  deleting a system monitor `Delete system monitor “<name>”`, each once confirmed with OK; hiding the Desktop fence
  (it can't be deleted while it holds items) records nothing. [manual]

## What a step holds
- **UNDO-010** A step holds, for every fence: its items in order, its tabs with their items, which tab is showing,
  its sort order and its place in the fence list. Position, size, color, closed or rolled-up state and other looks
  aren't part of it.
- **UNDO-011** Up to 30 steps are kept; recording another forgets the oldest.
- **UNDO-012** The history lives only while Pickets runs: it isn't saved in `config.json`, and it is cleared when the
  fences are replaced (restoring a layout, switching profiles).

## Undoing
- **UNDO-020** Undo takes the latest step and puts back each fence's items, tabs, showing tab and sort as recorded;
  the step is then used up. With no step left, Undo changes nothing.
- **UNDO-021** A fence deleted since comes back at its old place in the fence list (or at the end if the list got
  shorter), with its items and tabs.
- **UNDO-022** A fence that isn't in the step (made since) gives back the items the step puts in another fence. It is
  removed when that leaves it empty, as with the fence `Move to new fence` made; otherwise it stays with its other
  items. Fences made empty since (New fence), portals and system monitors are left alone.
- **UNDO-023** Items whose file no longer exists are skipped; Windows' special items (`shell:`, such as This PC) are
  always kept.
- **UNDO-024** After an undo, every fence it touched shows its restored items and tabs, a fence it brought back opens
  on the desktop (one that was closed stays closed), and the result is saved to `config.json`.
- **UNDO-025** A fence the undo removed closes, and anything on the desktop the restored fences don't place goes to
  the Desktop fence (DESK). [manual]

## Ctrl+Z and the tray
- **UNDO-030** Ctrl+Z (no other modifier) in a fence undoes the latest step, whichever fence it was made in. [manual]
- **UNDO-031** With nothing to undo, Ctrl+Z plays Windows' beep (A11Y-023 for what screen readers hear). [manual]
- **UNDO-032** The tray menu's `Undo` reads `Undo: <step>` for the step it will undo, and plain `Undo`, disabled,
  when there is none; it is brought up to date each time the menu opens.
- **UNDO-033** Choosing the tray's `Undo` does the same as Ctrl+Z. [manual]
