# Diagnostics and the error log (DIAG)
What About → Copy diagnostics puts on the clipboard for a bug report, how it keeps the user's names out of it, and the
error log Pickets writes.

## Copy diagnostics
- **DIAG-001** About → "Copy diagnostics" copies a plain-text summary to the clipboard and says "Diagnostics copied.
  Paste them into your bug report." and that user and PC names are replaced and fence and file names aren't
  included; if the clipboard can't be used it says "The diagnostics couldn't be copied:" with the reason. [manual]
- **DIAG-002** The summary starts with "Pickets <x.y.z> (<architecture>, <kind>)", the kind being "installed for
  everyone", "installed just for this user" or "portable", then a line each for Windows (with its architecture),
  .NET and the theme ("Theme: <setting> (showing light|dark), high contrast: on|off").
- **DIAG-003** Under "Monitors:" it lists every monitor as "<width>x<height> at <left>,<top>, <scale>%", with
  ", primary" for the primary one.
- **DIAG-004** It counts: fences holding desktop items, portals, system monitors, closed, rolled up, locked and
  fitted fences; items in fences, fences with tabs (two or more), fences with backgrounds and glass fences; profiles,
  rules, and whether auto-organize is on.
- **DIAG-005** A "Settings:" line lists, as on or off: run at startup, desktop taken over, snap, grid, stacks, drag
  whole stack, one open per stack, hover peek, public IP lookup, thumbnails, hide extensions, double-click peek,
  double-click icons, hotkeys (with the four shortcuts) and update checks.
- **DIAG-006** It ends with "Error log (last 40 lines):" and the last 40 lines of the error log, each indented by two
  spaces; "(empty)" when there is no log, and "(couldn't read the log)" when it can't be read.
- **DIAG-007** Fence names and the paths of items in fences are never included.
- **DIAG-008** The user's profile folder (with or without a trailing backslash) becomes `%USERPROFILE%`, the user name
  `<user>` and the PC name `<pc>`, ignoring case, everywhere in the summary, log lines included.
- **DIAG-009** User and PC names are only replaced as whole words: not inside a longer word, and not right after a
  dot, so a short name such as "al" leaves other text alone.

## Error log
- **DIAG-020** Errors are added to `error.log` in the settings folder (`%AppData%\Pickets\error.log`, or
  `<sandbox>\AppData\error.log`).
- **DIAG-021** Each entry is "[yyyy-MM-dd HH:mm:ss] <where>: <the error with its details>" followed by a line of 40
  dashes. Entries are only added, never replaced, and the folder is created if needed.
- **DIAG-022** Writing the log never stops Pickets: if it can't be written, the error is dropped.
- **DIAG-023** An unexpected error on the window thread is logged and Pickets keeps running after saying "Unexpected
  error (UI thread). Details were logged." with the error's message; errors in background work are logged without a
  message. [manual]
