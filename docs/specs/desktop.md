# The desktop (DESK)
How Pickets uses the Windows desktop. It leaves the desktop alone until desktop items are first put in a fence;
from then on every desktop item shows in exactly one fence, Windows' own desktop icons are hidden, and quitting
brings them back. It also watches the desktop for gestures (right-drag, lasso, double-click) and for Show desktop,
and keeps fences in the desktop layer, sharp on every monitor.

## Taking over the desktop
- **DESK-001** A first start (no config.json and no config.json.bak) leaves the desktop alone, even with items on
  it: no Desktop fence appears, and config.json is saved with no fences and `DesktopTakenOver` false.
- **DESK-002** Whether Pickets has taken over the desktop is saved in config.json as `Options.DesktopTakenOver`. A
  saved true or false wins over what the fences hold: with false, a fence holding desktop items brings no Desktop
  fence, and the false stays saved.
- **DESK-003** A config without `DesktopTakenOver` (from before it existed) counts as taken over exactly when a
  fence for desktop items has at least one item; empty fences, folder portals and system monitors don't count.
- **DESK-004** Pickets takes over the first time a fence holds desktop items after Auto-Import (the welcome's
  "Organize my desktop for me" too), dragging items into a fence, restoring a layout or switching profiles: it saves
  `DesktopTakenOver` true, puts every desktop item no fence holds into the Desktop fence (DESK-040) and hides
  Windows' own desktop icons (DESK-010). Items in a folder portal or system monitor never start it.
- **DESK-005** Until the takeover, a file that appears on the desktop goes into no fence.
- **DESK-006** Settings → Start over → "Delete all fences…" (after OK) gives the desktop back: every fence and
  portal goes, `DesktopTakenOver` is saved false and the icons Pickets hid are shown again; nothing is taken over
  until items are put in a fence again.

## Windows' own desktop icons
- **DESK-010** While Pickets has taken over, Windows' own desktop icons are hidden, at start and at the takeover, and
  everything shows in fences instead. Pickets hides only the window the icons are in and never turns Explorer's own
  View → Show desktop icons (`HideIcons`) off, so Explorer shows the icons again by itself at the next sign-in or when
  it restarts, whatever became of Pickets: closed, killed, crashed, the power gone, its folder deleted.
- **DESK-011** Quitting Pickets shows the icons it hid again, also when Explorer's `HideIcons` was turned on while
  Pickets hid them. Icons that were already off in Explorer before Pickets hid any (DESK-015) stay off.
- **DESK-012** The icons also come back when Pickets ends through an unhandled error or `Environment.Exit`. After
  Pickets is killed they come back with the next quit of Pickets, with `--restore-icons`, or at the latest at the next
  sign-in (DESK-010). A copy that only hands over to the running one, or that runs `--restore-icons`, never restores
  them on its own exit. [manual]
- **DESK-013** The Home page's "Show desktop icons" button and the tray menu's "Toggle Desktop Icons" show or hide
  Windows' own desktop icons behind the fences. [manual]
- **DESK-014** config.json notes who hid the icons in `Options.DesktopIconsHidden`: true is saved before Pickets hides
  them, false once quitting (or Delete all fences) has shown them again; false too when they were already off in
  Explorer.
- **DESK-015** Icons that are off in Explorer (`HideIcons` = 1) when Pickets starts or takes over are left alone, and
  so is the setting, when the note is false or Pickets takes over only now. When the note is true, or there is none and
  the desktop was already taken over (a version up to 1.19.1 was killed), Explorer first gets its icons back
  (DESK-027); then Pickets hides them its own way.
