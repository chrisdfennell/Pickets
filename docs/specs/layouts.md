# Layouts (LAYOUT)
Saved copies of the whole fence layout that can be restored, the automatic ones taken before big changes, export and
import to move fences and rules to another PC, and keeping every fence where the user put it on each monitor setup
without ever leaving it off-screen.

## Saved layouts
- **LAYOUT-001** Layouts are saved in the `layouts` folder of the settings folder (`%AppData%\Pickets\layouts`, or
  `<sandbox>\AppData\layouts`), one file per layout named `yyyyMMdd-HHmmss-fff.json` after the time it was saved,
  with `-auto` before `.json` for automatic ones.
- **LAYOUT-002** A saved layout holds its name, when it was made, whether it was automatic, and a full copy of every
  fence: position, size, items, tabs, styling, portal settings and the place remembered for each monitor setup. The
  copy shares nothing with the fences on screen: later changes don't alter it.
- **LAYOUT-003** Settings → Layouts → "Save current layout…" asks "Name this layout:" (titled "Save Layout") with
  "Layout <MMM d>" (today) suggested and saves a layout with the name given; an empty name saves nothing.
- **LAYOUT-004** The Layouts list shows the saved layouts newest first, each with its name and the details "Saved
  automatically · " (automatic ones only), the date as "MMM d, yyyy h:mm tt" and "1 fence" or "<n> fences".
- **LAYOUT-005** Files in the layouts folder that can't be read as a layout are left out of the list. With no layouts
  the list says "No saved layouts yet. Pickets also saves one automatically before big changes."
- **LAYOUT-006** Pickets saves a layout automatically before Auto-Import ("Before Auto-Import"), before Settings →
  Start over → Delete all fences ("Before deleting all fences") and before restoring a layout ("Before restoring
  “<name>”").
- **LAYOUT-007** Pickets also saves one before the rules re-sort the Desktop fence (Edit rules… → "Save & sort
  Desktop fence now"), named "Before sorting the Desktop fence".
- **LAYOUT-008** When an automatic layout can't be saved, the failure is logged ("Auto snapshot") and the change goes
  ahead.
- **LAYOUT-009** Only the 10 newest automatic layouts are kept: saving an 11th deletes the oldest automatic one.
  Layouts the user saved are never deleted that way.
- **LAYOUT-010** "Restore" asks "Restore the layout “<name>”?" (titled "Restore Layout"), saying the current fences
  are replaced, nothing on the desktop is deleted and the current layout is saved first. OK replaces the fences on
  screen with the layout's; Cancel changes nothing.
- **LAYOUT-011** When fences are replaced (restoring a layout or switching profiles), items that no longer exist are
  dropped, an item that two fences claim stays in the first, and desktop items the new fences don't place go to the
  Desktop fence.
- **LAYOUT-012** A layout's delete button ("Delete this layout") asks "Delete the saved layout “<name>”?" and OK
  deletes its file.
- **LAYOUT-013** "Open folder" opens the layouts folder in Explorer, creating it first. [manual]

## Export and import
- **LAYOUT-020** "Export…" opens a save dialog titled "Export your Pickets layout" suggesting "Pickets layout
  <yyyy-MM-dd>.json"; "Import…" opens one titled "Import a Pickets layout". Failures say "The layout couldn't be
  exported:" or "That file couldn't be imported:" with the reason. [manual]
- **LAYOUT-021** An exported file holds the layout's name (the file name without `.json`), the fences, the
  auto-organize rules, the exporting PC's desktop folder (`DesktopFolder`) and user profile folder
  (`ProfileFolder`), as indented JSON with enum values written as names.
- **LAYOUT-022** Importing a file with no fences (missing, empty or only nulls) fails with "This file doesn't contain
  a Pickets layout."; a file that isn't JSON fails too. A layout without a name takes the file name.
- **LAYOUT-023** On import, paths under the exporting PC's desktop folder move to this PC's desktop first (so a
  desktop redirected to OneDrive or another drive maps onto the local one), then paths under the exporting user's
  profile folder move to this user's profile: items, tab items, portal folders and backgrounds, ignoring case.
- **LAYOUT-024** Only whole folders move (`C:\Users\alice2` is not under `C:\Users\alice`); other paths and special
  items (`shell:`) are left alone, and a trailing backslash on either folder doesn't matter.
- **LAYOUT-025** An imported layout loses items and backgrounds on other computers (network paths), unless they are
  in this PC's own desktop folder. Portals that show a network folder are listed and, when the user says no to them,
  left out of the layout.
- **LAYOUT-026** Before restoring an imported layout with network portals, Pickets lists up to 8 of them and asks
  "Keep these portals?": Yes keeps them, No leaves them out, Cancel stops the import. [manual]
- **LAYOUT-027** Network paths are `\\server\share\…` (also written with forward slashes) and `\\?\UNC\…`; long local
  paths (`\\?\C:\…`), drive paths and special items are not.
- **LAYOUT-028** A hand-edited or damaged layout is made safe before it is used: missing lists become empty, empty
  item paths and null fences, tabs and rules are dropped, a nameless tab is called "Tab", a rule without a fence goes
  to "Documents", and day counts (portal filters, rule amounts) are kept between 0 and 36500; a rule amount that
  isn't a number becomes 0.
- **LAYOUT-029** Restoring a layout that carries rules (an exported one) replaces the auto-organize rules with its
  rules too, once its fences are in, and the restore question says so ("and your auto-organize rules by its
  rules"). Ordinary saved layouts leave the rules alone.

## Every monitor setup
- **LAYOUT-030** A monitor setup is identified by the bounds of every monitor as `x,y,width,height`, ordered by left
  then top and joined with `|` (for example `0,0,1920,1080|1920,0,2560,1440`).
- **LAYOUT-031** Moving or resizing a fence remembers its place and size for the current monitor setup, in the
  fence's `Layouts` in config.json.
- **LAYOUT-032** When a fence is shown, it goes to the place remembered for the current monitor setup, or stays at
  its saved position if there is none, and is then kept on screen (LAYOUT-033 to LAYOUT-036).
- **LAYOUT-033** A fence whose title bar (its top 34 units) overlaps a monitor's work area at least 80 units wide (or
  its whole width, when narrower) and 20 high is left where it is.
- **LAYOUT-034** Any other fence is moved onto the work area nearest its center, as little as possible: a fence on a
  monitor that is gone lands at the nearest edge of the closest remaining one.
- **LAYOUT-035** A fence above the screen comes down so its title bar is on the work area.
- **LAYOUT-036** A fence bigger than the work area it is moved onto is shrunk to that work area's size.
- **LAYOUT-037** When monitors are connected, disconnected or rearranged, Pickets waits until the changes have been
  quiet for 1.5 seconds, then puts every fence where LAYOUT-032 says and saves if one moved. [manual]
