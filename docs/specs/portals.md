# Folder portals (PORTAL)
A folder portal is a fence that shows the live contents of any folder instead of desktop items: local folders, USB
drives and network shares. The user can browse into its subfolders, point it at another folder and filter what it
shows. A folder that can't be reached shows as unavailable and comes back by itself. Tabs are TAB's (a portal has
none), opening, renaming and recycling tiles are ITEM's, layouts that carry portals are LAYOUT's.

## Making a portal
- **PORTAL-001** "New folder portal" (Home page), "New Folder Portal…" (tray menu) and the right-drag menu ask for a
  folder with the dialog "Choose a folder to mirror as a Portal"; canceling adds nothing. [manual]
- **PORTAL-002** A new portal is named after its folder (Recent files: "Recent files"); when a fence, portal or
  monitor already has that name (ignoring case) it becomes "<name> (2)", "<name> (3)" and so on.
- **PORTAL-003** A new portal is 440 × 320 and is saved in config.json with `IsPortal` true and its folder in
  `FolderPath`.
- **PORTAL-004** A new portal opens near the mouse pointer; one made from a box drawn by right-dragging fills that
  box, at least 160 × 120. [manual]

## What a portal shows
- **PORTAL-010** A portal shows the folders and files directly in its folder, folders first in every sort order;
  files ending in `.tmp` are left out. Its title is "🗁 " and its name, and the title's tooltip is the folder's
  path.
- **PORTAL-011** The portal follows the folder: an item created, deleted or renamed there shows up or goes away
  300 ms after the last change; a change inside a file reloads the portal only when it is sorted by date modified,
  so the newest stays on top.
- **PORTAL-012** An empty portal says "This folder is empty", or "Nothing matches the filter" while a filter is
  set (PORTAL-055); an unavailable portal shows neither.
- **PORTAL-013** A portal with a limit (`PortalMaxItems` above 0) shows only that many items, the first ones after
  sorting.
- **PORTAL-014** The Pickets window's Home list describes a portal as "Folder portal · N items · <folder>" ("1
  item" for one), counting the tiles it shows.
- **PORTAL-015** A portal watches its folder with a 64 KB buffer (as the desktop does, DESK-063); when the watcher
  still misses changes (more at once than the buffer holds, as when unzipping or syncing many files) and the folder
  is still there, the portal watches again and reloads the folder it shows 300 ms later, so its list is never left
  stale. A folder that is gone by then turns it unavailable (PORTAL-022).

## Unreachable folders
- **PORTAL-020** When the folder doesn't exist or can't be read, the portal shows no tiles, its title ends in
  " (unavailable)" and its tooltip says "This folder can't be reached:", the folder's path, and "It shows up again
  by itself once the drive is connected (or the folder is back)."; the folder is never created.