- **DESK-016** When Explorer makes a new icon window (it restarted, or Pickets started first at sign-in), Pickets hides
  that one too, within 2 seconds, and again if Explorer shows it within its first 10 seconds. Icons brought back later
  in the same window (with Explorer's own menu) stay.
- **DESK-017** When Pickets' windows haven't responded for 30 seconds, the icons are shown, so a frozen Pickets never
  keeps the desktop empty; they are hidden again once it responds. Time the PC slept doesn't count.
- **DESK-018** Everything Pickets asks Explorer (hiding and showing icons, whether a press is on an icon, whether a
  fullscreen app is in front) runs on one background thread. The fences never wait for the answer: without one after 5
  seconds it counts as not done, nothing more is asked until Explorer is back, and then it works again. Starting waits
  at most 1.5 seconds for it and quitting at most 3.

## Restoring the icons after a crash
- **DESK-020** `Pickets.exe --restore-icons` (or `/restore-icons`, or `--show-icons` or `/show-icons`, in any upper or
  lower case) only tries to bring
  the desktop icons back, says how it went in a box titled "Pickets" and quits: no fences, no welcome, no
  config.json written. When it couldn't, it says "Pickets couldn't bring your desktop icons back by itself." and
  "Right-click an empty spot on the desktop and choose View → Show desktop icons." as a warning.
- **DESK-021** When the icons are showing afterwards, it says "Your desktop icons are back." [manual]
- **DESK-022** In a sandbox (`PICKETS_SANDBOX`), `--restore-icons` leaves the real desktop alone and says it couldn't
  bring the icons back.
- **DESK-023** While a Pickets that answers is running, `--restore-icons` leaves the icons alone and says "Pickets is
  running. While it runs, your desktop items show inside fences instead of as desktop icons." and "To get your normal
  desktop back, exit Pickets from its tray icon."; the running copy keeps running. A running copy too old to answer
  (before 1.16.3) counts as answering.
- **DESK-024** When the running copy doesn't answer within 5 seconds (hung, or left behind after Windows couldn't
  end it), both `--restore-icons` and a plain start say "Another copy of Pickets is stuck and isn't responding. If
  Task Manager can't end it either, restart Windows before starting Pickets again.", then try to bring the icons
  back and add the result (DESK-020), as a warning, and quit without starting fences.
- **DESK-025** The installer's Start menu has a "Pickets - Restore desktop icons" shortcut that starts the installed
  Pickets.exe with `--restore-icons` (see updates.md for the installers).
- **DESK-026** `--restore-icons` works without config.json and whatever is in it, and a second run changes nothing.
- **DESK-027** To give Explorer its icons back, Pickets sends Explorer's own "Show desktop icons" command, only while
  the icons are really hidden and at most twice (when only their window was hidden, the first turns Explorer's setting
  off and the second on), and doesn't send it to an Explorer that isn't answering. At the end the icons show and
  `HideIcons` isn't 1; anything else counts as not brought back.

## Which items are on the desktop
- **DESK-030** The desktop's items are the files and folders directly in the user's Desktop folder and the Public
  Desktop folder (in a sandbox only `<sandbox>\Desktop`), folders first; a desktop folder that doesn't exist has
  none.
- **DESK-031** Only what Explorer itself shows counts: hidden items only with View → Show hidden items on, items that
  are hidden and system (desktop.ini, Thumbs.db) only when protected operating system files are shown too, `.tmp`
  files never (any case); a system file that isn't hidden counts. An item that's gone counts as not shown.
- **DESK-032** Explorer's two settings are read from `HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced`
  each time: `Hidden` = 1 shows hidden items, `ShowSuperHidden` = 1 shows protected system files; any other or a
  missing value means off.
- **DESK-033** Windows' special desktop icons are items too when Windows shows them on the desktop: This PC, User's
  Files, Network, Recycle Bin and Control Panel, as `shell:::{CLSID}` items. Each shows when its value under
  `HideDesktopIcons\NewStartPanel` is 0; without a value only the Recycle Bin shows. A sandbox desktop has none.
- **DESK-034** Tiles are labeled like the desktop: shortcuts (`.lnk`, `.url`, any case) without their extension, other
  files with it, folders by their whole name, special icons by their English name.
- **DESK-035** A path counts as a desktop item when it's directly in one of the desktop folders (any case, not in a
  subfolder) or is a `shell:` item; an empty path doesn't.
