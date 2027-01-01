# Items in a fence (ITEM)
The tiles inside an ordinary fence: which desktop items it shows and in which order, how tiles are selected, dragged,
moved to other fences, renamed, deleted and opened, the right-click menus, the keyboard inside a fence, the details
on hover and in list view, and where tile icons and thumbnails come from. An ordinary fence is any fence that isn't a
folder portal (PORTAL) or a system monitor (MON); the lasso across fences on the desktop is DESK, tabs are TAB.

## Which items a fence shows
- **ITEM-001** An ordinary fence shows one tile per path in its saved `ItemPaths` (config.json), skipping blank
  paths; with tabs, only the items of the active tab show (see TAB).
- **ITEM-002** A tile's label is the item's desktop name: the file or folder name, `.lnk` and `.url` shortcuts
  without their extension, and special items (`shell:::{CLSID}`, such as This PC) by their Windows name.
- **ITEM-003** With Settings → Hide file extensions on (`HideFileExtensions`, off by default) file labels also lose
  their extension; folders and special items keep their full names.
- **ITEM-004** Adding items to a fence skips blank paths and paths the fence already holds (ignoring case), saves
  the fence, and puts each new item on the tab that is showing; a system monitor never takes items.
- **ITEM-005** A fence holds a path at most once and recognizes it whatever its case; removing a path takes it off
  the fence and every tab of it (ignoring case) and saves; removing a path the fence doesn't hold changes nothing.
- **ITEM-006** New tiles show at once, without an icon; the icon (or thumbnail) and the list-view details are
  loaded on a background thread and fill in afterwards.
- **ITEM-007** An ordinary fence with no items says "Drag items here" while it is open.
- **ITEM-008** In icon view a tile's label wraps onto at most two lines of 15 px each, shown in full; a name that
  needs more is cut at the end of the second line with "…".

## Sort order
- **ITEM-010** The fence menu's Sort by offers Name, Type, Date modified, Size and Manual; the choice is saved per
  fence (`Sort` in config.json, Name by default), re-sorts the tiles at once, and is ticked in the menu.
- **ITEM-011** Name sorts by file name, ignoring case.
- **ITEM-012** Type sorts by extension, then by file name, both ignoring case.
- **ITEM-013** Date modified puts the most recently changed item first.
- **ITEM-014** Size puts the largest item first; folders count as size 0.
- **ITEM-015** Manual keeps the saved order of `ItemPaths`.

## Custom order by dragging
- **ITEM-020** Tiles dragged within their own fence and dropped on a tile move to just before it (to the end when
  dropped on empty space), keeping their order among themselves; the fence switches to Manual sort and saves the
  new order in `ItemPaths`.
- **ITEM-021** The new order starts from the order on screen followed by the fence's items on other tabs, so
  rearranging a fence sorted another way keeps what the user saw.
- **ITEM-022** Dropping dragged tiles onto one of themselves changes nothing.
- **ITEM-023** A rearrange is one undo step named "Rearrange items", and the moved tiles stay selected.
- **ITEM-024** In a fence whose tiles are centered (STYLE-064), tiles dropped in the empty room to the left of a row
  move to just before that row's first tile; dropped on any other empty space they go to the end (ITEM-020).

## Selection
- **ITEM-030** A click on a tile selects only that tile and clears the selection in every other fence.
- **ITEM-031** Ctrl+click adds a tile to the selection or takes it out, leaving the rest selected.
- **ITEM-032** A click on a tile that is part of a selection of several keeps the selection while the button is
  down, so the whole selection can be dragged; releasing without dragging leaves only that tile selected.
- **ITEM-033** Dragging on empty space inside a fence draws a rubber band that selects every tile it touches;
  without Ctrl it starts a new selection (clearing every other fence's), with Ctrl it adds to the selection.
- **ITEM-034** Right-clicking a tile that isn't selected selects only it; right-clicking a selected tile keeps the
  selection, so the menu acts on all of it.
- **ITEM-035** Closing a fence clears its selection, so a closed fence's items never ride along with Delete or
  Enter in another fence.
- **ITEM-036** Selecting a tile through UI Automation (a screen reader) selects only that tile in its fence;
  adding or removing it changes only that tile (names and positions: see A11Y).
- **ITEM-037** Pressing or dragging a fence's scrollbar (its arrows, track or thumb) only scrolls: the selection in
  every fence stays as it was and no rubber band starts.

## Drag and drop
- **ITEM-040** Dragging a tile past the system's drag distance drags the whole selection (a tile that wasn't
  selected becomes the only selection first), as Pickets items and, for real files, as files for Explorer, email
  and other apps; special items (This PC…) are not offered to other apps as files. [manual]
