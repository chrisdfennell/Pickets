# Auto-organize, Auto-Import and recent files (ORG)
Pickets can put desktop items into fences for the user: the auto-organize rules send new desktop items (and, on
demand, what is in the Desktop fence) to the fence the first matching rule names, Auto-Import sorts the whole desktop
into Apps, Documents and System fences in one click, and the Recent files fence lists the files opened lately.
Taking over the desktop and the Desktop fence itself are DESK; the welcome dialog is APP; undo is UNDO.

## What a rule matches
- **ORG-001** The rules are checked top to bottom and the first rule that matches an item names its fence; when no
  rule matches, the rules name no fence.
- **ORG-002** "Apps and app shortcuts" matches files ending in `.exe`, `.bat`, `.cmd`, `.ps1`, `.msi`,
  `.appref-ms` or `.url` (any case), and `.lnk` shortcuts whose target ends in `.exe`, `.bat`, `.cmd`, `.ps1`,
  `.msi` or `.appref-ms`; a shortcut to anything else, or one that can't be read, is not an app, and a folder never
  matches, whatever its name.
- **ORG-003** "Folders" matches folders and nothing else.
- **ORG-004** "Files of type…" matches files whose extension is one of the rule's file types, ignoring case; a
  folder never matches, even one named like `Pictures.png`.
- **ORG-005** "Names like…" matches files and folders whose name matches one of the rule's patterns, ignoring
  case; the patterns are read like a portal filter's (PORTAL-050): `invoice*` as typed, `.pdf` as `*.pdf`, a plain
  word anywhere in the name.
- **ORG-006** "Not changed in (days)…" matches files and folders whose last change (last write time) is more than
  the rule's number of days ago; part days count (1.5 days), and an item changed exactly that long ago or later
  doesn't match. A number of days reaching back before the year 1 matches nothing (and never stops the other rules
  from being checked), and an item that no longer exists or can't be read never matches.
- **ORG-007** "Larger than (MB)…" matches files larger than the rule's number times 1,048,576 bytes (a file of
  exactly that size doesn't match; part megabytes count); a folder never matches.
- **ORG-008** A "Not changed in" or "Larger than" rule whose number is 0 or less matches nothing.
- **ORG-009** "Anything else" matches every file and folder.

## Default rules
- **ORG-010** A new configuration has two rules, saved in config.json under `Rules`: "Apps and app shortcuts" to
  the fence `Apps`, then "Anything else" to the fence `Documents`.
- **ORG-011** Auto-organize is off in a new configuration (`Options.AutoOrganize` is false).
- **ORG-012** config.json stores each rule's kind by name (`Executable`, `Folder`, `Extensions`, `NamePattern`,
  `OlderThan`, `LargerThan`, `Any`), its file types (`Extensions`), its patterns (`Pattern`), its number of days or
  MB (`Amount`) and its fence (`TargetFence`).

## The rules dialog
- **ORG-020** Settings → Organizing → Edit rules… opens the dialog "Auto-organize rules" with the saved rules in
  order, numbered from 1, and the box "Auto-organize new desktop items using these rules" checked when
  auto-organize is on.
- **ORG-021** Each rule shows its kind as "Apps and app shortcuts", "Folders", "Files of type…", "Names like…",
  "Not changed in (days)…", "Larger than (MB)…" or "Anything else"; clicking it opens a menu of all seven, in that
  order, with the rule's kind checked, and picking one changes the rule's kind.