- **DESK-036** Fences from old configs that list items by name (`IconNames`) get them as paths at start: a special
  icon's name (any case) gives its `shell:` item, the user's account name gives the profile folder, otherwise a
  folder, a file, or the first file with that name plus an extension in a desktop folder; names that match nothing
  are dropped, and `IconNames` is emptied.

## The Desktop fence
- **DESK-040** Once taken over, each desktop item shows in exactly one fence: at start, after the desktop is checked
  again, and after a layout or profile change, every desktop item no fence holds goes into the fence named "Desktop"
  (in any case; folder portals and system monitors never count), and an item another fence holds isn't shown there
  too.
- **DESK-041** A Desktop fence that's needed and doesn't exist is created at 80, 80, 420 × 260. With nothing to put
  in it, it's created (empty) only when there's no fence for desktop items at all; when other fences hold
  everything, there's no Desktop fence.
- **DESK-042** The ordinary Desktop fence uses its translated label (桌面 in Simplified Chinese) on its title
  bar, in Home, search, move menus, prompts and screen-reader names. Its saved name, icon ownership and
  routing still use Desktop (DESK-040).
- **DESK-043** If another fence in the current layout already has the translated name, ignoring case, the
  built-in fence shows Desktop instead. Closed fences, folder portals and monitors count. Creating, renaming,
  deleting or restoring a fence updates the label without renaming any other fence.

## Repairing a config
- **DESK-050** At start, fences for desktop items with the same name (any case) are merged into the copy with the
  most items, which keeps its position and settings; the other copies' items are added after its own, each once
  (any case), and the other copies are removed. A repaired config is saved.
- **DESK-051** Then each desktop item is kept in only one fence: a fence other than "Desktop" (any case) wins over
  the Desktop fence, and between two others the first in config.json keeps it; repeats inside one fence are
  dropped.
- **DESK-052** Folder portals and system monitors are never merged or changed by the repair, even when they share a
  name, and their paths don't count as held.
- **DESK-053** A config without duplicates is left as it is.

## New, removed and renamed desktop items
- **DESK-060** Once taken over, a file or folder that appears on the desktop shows in the Desktop fence, or in the
  fence an auto-organize rule names (see organize.md). Items Explorer wouldn't show (DESK-031) don't appear, and an
  item a fence already holds stays where it is.
- **DESK-061** A deleted desktop item leaves its fence 2 seconds after the last delete or rename on the desktop, if
  it's still gone then; one that's back by then (an app saving by deleting and renaming) stays in its fence.
- **DESK-062** A renamed desktop item stays in its fence, in the same place, under its new name, once the
  rename has settled (2 seconds after the last delete or rename on the desktop), also when only the case of its
  name changed ("report.docx" to "Report.docx"). Renamed back within that time (a save by renaming), it stays as it
  was; renamed and then gone, it leaves its fence. An item renamed while in no fence counts as a new item (DESK-060).
- **DESK-063** When the desktop watcher misses changes (more at once than its 64 KB buffer holds, or a desktop folder
  goes away), Pickets writes that to the error log, watches again and checks the whole desktop: items whose files
  are gone leave their fences (special icons stay), and items in no fence are placed as at start. [manual]