- **ITEM-041** Over an ordinary fence, tiles from a fence show the move cursor and files from elsewhere the copy
  cursor; anything else can't be dropped.
- **ITEM-042** Tiles from another ordinary fence dropped on a fence move into it: they leave every other fence and
  the change is saved (tiles from a portal count as files from elsewhere).
- **ITEM-043** Files dropped from Explorer that are already on the desktop (the user's or the public desktop
  folder) join the fence as they are, like tiles from another fence; special items count as on the desktop.
- **ITEM-044** Files dropped from anywhere else open a menu at the drop point: `Move “name” to the desktop` for one
  file (curly quotes, as everywhere in Pickets) or "Move N files to the desktop" for several, "Create a shortcut on
  the desktop" and "Cancel".
- **ITEM-045** Move to the desktop moves each dropped file into the user's desktop folder and adds it to the
  fence; dropped folders are not moved.
- **ITEM-046** Create a shortcut puts a shortcut named after the item on the user's desktop, pointing at the item
  where it is (folders too), and adds it to the fence: a file's name without its extension plus `.lnk` ("Report.pdf"
  gives "Report.lnk"), a folder's whole name, dots included ("Project.Alpha.lnk", "v1.2.lnk").
- **ITEM-047** A dropped item never overwrites or takes over something already on the desktop: it gets the first
  free name, "Notes.lnk", "Notes (2).lnk", "Notes (3).lnk" and so on (folders "Report (2)").
- **ITEM-048** An item that can't be moved or linked is skipped; the other dropped items still go.
- **ITEM-049** When the drop holds folders, the menu shows the grayed-out line "Folders can't be moved onto the
  desktop: use Create a shortcut" under the Move entry, and Move counts and moves only the files; with only folders
  there is no Move entry.

## Move to fence
- **ITEM-050** Move to fence… shows a menu at the mouse: this fence's other tabs ("This fence › Tab"), then every
  other ordinary fence sorted by name (ignoring case), a closed one marked " (closed)" and one with tabs as a
  submenu of its tabs, then "New fence…".
- **ITEM-051** Picking a fence moves the items into it the way a drop does (ITEM-042); picking a tab moves them
  into that fence and onto that tab; one undo step named "Move N items to “Fence”" (or "“Tab”").
- **ITEM-052** Move to new fence (and New fence… in the Move to fence menu) hands the selection, or the
  right-clicked tile, to a new fence.
- **ITEM-053** The new fence is named "Fence N" with the first number no fence has (ignoring case), sits 16 px
  to the right of the source fence at the same top, is 380 × 240, holds the items (they leave every other fence),
  and asks for a name at once; one undo step named "Move N items to a new fence" ("Move 1 item to a new fence").

## Remove from fence
- **ITEM-060** Remove from fence is offered only in ordinary fences other than the Desktop fence (the catch-all,
  matched by name ignoring case), and only for a selection.
- **ITEM-061** Remove from fence hands the selected items of every shown ordinary fence except the Desktop fence
  back to the Desktop fence (creating it if needed); nothing on disk changes; one undo step named "Remove from
  fence".

## Right-click menus
- **ITEM-070** Right-clicking tiles shows Windows' own menu for the selection (Open with, Send to, Properties,
  entries other apps add; Shift adds the extended entries), in Pickets' light or dark theme, with Pickets' entries
  on top: "Quick Look" (Space), in ordinary fences "Move to fence…" and "Move to new fence", and "Remove from
  fence" when ITEM-060 allows. Its Rename opens Pickets' rename (ITEM-080); when Windows' menu can't be built,
  Pickets' own menu (ITEM-071) shows instead. [manual]
- **ITEM-071** A selection with a special item (This PC…) gets Pickets' own menu instead (as does one whose
  Windows menu can't be built, ITEM-070): Open, Quick Look (Space), Open file location, Move to fence…, Move to new
  fence, Remove from fence, Delete (Recycle Bin).
- **ITEM-072** In Pickets' own menu, Move to fence… and Move to new fence show only in ordinary fences, and Remove
  from fence only where ITEM-060 allows.
- **ITEM-073** Open file location opens the item's folder in Explorer and does nothing for special items. [manual]
- **ITEM-074** Windows' menu (ITEM-070) is built, shown and carried out on a thread and window of its own, so a menu
  entry of another program that never answers doesn't hold up the fences. Without a menu after 5 seconds Pickets' own
  (ITEM-071) shows instead, the late one never does, and until that entry is back Pickets' own menu shows at once. A
  newer right-click replaces an older one. When the menu closes, the fence has the keyboard again.

## Rename
- **ITEM-080** F2 with exactly one tile selected renames that item's real file or folder (with none or several
  selected, F2 renames the fence, see FENCE).
