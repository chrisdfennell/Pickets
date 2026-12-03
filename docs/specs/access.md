# Accessibility (A11Y)
Screen readers such as Narrator can read every fence and tile, find their way between fences with F6, and hear what
changes without focus moving (rolling up, switching tabs, undo). Icon buttons and settings switches have readable
names, and under a Windows high-contrast theme Pickets uses the theme's own colors.

## Fences and tiles
- **A11Y-001** A fence window is named `<name> fence` (`<name> folder portal` for a portal, `<name> system monitor`
  for a monitor); the window title isn't shown, but it is what a screen reader calls the fence.
- **A11Y-002** A fence's tiles are a list named after the fence; each tile is a list item named by its label, with the
  tile's details (as in its tooltip) as help text, and no further parts inside it.
- **A11Y-003** Each tile tells its position and how many there are (`3 of 12`).
- **A11Y-004** Each tile tells whether it is selected. Selecting it through UI Automation selects only that tile in
  its fence; adding it to or removing it from the selection changes just that tile.
- **A11Y-005** Tiles take keyboard focus (they aren't Tab stops; the arrow keys move between them), so a screen
  reader follows the keyboard.
- **A11Y-006** A system monitor's tiles are a list named after the monitor; each tile is a list item read by its
  current reading, with the help text `Press Enter to open more details` and its position and count.

## Moving between fences
- **A11Y-010** F6 moves to the next fence shown and Shift+F6 to the previous one, ordered left to right (then top to
  bottom) and wrapping around; the fence it moves to gets focus on its current tile.
- **A11Y-011** With fewer than two fences shown, F6 does nothing.

## Announcements
- **A11Y-020** Each fence has a hidden, polite live region; an announcement puts its text there and tells screen
  readers it changed. It is never visible and never takes clicks.
- **A11Y-021** Rolling a fence up announces `Rolled up, <n> items` (`1 item`); opening it announces `Opened`.
- **A11Y-022** Switching tabs announces `Tab <name>, <i> of <n>, <k> items` (`1 item`).
- **A11Y-023** After Ctrl+Z, the fence it was pressed in keeps focus on its current tile and announces
  `Undone: <step>`, or `Nothing to undo`. [manual]

## Names for controls
- **A11Y-030** In the Pickets window every button whose text is only a symbol or icon glyph (icon-font glyphs, ✎ ✕,
  dashes and arrows) is read by its tooltip; a button with words next to a glyph is read by its words alone; a button
  that already has a name keeps it.
- **A11Y-031** Every control in a Settings row other than a button (switches, shortcut boxes) is read by the row's
  title, with the row's description as help text.
- **A11Y-032** The Pickets window's icon buttons are read by their tooltips: `Minimize to tray`, `Maximize`,
  `Quit Pickets` in the title bar, and `Locate on screen` and `Delete fence…` in each fence row; a borderless
  dialog's close button is read as `Close`.
- **A11Y-033** A fence's title-bar buttons are read as `Fence menu`, `Roll up or open` and `Close fence`, and a
  portal's back button as `Back`.
- **A11Y-034** A message dialog gives its message as help text both on itself and on its default button, so a screen
  reader reads it when the dialog opens.
- **A11Y-035** Every switch in the Pickets window (Settings and the monitor tile editor) does the same when a screen
  reader or voice control toggles it (UI Automation Toggle) as when it is clicked: it flips, and its setting is
  applied and saved.
- **A11Y-036** A button whose words change while the window is open (the Search tile's hint, APP-021) is read by
  its current words: its name follows the change.

## High contrast
- **A11Y-040** Under a Windows high-contrast theme every palette color of the Pickets window, dialogs, menus and
  default fences is replaced by one of the theme's system colors, whatever the Theme choice, and switching between
  contrast themes updates them live. [manual]
- **A11Y-041** Which system color a palette color takes depends on the part of its key after the dot: `OnAccent`
  highlight text; `Accent`, `AccentHover`, `Selected`, `Primary`, `PrimaryEdge`, `ItemHover`, `ItemPress` highlight;
  `BtnBg`, `BtnHover`, `BtnPress` button face; `BtnFg`, `BtnBorder` button text; names ending in `Edge` or `Thumb`,
  containing `Border`, or `Separator`, window text; names ending in `Text`, `Fg`, `Foreground`, `Strong`, `Body`,
  `Muted`, `Subtle`, `Hint`, `Where`, `Code`, `Danger`, `Warning` or `Swatch` window text; anything else the window
  background.
- **A11Y-042** The roles take Windows' current colors: window background `WindowColor`, window text
  `WindowTextColor`, highlight `HighlightColor`, highlight text `HighlightTextColor`, button face `ControlColor`,
  button text `ControlTextColor`.
- **A11Y-043** The high-contrast palette has every key the normal palettes have.
- **A11Y-044** Under high contrast, Pickets counts as light when the theme's window color is light
  (0.299 R + 0.587 G + 0.114 B above 150), for the things it paints in code.