## Right-drag: a new fence, portal or monitor in a box
- **DESK-070** A right press on the desktop (Explorer's desktop window, not a folder window or a Pickets window) is
  taken by Pickets, press and release, so Explorer doesn't see it, unless it lands on one of Windows' own desktop
  icons (DESK-077). [manual]
- **DESK-071** Moving the mouse 6 px or more (across or up and down) from where the button went down draws the
  box; less than that is a plain right-click.
- **DESK-072** A plain right-click on the desktop is passed on to Explorer, which shows its own desktop menu as
  usual. [manual]
- **DESK-073** The box is a light blue rectangle with rounded corners that follows the mouse over every monitor
  (DESK-122). [manual]
- **DESK-074** On release, a box at least 16 × 16 in the units of the monitor where it started opens a menu: "Create
  fence here", "Create folder portal here…", "Create system monitor here", a separator and "Cancel"; a smaller box
  opens nothing.
- **DESK-075** The chosen item runs once the menu has closed, with the box from press to release converted with
  the scale of the monitor where it started (see layouts.md): a new fence, a folder portal (after picking the folder)
  or a system monitor in that box. Cancel, or closing the menu, does nothing.
- **DESK-076** A fence made this way is empty, named "Fence N" with the lowest free N, and at least 160 × 120.
  [manual]
- **DESK-077** While Windows' own desktop icons show (before the takeover, DESK-001, or after showing them, DESK-013
  and DESK-091), Pickets checks right after a right press whether it landed on an icon. On an icon (or when Explorer
  can't be asked) the press goes back to Explorer and so does the rest of that drag: no box, and right-dragging an
  icon gives Explorer's own menu (Copy here, Move here…). On empty desktop the box works as with the icons hidden. A
  box released before the check ran opens its menu only if it started on empty desktop; one that started on an icon
  is given to Explorer as a right-drag from where it started to where it was released, so Explorer shows its own menu
  there.

## Lasso
- **DESK-080** While Windows' own desktop icons are hidden, a left drag that starts on the desktop draws a light blue
  selection box over every monitor; with them showing, Explorer draws its own and Pickets does nothing. [manual]
- **DESK-081** The lasso starts once the mouse has moved more than 4 px (across or up and down) from where the
  button went down, and its box spans from there to the mouse; a click is no lasso. The left button always reaches
  Explorer and other apps as usual.
- **DESK-082** While dragging, every tile in a shown fence whose visible part touches the box is selected and the
  others are deselected; with Ctrl held when the drag starts, tiles outside the box keep their selection. Only what
  the fence shows counts: tiles scrolled out of view and the tiles of a rolled-up fence are never selected by the
  lasso.
- **DESK-083** Releasing ends the lasso and removes the box; the selection stays for Delete, Enter or the right-click
  menu.

## Double-click on empty desktop
- **DESK-090** Settings has "Double-click the desktop to hide fences" (`DoubleClickPeekFences`, off by default) and
  "Double-click the desktop to show desktop icons" (`DoubleClickDesktopToToggleIcons`, on by default).
- **DESK-091** With the first on, a double-click on empty desktop hides or shows all fences, the same as
  Ctrl+Alt+H; with the second on and the desktop taken over (DESK-095), it toggles Windows' own desktop icons behind
  the fences. With neither on, clicks aren't watched; turning the first off while fences are hidden shows them
  again. [manual]
- **DESK-092** A double-click only counts on empty desktop: Explorer's desktop window, not a desktop icon (when
  those show), a folder window or any other window. [manual]
- **DESK-093** Two left presses count as a double-click when the second comes within Windows' double-click time and
  within its double-click distance (across and up and down) of the first; after one, further double-clicks are
  ignored for 0.9 seconds.
- **DESK-094** A double-click on a Pickets window never counts as one on the desktop.
- **DESK-095** Until Pickets has taken over the desktop (DESK-001), a double-click never hides or shows Windows' own
  desktop icons, whatever `DoubleClickDesktopToToggleIcons` says; clicks are then only watched when
  `DoubleClickPeekFences` is on. The icon toggle starts working the moment the desktop is taken over and stops again
  after Delete all fences.

## Show desktop (Win+D)
- **DESK-100** On Show desktop (Win+D, or the far corner of the taskbar) the fences stay visible above the shown
  desktop. [manual]
- **DESK-101** Fences are lifted only when a desktop window (Progman or WorkerW) sits above every fence that isn't on
  top already, not after a plain click on the desktop.
- **DESK-102** After the desktop comes to the front, Pickets looks up to 8 times, 125 ms apart, since Windows lifts it
  a moment later. [manual]
