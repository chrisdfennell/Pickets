# Find and look (FIND)
Finding things in fences without moving windows out of the way: the search across every fence (Ctrl+Alt+F), Quick
Look's large preview of a tile (Space), and bringing every fence in front of app windows (Ctrl+Alt+Space). The
shortcuts themselves, registering them and changing them, are KEY; this file is what they do.

## Search every fence
- **FIND-001** Ctrl+Alt+F (`SearchHotkey`, the default) opens the search window (so do the tray's and the Home
  page's search entries, see APP); while it is open it is brought to the front instead of opening another; with no
  fences at all it doesn't open.
- **FIND-002** The search window opens in the upper part of the monitor under the mouse: centered across, its top
  20% of the way down the work area. [manual]
- **FIND-003** While the search window is open every shown fence is lifted above app windows; when it closes they
  go back behind them, unless fences in front (FIND-040) is on, which keeps them up.
- **FIND-004** Typing lists the items whose name contains the text (ignoring case and the spaces around it) from
  every fence and every tab, including tabs that aren't showing and fences that are closed or hidden.
- **FIND-005** Each result shows the item's name and where it is: the fence's name, or "Fence › Tab" in a fence
  with tabs.
- **FIND-006** Results whose name starts with the text come first, then the rest, each alphabetically (ignoring
  case); at most 50 are listed.
- **FIND-007** The first result is selected; Down and Up move the selection and wrap around at the ends.
- **FIND-008** Enter, or a click on a result, closes the search and opens the selected item (ITEM-101).
- **FIND-009** An empty box shows "Search fences…"; the hint line reads "↑↓ choose · Enter open · Esc close", or
  "No matches" when the text matches nothing; with no results the list is hidden.
- **FIND-010** In every shown fence, tiles that don't match fade to 25% opacity and a system monitor's readings
  fade to 25%; with an empty box nothing is faded.
- **FIND-011** A rolled-up fence with matches opens while the search shows them.
- **FIND-012** Esc, or clicking anywhere outside the search window, closes it; closing it takes the fading away.

## Quick Look
- **FIND-020** Space (with no Ctrl, Alt or Shift) in a fence, or Quick Look in a tile's menu, opens Quick Look for
  the selected tile, or for the keyboard's tile when nothing is selected; with neither nothing opens.
- **FIND-021** Quick Look opens centered on the monitor under the mouse, 70% of the work area wide (at most
  1200) and 78% high (at most 860), above other windows. [manual]
- **FIND-022** Its header shows the item's name, icon and details: "<EXT> file · <size> · modified <date and time>
  · <folder>" ("File" without an extension), "Folder · modified <date and time> · <parent folder>" for folders,
  and "Windows item" for special items. Sizes read as in list view (ITEM-122); the date reads like "Mar 3, 2026 2:41
  PM".
- **FIND-023** Pictures (`.jpg .jpeg .png .gif .bmp .webp .tif .tiff .ico .heic .heif`) are shown large.
- **FIND-024** Videos (`.mp4 .m4v .mov .wmv .avi .mkv .webm`) and audio (`.mp3 .wav .wma .m4a .aac .flac .ogg`)
  open in the media view, with a play/pause button; audio shows a music note instead of a picture.
- **FIND-025** Playback starts at once, has sound, loops at the end, and play/pause pauses and resumes it. [manual]
- **FIND-026** Text and code (`.txt .md .log .csv .json .xml .yml .yaml .ini .cfg .conf .toml .cs .js .ts .py .ps1
  .bat .cmd .sh .html .htm .css .sql .c .cpp .h .java .go .rs`) show their text, at most the first 256 KB, ending
  with "… (preview shows the first 256 KB)" when the file is longer; one with a zero byte in that part counts as
  binary and gets the details view.
- **FIND-027** Anything else, and missing files, show the biggest thumbnail or icon Windows has with "No preview
  for this kind of file. Press Enter to open it."; special items say "Press Enter to open it." Until it has arrived
  the tile's icon shows; it loads like the tiles' icons (ITEM-136).
- **FIND-028** Left or Up and Right or Down (and the ← → buttons) step to the previous and next item of the fence,
  stopping at the first and last; the buttons are disabled at the ends.
- **FIND-029** Enter or Open closes Quick Look and opens the item (ITEM-101); Space, Esc or ✕ closes it. Stepping
  to another item or closing stops any playback.

## Fences in front of windows
- **FIND-040** Ctrl+Alt+Space (`FrontHotkey`, the default) lifts every shown fence above app windows; pressed
  again, it puts them back. With no fence shown nothing happens.
- **FIND-041** While fences are in front, clicking a fence keeps it above app windows, and closing the search
  window leaves the fences in front.
- **FIND-042** Fences go back behind app windows when a window of another program comes to the foreground (a
  click on another window or the desktop, an opened item), on Esc in a fence, and when fences are hidden;
  Pickets' own windows (search, Quick Look, dialogs) keep them in front.
- **FIND-043** Fences hidden with Ctrl+Alt+H come out for fences in front and hide again when it ends.
- **FIND-044** Fences in front makes the fence under the mouse (or the first one) the active window, so keys go
  to the fences and the next click on another app ends it. [manual]
