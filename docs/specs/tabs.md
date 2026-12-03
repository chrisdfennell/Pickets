# Tabs (TAB)
A busy fence can be split into tabs. The fence still owns all its items (`ItemPaths` in config.json); its tabs
(`Tabs`, each with a `Name` and the `ItemPaths` it shows) only say which tab each item shows on, and `ActiveTab` is
the one showing. "Saved" means Pickets writes the change to config.json (see CFG).

## Tabs on and off
- **TAB-001** A fence has tabs only when it has two or more; with fewer it shows all its items and no tab strip.
- **TAB-002** Add tab… (fence menu, or the + at the end of the tab strip) asks for a name, filled in with `Tab N` (N
  being the number of tabs plus one, at least 2). The trimmed name becomes a new last tab, which is then shown and
  saved; an empty name or Cancel adds nothing.
- **TAB-003** The first tab added to a fence without tabs comes with a first tab named `Main` that keeps every item
  the fence already had.
- **TAB-004** Folder portals never have tabs: Add tab… isn't in their fence menu and does nothing there, tabs a
  portal has in config.json don't show, and tidying them (TAB-013) drops them.

## Which items show
- **TAB-010** Each item shows on exactly one tab: the first tab after the first one that lists it (ignoring case), or
  else the first tab, which shows every item not listed on another tab.
- **TAB-011** Only the items of the tab that is showing appear in the fence.
- **TAB-012** Items added to a fence with tabs land on the tab that is showing.
- **TAB-013** When a fence opens, its tabs are tidied: entries for items the fence doesn't own and second listings of
  an item are dropped, tabs switch off below two, and `ActiveTab` is kept in range.
- **TAB-014** An item renamed on disk stays on its tab; an item that leaves the fence leaves its tab too.

## Switching tabs
- **TAB-020** Clicking a tab shows it and saves `ActiveTab`; the tab that is showing has its name in semi-bold.
- **TAB-021** Ctrl+Tab shows the next tab and Ctrl+Shift+Tab the previous one, wrapping around at the ends.
- **TAB-022** The tab strip shows only while the fence has tabs and its body shows: it is hidden while the fence is
  rolled up.

## Moving items to a tab
- **TAB-030** Tiles dropped on a tab move to that tab; tiles from another fence move into this fence first. The undo
  step is called `Move N items to “<tab>”` (`Move 1 item` for one).
- **TAB-031** Items moved to a tab of a fence with Move to fence… (see ITEM) move into that fence, onto that tab.
- **TAB-032** Moving items to a tab takes them off any other tab; moving them to the first tab only takes them off
  the others.

## Renaming and deleting tabs
- **TAB-040** Right-clicking a tab offers Rename tab…, which asks for a name filled in with the tab's name; the
  trimmed name is saved, and an empty name or Cancel changes nothing.
- **TAB-041** Every tab but the first also offers `Delete tab (items move to the first tab)`; the first tab can't be
  deleted.
- **TAB-042** Deleting a tab moves its items to the first tab and removes nothing from the fence; when the tab that
  was showing is the deleted one or comes after it, the one before it shows instead. With one tab left, tabs switch
  off.
- **TAB-043** Delete tab asks `Delete the tab “<name>”?`, naming the first tab its items move to and saying nothing is
  deleted from the desktop; only OK deletes the tab. [manual]