- **DESK-103** Lifted fences keep their order among themselves and don't take the focus.
- **DESK-104** While lifted, clicking a fence keeps them up; anything else coming to the front, the Pickets window
  and its dialogs too, puts them back in the desktop layer, as does quitting. [manual]
- **DESK-105** A fence shown, created or clicked while the fences are lifted goes above the shown desktop too, and
  back to the desktop layer otherwise.
- **DESK-106** A fence never stays minimized: it goes back to normal at once.
- **DESK-107** While a window that isn't a fence or the desktop is in front, no shown fence is above app windows, unless
  the user asked for it (search, fences in front, finding a fence), whatever happened before. Pickets checks this each
  time another window comes to the front; a fence that is still up is put back then, and Pickets looks up to 8 more
  times, 125 ms apart, to see that it stayed down. One that can't be moved doesn't keep the others up.
- **DESK-108** Show desktop lifts every shown fence or none: one that is left behind, or was up already, is put with the
  others at the next look. While fences are lifted Pickets looks 4 times a second; when they are down it doesn't look
  until another window comes to the front or a fence is shown or clicked.
- **DESK-109** When Windows refuses to move a fence, or some fences are still in the wrong place after 8 looks, that is
  added to the error log (DIAG-020) with how many fences it concerns but not their names: one entry until all fences
  are in place again.

## The desktop layer
- **DESK-110** Fences sit in the desktop layer: just above the desktop window (WorkerW, or Progman), below every
  normal app window, when they start, are shown and are clicked. [manual]
- **DESK-111** Fences aren't in Alt+Tab or on the taskbar.
- **DESK-112** A clicked fence goes directly above the highest other shown fence, still below app windows; one that's
  already above all of them stays put.
- **DESK-113** Search and fences in front lift fences above app windows and drop them back afterwards (see find.md).
- **DESK-114** Dragging Windows' own desktop icons (when they show) doesn't move items between fences: Pickets
  doesn't follow those drags. [manual]
- **DESK-115** A fence that goes back to the desktop layer while the shown desktop is still on top, or that is clicked
  while a neighbor is, doesn't end up on top of app windows because of it.
- **DESK-116** When the desktop stops being shown (Win+D again, or a second click on the far corner of the taskbar), the
  fences are behind the windows Windows brings back, as desktop icons are, also when none of those windows comes to the
  front: a fence that goes back down goes below every app window, the minimized ones too, and one that is above an app
  window at a later look (DESK-107) is put below it.
- **DESK-117** While fences are lifted, an app window above the desktop window means the desktop is no longer shown: they
  go back down at the next look (DESK-108), even when the desktop, or no window at all, is in front. They aren't lifted
  either while there is one. App windows are those that are on screen: not minimized, not on another virtual desktop or
  otherwise hidden by Windows, not always on top, and not a tool window or one that never takes the focus (the
  taskbar, fences).

## Sharp on every monitor
- **DESK-120** Pickets is per-monitor DPI aware: its manifest asks for PerMonitorV2, falling back to PerMonitor, and
  declares Windows 10 and 11.
- **DESK-121** Fences and windows are placed in screen pixels: a window ends up at its spot (converted with the scale
  of the monitor that spot is on, see layouts.md) and is sized with the scale of the monitor it ended up on; a window
  that sizes to its content is only moved. Before the window exists it takes the position and size as given and is
  placed once it does.
- **DESK-122** The right-drag box and the lasso are drawn by one overlay over the whole virtual screen, sized in
  pixels and never activated, which draws the box at its screen-pixel spot whatever each monitor's scale; it shows
  nothing until the first box and ignores a box with a negative size.
- **DESK-123** Drawing the lasso or the right-drag box leaves every monitor's taskbar on top, so the tray icons stay
  where they are: Windows doesn't take the overlay for a full-screen app, and the box is never drawn above a taskbar
  that's on top. The lasso stays above the desktop and the fences; fences lifted by Show desktop (DESK-100) that are
  above a taskbar go just below the lasso. An auto-hiding taskbar that slides in covers the box.
