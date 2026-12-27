# Fences (FENCE)
A fence is a movable, resizable box on the desktop that shows desktop items as tiles. This area covers a fence as a
window: creating, naming, moving, resizing and snapping it, locking it, rolling it up and peeking into it, fitting it
to its contents, closing and deleting it, and stacks of fences. "Saved" means the fence reports the change and
Pickets writes it to config.json (see CFG); pixel sizes are at 100 % scaling and grow with the monitor's scale.

## Creating a fence
- **FENCE-001** A new fence starts as: name `Fence`, 400 × 240, open (not rolled up), not closed, not locked, Keep
  fitted to contents off, no items and no tabs.
- **FENCE-002** New fence on the Pickets window's Home page adds an empty, open fence named `Fence N`, N being the
  lowest number from 1 up that no other fence has (ignoring case), 420 × 260, shows it and saves config.json right
  away.
- **FENCE-003** That new fence is placed with its top-left corner 40 px left of and 16 px above the mouse pointer, so
  its title bar sits under the pointer.
- **FENCE-004** A box drawn by right-dragging on empty desktop (see DESK) becomes a fence named `Fence N` the same
  way, at the box's position and size but at least 160 × 120. [manual]
- **FENCE-005** An empty fence shows `Drag items here` in its body; the hint goes away once it has items, and doesn't
  show while the fence is rolled up.

## Name
- **FENCE-010** Rename… in the fence menu, and F2 in a fence where no tile (or more than one) is selected, ask for a
  new name filled in with the current one; the title bar then shows the new name and it is saved.
- **FENCE-011** The new name is trimmed; an empty name, the same name (ignoring case) or Cancel changes nothing.
- **FENCE-012** A name with a character Windows doesn't allow in file names (such as `\ / : * ? " < > |`) is refused
  with `That name contains invalid characters for a folder. Please choose a different name.` (titled `Invalid
  Name`), and the fence keeps its old name.
- **FENCE-013** Rename starts with the displayed Desktop label (DESK-042). Accepting it unchanged leaves the
  saved name alone. An explicit different name still follows FENCE-010 through FENCE-012.
- **FENCE-014** Rename offers the displayed Auto-Import name (ORG-069). Accepting it unchanged keeps the saved
  name and ID. A successful rename drops the ID, even if the user later restores the original spelling.

## The fence menu
- **FENCE-020** Right-clicking a fence's title bar, or clicking its ✎ button, opens the fence menu. Among its entries:
  Rename…, Add tab…, Lock position and size, Fit to contents, Keep fitted to contents, View, Icon size, Alignment,
  Color, Title size, Background, Transparency, Delete Fence… and Close Fence.

## Moving and resizing
- **FENCE-030** Dragging the title bar moves the fence, and double-clicking it rolls the fence up or opens it (see
  FENCE-060). [manual]
- **FENCE-031** Every edge and corner of an unlocked fence is a 6 px resize grip.
- **FENCE-032** The fence's position and size (`Left`, `Top`, `Width`, `Height`) are saved 600 ms after it stops
  moving or resizing, once for a whole burst of changes.
- **FENCE-033** While a fence is rolled up, a new width is still saved but the rolled-up height isn't: `Height` keeps
  the open height.
- **FENCE-034** A fence that gets minimized (Win+M, another app) comes straight back to normal and stays visible.
- **FENCE-035** Fences have no taskbar button and don't show in Alt+Tab.
- **FENCE-036** Clicking a fence brings it in front of the other fences while it stays behind app windows. [manual]

## Snapping
- **FENCE-040** With snapping to edges on (`SnapToEdges`, on by default), each edge of a fence that is being moved or
  resized jumps onto a snap line within 10 px of it. Snap lines are the edges of every monitor's work area and the
  edges of the other shown fences.
- **FENCE-041** Fences also snap side by side and one under another: each edge of another fence is also a snap line
  8 px outside that fence, so two fences end up with an 8 px gap.
- **FENCE-042** A move shifts the whole fence and keeps its size, by the smaller of the shifts its two edges (left and
  right, top and bottom) need; on a tie the left or top edge wins, and an edge already on a line keeps the fence where
  it is.
- **FENCE-043** A resize moves only the edges being dragged (one side, or the two of a corner).
- **FENCE-044** With snapping to the grid on (`SnapToGrid`, off by default), an edge also snaps to a 20 px grid when
  a grid line is within 10 px and closer than every snap line.
- **FENCE-045** With both kinds of snapping off, or while Alt is held, nothing snaps.
- **FENCE-046** Fences that move along with the one being dragged (its stack, FENCE-092) aren't snap lines.
- **FENCE-047** Of several snap lines within reach, the closest one wins.

## Lock
- **FENCE-050** Lock position and size (fence menu, ticked while on) locks or unlocks the fence and saves `Locked`.
  A locked fence shows 🔒 in its title bar (tooltip `Locked: can't be moved or resized`) and has no resize grips.
- **FENCE-051** Dragging the title bar of a locked fence doesn't move it. [manual]