- **ITEM-081** The Rename dialog ("New name:") starts with the current name; `.lnk` and `.url` shortcuts show it
  without the extension and keep their extension when renamed.
- **ITEM-082** An empty name or the unchanged name renames nothing; a name with any of `\ / : * ? " < > |` shows
  "A name can't contain any of these characters" and renames nothing.
- **ITEM-083** When another item already has the new name, "There's already an item called “name” there." shows
  and nothing is renamed; a change of case only is renamed.
- **ITEM-084** A renamed item stays in its fence, at the same position and on the same tab, under its new path,
  and the fence is saved.
- **ITEM-085** When the file can't be renamed, the fence keeps the old path and "The item couldn't be renamed:"
  shows with the reason.
- **ITEM-086** Special items (This PC…) can't be renamed: nothing happens.
- **ITEM-087** A desktop item renamed outside Pickets (in Explorer) stays in its fence under its new name, once
  things settle 2 seconds after the last change.
- **ITEM-088** A document saved the way Office does (the original renamed to a temporary name, the new version
  renamed into its place, the old copy deleted) stays in its fence and doesn't move to the Desktop fence.

## Delete
- **ITEM-090** Delete (the key, or Delete (Recycle Bin) in Pickets' own menu) deletes the selected items of every
  shown fence after one confirmation: "Move the selected item to the Recycle Bin?" or "Move N selected items to the
  Recycle Bin?", saying it deletes the actual files from the computer, not just from the fence; No is the default.
- **ITEM-091** When any shown fence could remove its selection instead (ITEM-060), the confirmation adds: "To only
  take items out of a fence, right-click and choose “Remove from fence” instead."
- **ITEM-092** Files and folders go to the Recycle Bin, where they can be restored, with no second confirmation;
  on a drive without a Recycle Bin, Windows asks before deleting for good. [manual]
- **ITEM-093** A deleted item leaves its fence and the fence's saved list; a special item (This PC…) is only taken
  out of the fence, never deleted; an item that is already gone counts as deleted.
- **ITEM-094** Items that couldn't be deleted stay in their fence and are listed afterwards under "These items
  couldn't be deleted (they may be in use, need admin rights, or the delete was canceled):", at most 10 names and
  then "…and N more".

## Open, Open all, Close all
- **ITEM-100** Enter opens the selected items of every shown fence.
- **ITEM-101** A double-click opens the tile; files and folders open the way Explorer opens them, special items
  open through Explorer. [manual]
- **ITEM-102** Opening an item that no longer exists does nothing and shows no error.
- **ITEM-103** Open all (fence menu) is offered in ordinary fences with items, reads "Open all in “Tab”" with
  tabs, and opens every item of the fence or the tab showing; with more than 8 items it asks first, with 8 or
  fewer it doesn't.
- **ITEM-104** Close all is offered with Open all, reads "Close all in “Tab”" with tabs, and only looks at app
  tiles: `.exe` files and shortcuts to `.exe` files. Documents, folders, special items, shortcuts to anything else,
  `explorer.exe` and Pickets itself are never closed.
- **ITEM-105** Close all matches tiles to running apps by full program path (ignoring case, environment variables
  expanded): one entry per program, named after the first tile that starts it, in tile order; programs without an
  open window are left out.
- **ITEM-106** With none of the apps running Close all closes nothing and says so.
- **ITEM-107** Otherwise Close all asks "Close <name>?" or "Close these N apps?", lists them, and says apps with
  unsaved work will ask to save it first; OK asks each of the apps' windows to close, as clicking its X does
  (nothing is force-closed). Only visible, titled, unowned, non-tool, non-cloaked windows count, and apps Pickets
  may not inspect are skipped. [manual]
- **ITEM-108** Open all's question reads "Open all N items?" and Cancel opens nothing; Close all with nothing
  running says "None of the apps in this fence are running." [manual]
- **ITEM-109** Opening an item never holds up the fences, also when its target is on a network drive that is
  away. [manual]

## Keyboard in a fence
- **ITEM-110** Right and Left move to the next and previous tile, Down and Up by one row (the number of tiles
  across; one in list view), stopping at the first and last tile; with no current tile any arrow goes to the
  first.
- **ITEM-111** Home goes to the first tile, End to the last.
- **ITEM-112** Typing a letter or digit goes to the next tile whose name starts with it (ignoring case), wrapping
  around; with no such tile nothing changes.
- **ITEM-113** The tile moved to becomes the only selection (clearing other fences'); with Shift it is added to the
  selection.
- **ITEM-114** Ctrl+A selects every tile in the fence.
- **ITEM-115** Esc clears the selection in every fence (and ends fences in front, FIND-042).
- **ITEM-116** Delete starts the delete (ITEM-090), Enter opens (ITEM-100), F2 renames (ITEM-080), Space opens
  Quick Look (FIND-020); in a system monitor Delete and Enter do nothing to items.
- **ITEM-117** Arrow keys and letters with Ctrl or Alt held don't move the keyboard's place in the fence.
- **ITEM-118** Activating a fence (clicking it, F6, after an undo) with nothing selected puts keyboard focus in
  the fence without making any tile current: the first arrow goes to the first tile (ITEM-110) and Space opens
  nothing (FIND-020). With a tile selected, that tile becomes current.

## Details
- **ITEM-120** Resting the mouse on a tile shows its full name, then its type, size, modified date and folder on
  separate lines (as in Quick Look, FIND-022), or "Windows item" for special items; the tooltip stays up to 60
  seconds.
- **ITEM-121** In list view each row shows the size and date: "12 KB · 2:41 PM" for today, "3.4 MB · Mar 3" for
  this year, "Mar 3, 2024" before; folders show only the date; special and missing items show nothing.
- **ITEM-122** Sizes read the same in list view, the tooltip and Quick Look: "1 byte", "N bytes" below 1 KB (with
  thousands separators, "1,023 bytes"), whole KB (at least 1) below 1 MB, and MB or GB with at most one decimal
  ("3.4 MB", "2 GB").

## Icons and thumbnails
- **ITEM-130** With Show thumbnails on (`ShowThumbnails`, on by default), pictures and videos (`.jpg .jpeg .png
  .gif .bmp .webp .tif .tiff .heic .heif .ico .svg .mp4 .mov .m4v .mkv .avi .wmv .webm`) show Windows' own
  thumbnail; other items, special items, and pictures without a thumbnail show their icon.
- **ITEM-131** A thumbnail is only a thumbnail: asking for one of a file Windows has no thumbnail for gives none,
  so the tile falls back to the icon.
- **ITEM-132** Files and folders get their Windows icon; a file that doesn't exist (yet) gets the icon of its
  type; special items (`::{CLSID}`) get that item's own icon; an empty path gets none.
- **ITEM-133** A shortcut shows the icon stored in it (environment variables in its path expanded), else its
  target's icon, else the shortcut's own.
- **ITEM-134** Shortcuts that point at each other still get an icon, and getting it ends.
- **ITEM-135** Thumbnails keep their transparency and are shown the right way up. [manual]
- **ITEM-136** All fences together load icons, thumbnails and details on at most three background threads. A fence that
  asks again drops what was left of its earlier list, the fences take turns, and clicks and keys come before arriving
  icons.
- **ITEM-137** An item whose icon takes longer than about 10 seconds is given up until Pickets restarts, and written to
  the error log; the other icons still load. After three such items no new threads are started for icons.
- **ITEM-138** Items that leave a fence together (moved to another fence, or their files deleted) take it one redraw
  and one save, however many there are.
- **ITEM-139** Getting an icon never loads other programs' icon-overlay plug-ins (the marks cloud drives put on files)
  into Pickets, for files, folders, shortcuts and web links alike.

## Shortcuts and system items
- **ITEM-144** Items whose icons load at the same moment each get their own: while Windows is still fetching one, Pickets asks again
  for up to 5 seconds rather than show a blank page or nothing.
- **ITEM-140** Add System Shortcuts in an ordinary fence adds This PC, Control Panel, Network and Recycle Bin as
  tiles, the way a drop does (ITEM-042), and says so.
- **ITEM-141** In a folder portal, Add System Shortcuts creates "This PC.lnk", "Control Panel.lnk", "Network.lnk",
  "Recycle Bin.lnk" and a shortcut to the user's home folder named after it in the folder the portal is showing (a
  subfolder while browsing, PORTAL-030), skipping any that already exist, and says how many it added; a folder that
  doesn't exist is never created (PORTAL-024).
- **ITEM-142** A shortcut Pickets creates to a file or folder stores its target; one to a shell name (`shell:` or
  `::{CLSID}`) stores the shell item itself, and reading the target of such a shortcut gives none.
- **ITEM-143** Add System Shortcuts says "Added system items to this fence." in a fence and "Added N system
  shortcut(s)." in a portal. [manual]

## The worker thread
- **ITEM-150** A serial worker runs its work one item at a time, in order, on its own background thread; an
  exception comes back to the caller and the worker carries on (used by the system monitor, see MON).
- **ITEM-151** When an item takes longer than the worker's timeout (waiting included), the caller gets "not done"
  at the timeout, the worker stays stalled for good, later work gets "not done" at once and never runs, and the
  stall is reported once.
- **ITEM-152** A worker that recovers (the one for Explorer, DESK-018) works again as soon as the stuck item comes back;
  work whose caller had given up by then never runs.