- **ORG-022** The value box shows only for "Files of type…", "Names like…", "Not changed in (days)…" and
  "Larger than (MB)…"; its tooltip says "File types, e.g. .png .jpg .gif", "Names, e.g. invoice* screenshot*
  (* = anything)", "Days, e.g. 30 (tip: use “Save & sort Desktop fence now” to apply it to what's already there)"
  and "Size in MB, e.g. 100" (the README's 30 days and 100 MB).
- **ORG-023** A saved rule opens with its file types separated by spaces, its patterns as saved, or its number
  written the way the user's region writes numbers; the other kinds have an empty value.
- **ORG-024** The ▾ button next to a rule's fence opens a menu of the fences that hold desktop items (not portals
  or system monitors), each name once (ignoring case) and in alphabetical order, and picking one puts its name in
  the rule; with no such fence the menu has only the grayed-out entry "(no fences yet — type a name)". Any other
  name can be typed.
- **ORG-025** "Add rule" adds a "Files of type…" rule with an empty value and fence, at the end, but above any
  "Anything else" rules at the end of the list.
- **ORG-026** ↑ and ↓ move a rule one place up or down (the first can't go up, the last can't go down) and ✕
  deletes it; the numbers follow the new order.
- **ORG-027** "Reset to defaults" puts the default rules (ORG-010) into the dialog; nothing is saved until Save.
- **ORG-028** Cancel closes the dialog and changes neither the rules nor the auto-organize setting.
- **ORG-029** The rules dialog shows the Desktop label (DESK-042, DESK-043) in sort instructions and uses the
  display names of Desktop and Auto-Import fences (ORG-069) in the fence menu and existing targets. Picking a
  fence saves its original name. Typing a target saves that text, trimmed, even when it matches a translation.

## Saving the rules
- **ORG-030** Save checks the rules top to bottom and stops at the first problem with a warning titled
  "Auto-organize rules"; the dialog stays open and nothing is saved. A rule whose fence is empty (after trimming
  spaces) gets "Rule N needs a fence to put items in.", N being its number.
- **ORG-031** The file types of a "Files of type…" rule are split at spaces, commas, semicolons and tabs; each is
  lowercased, loses leading `*`, gets a leading dot when it has none, and a lone dot or a repeat is dropped
  (`png, .JPG;gif` is `.png .jpg .gif`). With none left: "Rule N needs at least one file type, like .png or .pdf."
- **ORG-032** A "Names like…" rule keeps its text, trimmed; when it holds no pattern: "Rule N needs at least one
  name, like invoice* or screenshot*."
- **ORG-033** A "Not changed in (days)…" or "Larger than (MB)…" rule needs a number above 0, written the way the
  user's region writes numbers (decimals allowed); otherwise "Rule N needs a number of days, like 30." or
  "Rule N needs a size in MB, like 100."
- **ORG-034** Saved rules keep the dialog's order and store only what their kind uses: file types for "Files of
  type…", the patterns for "Names like…", the number for "Not changed in" and "Larger than", and the fence name
  trimmed.
- **ORG-035** Save writes the rules and the auto-organize box to config.json (`Rules`, `Options.AutoOrganize`).
- **ORG-036** "Save & sort Desktop fence now" saves the same way, then saves the layout as "Before sorting the
  Desktop fence" and re-sorts the Desktop fence (ORG-050).
- **ORG-037** A "Not changed in (days)…" or "Larger than (MB)…" number above 36500, infinity included (`1e400`,
  `∞`), is refused with "Rule N needs a number of days up to 36500." or "Rule N needs a size in MB up to 36500.";
  36500 itself is allowed (the same limit as LAYOUT-028).

## New desktop items
- **ORG-040** With auto-organize on, an item that appears in a desktop folder (created, or renamed into place
  without having been in a fence) goes to the fence the rules name; when no rule matches, it goes to the Desktop
  fence.
- **ORG-041** With auto-organize off, a new desktop item goes to the Desktop fence, whatever the rules say.
- **ORG-042** A rule's fence is found by name, ignoring case, among the fences that hold desktop items (a portal
  or system monitor of that name doesn't count); when there is none, a fence of that name is created at 80, 80,
  420 × 260 and saved in config.json.
- **ORG-043** Before Pickets has taken over the desktop, a new desktop item isn't put in any fence, even with
  auto-organize on (see DESK, which also leaves out items Explorer hides).

## Re-sorting the Desktop fence
- **ORG-050** Re-sorting moves each item of the Desktop fence to the fence the rules name, creating fences as in
  ORG-042; items no rule matches, items whose rule names the Desktop fence itself (ignoring case) and the Windows
  items (This PC, Recycle Bin…) stay.
- **ORG-051** Afterwards a message says "Moved N item(s) out of the Desktop fence into M fence(s).", or "Nothing
  in the Desktop fence matched a rule." when nothing moved.
- **ORG-052** Without a Desktop fence, re-sorting does nothing and says nothing.

## Auto-Import
- **ORG-060** "Auto-import desktop" on the Home page puts every desktop item into a fence: apps (as in ORG-002, never
  a folder, whatever its name) into `Apps` and everything else, folders too, into `Documents`; the user's rules
  aren't used.
- **ORG-061** The Windows items on the desktop (This PC, Recycle Bin…) go into `System`. [manual]
- **ORG-062** A missing fence is created at a fixed place: `Apps` at 80, 80, `Documents` at 520, 80, `System` at
  80, 380; an existing fence of that name (ignoring case) is used where it is, and one closed with ✕ is opened
  again. A fence is only made for a group that has items.
- **ORG-063** Items that were in other fences move out of them.
- **ORG-064** Before importing, the layout is saved as "Before Auto-Import"; afterwards a message says
  "Auto-import complete." with the counts on lines "Apps: a", "Documents: d", "System: s".
- **ORG-065** With no desktop items, it says "No desktop items were found to organize." and changes nothing.
- **ORG-066** When the import fails, it says "Auto-import failed:" and the reason. [manual]
- **ORG-067** "Organize my desktop for me" in the welcome runs the same import: every desktop item ends up in
  Apps, Documents or System and no Desktop fence is made.
- **ORG-068** Only a fence newly created by Auto-Import stores `AutoImportId` equal to its saved English name
  (`Apps`, `Documents` or `System`). Reusing or reopening an existing fence never adds an ID. Rule-created and
  older fences stay unmarked. Layouts and profiles keep the ID.
- **ORG-069** An ordinary fence with a matching Auto-Import ID shows the translated name in its title, Home,
  search, move menus and screen-reader names. Another fence with that name in the current layout (ignoring case,
  including closed fences, portals and monitors) makes it show its English name until the conflict ends. Unknown
  or mismatched IDs have no effect. Saved names and icon ownership do not change.

## Recent files
- **ORG-070** "Recent files" on the Home page adds a folder portal (PORTAL-001) of Windows' Recent folder named
  "Recent files", sorted by date modified (newest first) and shown as a list.
- **ORG-071** Its filter is `*.lnk`, so it shows only the shortcuts to recently opened files and hides the Recent
  folder's subfolders (PORTAL-052), and it shows at most the 30 newest (PORTAL-013); opening a file again moves
  it to the top (PORTAL-011).