- **PORTAL-021** An unavailable portal checks every 5 seconds (the README's "every few seconds"), off the window's
  thread, whether the folder is back, and then shows it again: the subfolder it was showing, or the portal's own
  folder when that subfolder is gone.
- **PORTAL-022** A folder that goes away while it is shown (deleted, its drive unplugged, its share dropped) turns
  the portal unavailable.
- **PORTAL-023** Portals of USB drives and network shares go unavailable when the drive or share goes away and
  come back with it. [manual]
- **PORTAL-024** On an unavailable portal, Add System Shortcuts in the fence menu is grayed out; run anyway (the
  folder went away while the menu was open) it creates nothing, the folder included, and says "This folder can't be
  reached, so no shortcuts were added." When the shortcuts can't be written (no access, a read-only drive) it says
  "The system shortcuts couldn't be added." and the reason.

## Browsing subfolders
- **PORTAL-030** Opening a folder tile (double-click or Enter) shows that folder inside the portal; the folder
  shown isn't saved, so a portal always reopens at its own folder.
- **PORTAL-031** Ctrl+double-click on a folder tile opens it in Explorer instead. [manual]
- **PORTAL-032** Below its own folder, a bar under the title shows a back button and breadcrumbs: the portal's
  name, then each folder down to the one shown, separated by "›"; the last one is bold, and clicking any other one
  shows that folder. At its own folder, and while the portal is rolled up, the bar is hidden.
- **PORTAL-033** The back button (‹) and Backspace go up one folder; at the portal's own folder they do nothing,
  so browsing never leaves it.
- **PORTAL-034** "Open Folder" in the fence menu opens the folder the portal is showing. [manual]
- **PORTAL-035** Alt+Left goes up one folder too. [manual]

## Pointing it at another folder
- **PORTAL-040** "Change folder…" and "Filter…" are in the fence menu of portals only.
- **PORTAL-041** "Change folder…" asks for a folder with the dialog "Choose the folder this portal shows",
  starting at the portal's folder when it exists. [manual]
- **PORTAL-042** Pointing a portal at another folder shows that folder (also when the portal was unavailable) and
  saves it as `FolderPath`; a portal still named after its old folder (ignoring case) takes the new folder's name,
  one the user renamed keeps its name. A folder that doesn't exist changes nothing.
- **PORTAL-043** Dropping a single folder on a portal opens a menu with "Show “<folder name>” in this portal",
  which points the portal at it, and Cancel.
- **PORTAL-044** Dropping files on a portal copies them into the folder it shows, never over a file: a name that is
  already there gets the first free name, "b (2).txt", "b (3).txt" and so on (as desktop drops do, ITEM-047).
  Folders dropped together with other items are skipped, and so are files already in that folder (PORTAL-045).
- **PORTAL-045** A drop that would only put a portal's files back where they are does nothing: tiles dragged inside
  their own portal and released there (no copy, no menu), and files dropped from the folder the portal shows; over
  the portal such a drag shows no copy cursor. In a drop that mixes them, only the files from elsewhere are copied.

## Filter
- **PORTAL-050** Filter patterns are split at semicolons, commas and spaces; `.pdf` means `*.pdf`, a word without
  `*` or `?` matches anywhere in the name (`invoice` is `*invoice*`), and a pattern with wildcards is kept as typed.
- **PORTAL-051** A repeated pattern is dropped, ignoring case (`.pdf *.PDF` is just `*.pdf`); blank text gives no
  patterns.
- **PORTAL-052** With patterns, a portal shows the files whose name matches any of them, ignoring case, and hides
  every folder.
- **PORTAL-053** With "Changed within N days", a portal hides files and folders last changed more than N days ago.
- **PORTAL-054** A portal with an age limit checks again every 15 minutes, so items drop out as they get older
  without any change in the folder.
- **PORTAL-055** A filter is set when it has at least one pattern or an age limit above 0; with neither, the
  portal shows everything.
- **PORTAL-056** While a filter is set, the title's tooltip adds "Showing: " and the filter: the patterns joined by
  ", ", then " · " and the age ("*.pdf, *.docx · Last 7 days").

## The filter dialog
- **PORTAL-060** "Filter…" opens the dialog "Filter portal" with the portal's patterns in "File names" and its age
  in "Changed within".
- **PORTAL-061** "Changed within" offers, in this order: Any time, Last 24 hours, Last 7 days, Last 30 days,
  Last 90 days and Last year (1, 7, 30, 90 and 365 days); another saved number of days reads "Last N days", and 0
  or less reads "Any time".
- **PORTAL-062** "Show everything" empties the names and sets Any time.
- **PORTAL-063** Save applies the filter to the folder shown at once and saves it in config.json: the names
  trimmed in `PortalFilter` (none when blank) and the days in `PortalMaxAgeDays` (none for Any time). Cancel
  changes nothing.

## Compared with a fence
- **PORTAL-070** A portal never has tabs, even when config.json lists some, and its fence menu has no "Add tab…"
  (see TAB).
- **PORTAL-071** A portal's tiles have no "Move to fence…", "Move to new fence" or "Remove from fence"; a portal
  takes no items from fences, and its fence menu has no "Open all" or "Close all".
- **PORTAL-072** A portal is never where the rules or Auto-Import put items: when a portal has the name of the
  fence they want, a fence of that name is made next to it (ORG-042).
- **PORTAL-073** Deleting a portal asks "Remove the portal “<name>”?", says the folder is not deleted, and only
  removes the fence: the folder and its contents stay.
