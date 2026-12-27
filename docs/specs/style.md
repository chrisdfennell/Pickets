# Fence style (STYLE)
How each fence looks, set per fence from its menu: color, readable text, title size, transparency, frosted glass, a
picture or video background, icon size, Icons or List view and the alignment of the tiles. The app-wide light, dark and high-contrast looks
belong to APP and A11Y. "Saved" means Pickets writes the change to config.json (see CFG).

## Defaults
- **STYLE-001** A new fence has no color (`AccentColor` empty), title size 12, transparency 0.92, no frosted glass,
  no background picture or video, background fit Fill, darkening 0.35, video sound off, Medium icons, Icons view and
  Left alignment.

## Color
- **STYLE-010** The Color menu offers Default (no color) and the presets Blue `#3B82F6`, Teal `#14B8A6`, Green
  `#22C55E`, Amber `#F59E0B`, Red `#EF4444`, Pink `#EC4899` and Purple `#8B5CF6`, each with a swatch. The choice is
  saved as `AccentColor` (Default saves none) and ticked in the menu. Only that one entry is ticked: Custom… never
  is, so a custom color leaves every entry unticked.
- **STYLE-011** Custom… opens the Windows color picker at the fence's color and saves the picked color as `#RRGGBB`.
  [manual]
- **STYLE-012** Without a color, the title bar is `#2B2B2B` and the body `#202020` in the dark theme, `#E3E6EB` and
  `#F4F5F7` in the light theme; the Default swatch shows the theme's title color. Switching the theme repaints open
  fences.
- **STYLE-013** A color tints the title bar 55 % and the body 16 % of the way from the default colors to it (40 % and
  12 % in the light theme). A color that can't be read is ignored.
- **STYLE-014** Under a picture or video background the dark default colors are used in the light theme too, so
  darkening still darkens.

## Readable text
- **STYLE-020** The title and the title-bar buttons are dark on a light title bar and light on a dark one; a color
  counts as light when 0.299 × red + 0.587 × green + 0.114 × blue is over 150.
- **STYLE-021** Tile labels and hints are dark only on a light body that is at least 50 % opaque; on a dark or mostly
  see-through body (the wallpaper shows through) they are light.

## Title size
- **STYLE-030** Title size: Small 11, Normal 12, Large 14 and Extra large 16, saved as `TitleFontSize` and ticked in
  the menu; a size of 0 or less shows as 12.

## Transparency and glass
- **STYLE-040** Transparency: Opaque 1.00, Slight (90%) 0.90, Medium (75%) 0.75, High (60%) 0.60, Very High (40%)
  0.40, Glass (20%) 0.20 and Invisible (0%) 0.00, saved as `BackgroundOpacity` and ticked in the menu; values outside
  0 to 1 count as 0 or 1. It fades the body; the title bar stays solid.
- **STYLE-041** Frosted glass (in the Transparency menu, ticked while on) turns `Glass` on or off; turning it on
  brings a fence that is more than 70 % opaque down to 60 %.
- **STYLE-042** With frosted glass on, whatever is behind the fence shows through blurred, cut to the fence's
  rounded corners. [manual]

## Background picture or video
- **STYLE-050** Background → Choose image or video… picks a picture (.jpg .jpeg .png .bmp .gif .webp .tif .tiff) or
  a video (.mp4 .m4v .mov .wmv .avi .mkv .webm) and saves it as `BackgroundMedia`; a file that can't be shown is
  refused with `That file couldn't be used as a background.` [manual]
- **STYLE-051** A background whose name ends in .mp4, .m4v, .mov, .wmv, .avi, .mkv or .webm (any case) plays as a
  video; any other file shows as a picture.
- **STYLE-052** A background whose file is gone shows the fence's normal color instead.
- **STYLE-053** Fit: Fill (crop to cover), Fit (show all) and Stretch, saved as `BackgroundFit` and ticked in the
  menu. With Fit, the bands around the picture show the fence's normal color.
- **STYLE-054** Darken: None 0.00, Light 0.20, Medium 0.35 and Strong 0.55, saved as `BackgroundDim` and ticked in
  the menu: a layer of the body's color at that strength (times the fence's opacity) lies over the picture.
- **STYLE-055** The picture fades with the fence's transparency.
- **STYLE-056** Pictures are decoded at most 1600 px wide times the monitor's scale, and never more than 2560 px.
- **STYLE-057** Remove background removes it (saved). Remove background, Fit and Darken are grayed out while the
  fence has no background, and Mute video sound unless the background is a video.
- **STYLE-058** Mute video sound (ticked while muted, saved as `BackgroundMuted`) turns the video's sound on or off
  for that fence only.
- **STYLE-059** Background videos loop, play at half volume when not muted, and only play while the fence is shown
  and open or peeking. [manual]

## Icons and view
- **STYLE-060** Icon size: Small, Medium and Large (saved as `IconSize`, ticked in the menu) show 32, 48 and 64 px
  icons; a tile is the icon plus 44 px wide and plus 55 px tall, room for a two-line label (see ITEM-008), and List
  rows show 16, 20 and 24 px icons.
- **STYLE-061** Ctrl + mouse wheel over a fence makes its icons one size larger (wheel up) or smaller (wheel down),
  stopping at Small and Large, and saves the size; without Ctrl the wheel just scrolls.
- **STYLE-062** View → Icons or List (saved as `View`, ticked in the menu): List shows one row per item instead of
  tiles (see ITEM for what a row shows).
- **STYLE-063** Alignment → Left or Centered (saved per fence as `Alignment`, ticked in the menu) sets where the
  tiles sit across the fence. Left is the default, also for a fence saved before the option existed: its tiles
  start at the left edge.
- **STYLE-064** Centered puts the block of tiles in the middle of the fence, with the same room on the left and on
  the right (within one pixel), at every icon size, on every tab, in folder portals and for a system monitor's
  tiles. It keeps its place in the middle while the fence is resized and when a scrollbar shows (in the room beside
  it).
- **STYLE-065** Centered moves tiles sideways only: every row holds as many tiles as with Left, at the same height.
  With several rows, the tiles of a last row that isn't full line up under the columns above, so tiles keep their
  columns and the arrow keys (ITEM-110) go straight up and down.
- **STYLE-066** Alignment has no effect in List view, where rows span the fence, and is grayed out in the menu
  there; the choice is kept for when the fence shows icons again.

## Look
- **STYLE-070** A fence is a card with 10 px rounded corners, a thin edge and a soft drop shadow. [manual]

## Background under high contrast
- **STYLE-080** Under a Windows high-contrast theme a fence shows no background picture or video, yet choosing one
  still works: a file that can be shown is saved as `BackgroundMedia` without a message and shows once contrast is
  off; only a file that can't be shown (a picture that doesn't decode, a file that is gone) is refused, as in
  STYLE-050.