## Roll up and peek
- **FENCE-060** Double-clicking the title bar, or its – button, rolls the fence up to its 44 px title bar, hides its
  body and saves `Collapsed`; doing it again opens the fence to its saved height, at least 120 px.
- **FENCE-061** Rolling up and opening animate the height over 160 ms. [manual]
- **FENCE-062** A rolled-up fence shows how many items it holds at the right of its title (`1 item`, `N items`); the
  count is hidden while the fence is open or peeking.
- **FENCE-063** With Open rolled-up fences on hover on (`ExpandCollapsedOnHover`, on by default), the pointer
  entering a rolled-up fence starts a 350 ms wait, after which the fence peeks open if the pointer is still on it.
  With the option off, the pointer does nothing.
- **FENCE-064** A peeking fence opens to its saved height (at least 120 px) but stays saved as rolled up. Every
  400 ms it checks the pointer, and rolls back up once the pointer is off it and no fence menu, drop menu or
  rubber-band selection is open (and search isn't holding it open, see FIND).
- **FENCE-065** Dragging files or tiles over a rolled-up fence peeks it open so they can be dropped in. [manual]
- **FENCE-066** Rolling up a fence that is peeking (double-click, –) keeps it open instead, and saves it as open.
- **FENCE-067** Pointing at a rolled-up fence brings it in front of the other fences. [manual]

## Fit to contents
- **FENCE-070** Fit to contents (fence menu) makes a fence just tall enough to show all its tiles without a
  scrollbar: taller when they don't fit, shorter when it has room to spare, and unchanged when it is fitted already
  (fitting twice changes nothing). At least 120 px and never past the bottom of its monitor's work area. A rolled-up
  fence first opens the way its title bar opens it (FENCE-060, with its stack: FENCE-091, FENCE-093), then fits; an
  empty fence keeps its size.
- **FENCE-071** In Icons view, Fit to contents also narrows a fence whose tiles don't fill one row to the width of
  those tiles, but not under 200 px. In List view the width stays.
- **FENCE-072** Keep fitted to contents (fence menu, ticked while on, saved as `AutoHeight`) refits the height
  whenever items come or go, the icon size, view, tabs or width change, a move or resize ends, or the fence opens
  (from rolled up, or for good from a peek): the fence grows and shrinks to fit its tiles (FENCE-070), and a fence
  without items becomes 120 px tall. Never while the fence is rolled up or being moved or resized.
- **FENCE-073** Dragging the top or bottom edge of a fence to a new height turns Keep fitted to contents off (saved);
  dragging a side edge leaves it on.
- **FENCE-074** Turning Keep fitted to contents on for a rolled-up fence opens it the way its title bar does (with
  its stack: FENCE-091, FENCE-093) and fits it once it is open.

## Close and delete
- **FENCE-080** ✕ in the title bar, or Close Fence in the fence menu, hides the fence and saves it as closed
  (`Closed`). It keeps its items, and its tile selection is cleared.
- **FENCE-081** Alt+F4 (the window menu's Close) on a fence does the same as ✕; the fence isn't destroyed.
- **FENCE-082** A closed fence stays closed, with its items, when Pickets starts again.
- **FENCE-083** Reopening a closed fence (Open on the Pickets window's Home page, Locate, Show All) shows it again and
  saves it as not closed.
- **FENCE-084** Delete Fence… (fence menu, or the delete button of its row on the Home page) asks `Delete fence
  “<name>”?`, saying nothing is deleted from the desktop and its items move to the `Desktop` fence; Cancel changes
  nothing.
- **FENCE-085** OK removes the fence from config.json and gives its items to the `Desktop` fence (made if there is
  none); no file is deleted from disk.
- **FENCE-086** Locate (Pickets window) shows a hidden fence, lifts it above all windows and gives it a 3 px blue
  pulsing border for 2 seconds, then puts its border and place back: its own 1 px border, which follows the theme
  again (light, dark, high contrast). Locate again while it pulses doesn't start another pulse.

## Stacks
- **FENCE-090** Two fences are stacked when the top of one is at the bottom of the other, from 2 px of overlap to the
  8 px gap plus 2 px, and they overlap sideways. A stack follows such fences all the way up and down. Hidden and
  locked fences aren't part of a stack and split it.
- **FENCE-091** With Keep stacked fences together on (`MoveStacksTogether`, on by default), a fence whose height
  changes (rolling up or opening, dragging its bottom edge, fitting to contents) moves the fences stacked below it by
  the same amount. With it off they stay where they are.
- **FENCE-092** Dragging a title bar moves just that fence; with Alt held, its whole stack (above and below) moves
  along. With Drag the whole stack on (`DragStacksTogether`, off by default) it's the other way round. Fences outside
  the stack never move, and with Keep stacked fences together off a drag never takes others along.
- **FENCE-093** With One open fence per stack on (`StackOneOpen`, off by default), opening a rolled-up fence rolls
  up the other fences of its stack, and the stack closes up under them.
- **FENCE-094** A peeking fence counts as its title bar only in a stack: when it is then opened for good (FENCE-066),
  the fences below it move down by its open height.
