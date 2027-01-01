# The Pickets window and app (APP)
The Pickets window is the one home for everything: Home (quick actions and every fence), Settings and About. It
hides to the system tray, only one copy of Pickets runs at a time, and it can be light, dark or follow Windows. What
a setting does once switched belongs to its own area (stacks are FENCE, thumbnails ITEM...); this area specs that
the switch exists, its default and that it is saved in `config.json`.
UI captions in this spec use US English. Bundled translations can change the captions (APP-120 to APP-134).

## The window
- **APP-001** The Pickets window is titled `Pickets` and its sidebar has three pages, `Home`, `Settings` and
  `About`; with no saved page it opens on Home.
- **APP-002** Its own title bar has three buttons, read as `Minimize to tray`, `Maximize` (`Restore` while
  maximized, also when it opened maximized) and `Quit Pickets`; the sidebar has a `Hide to tray` button.
- **APP-003** Dragging the top 40 pixels moves the window and double-clicking them maximizes it, as with a
  Windows title bar; while maximized the content keeps a 7-pixel margin so nothing hangs off the screen. [manual]
- **APP-004** The window opens 1080 × 720 when no size is saved and can't be made smaller than 860 × 560; a smaller
  saved size opens at that minimum.
- **APP-005** The sidebar, Settings → Updates → Current version and About show the version as `Version x.y.z`,
  followed by ` · sandbox` when Pickets runs in a sandbox (CFG).
- **APP-006** About shows the app's icon and name, the version, a one-line description, the copyright and trademark
  line, and the buttons `Website`, `Source code on GitHub`, `Report a problem`, `Privacy policy`, `Welcome tour`
  (APP-083), `Keyboard shortcuts` (KEY-031) and `Copy diagnostics` (DIAG).
- **APP-007** The link buttons open their page in the default browser: `https://pickets.win/`,
  `https://github.com/chrisdfennell/Pickets`, `https://github.com/chrisdfennell/Pickets/issues` and
  `https://pickets.win/privacy.html`.

## Reopening where it was
- **APP-010** When the window closes (quitting), its position and size (as before maximizing, in device-independent
  pixels), whether it was maximized (while it is hidden in the tray: whether it was maximized before it was hidden)
  and the page it showed are saved in `config.json` as `MainLeft`, `MainTop`, `MainWidth`, `MainHeight`,
  `MainMaximized` and `MainPage` (`Home`, `Settings` or `About`).
- **APP-011** On start the window opens at the saved position and size, maximized if it was, on the saved page.
  With no saved position it opens centered on the screen.
- **APP-012** A saved position whose title bar is no longer on any screen (a monitor was unplugged) is moved onto
  the nearest screen before the window opens (LAYOUT).
- **APP-013** A window that hasn't been open since a silent sign-in is placed when it first opens: at the saved
  position, or, when its title bar is no longer on any screen by then (a monitor was unplugged since), moved
  onto the nearest screen.

## Home
- **APP-020** Home is titled `Your fences` with a summary `<n> fences · <m> desktop items` (`1 fence` for one),
  followed by ` · <k> closed` when any fence is closed. The item count adds up the fences that hold desktop items
  (not portals or system monitors).
- **APP-021** Six quick actions: `New fence`, `New folder portal`, `System monitor`, `Recent files`,
  `Auto-import desktop` and `Search fences` (what each does: FENCE, PORTAL, MON, ORG, FIND). The Search tile's
  hint reads `Find any item (<search shortcut>)` while global shortcuts are on, otherwise
  `Find any item in any fence`.
- **APP-022** The fence list has one row per fence, closed ones included: open fences first, then closed ones,
  each group by name (ignoring case).
- **APP-023** A row shows the fence's name, a swatch of its color (gray for a fence without one), a details line
  (`1 item` or `<n> items`, plus ` · <t> tabs` for a fence with tabs; `Folder portal · <n> items · <folder>` for a
  portal; `System monitor · <tiles>` for a monitor) and its state: `Shown`, `Rolled up`, `Closed`, or `Hidden`
  while all fences are hidden.
- **APP-024** Each row's first button reads `Close` for an open fence and `Open` for a closed one; it closes or
  reopens the fence and saves. `Locate on screen` reopens a closed fence and then shows where it is (FENCE);
  `Delete fence…` asks to delete it, as the fence menu does (FENCE).
- **APP-025** `Hide all fences` hides every fence (and ends fences in front, FIND); the button then reads
  `Show all fences` and shows them again: every fence not closed with ✕. Ctrl+Alt+H (KEY-003) and double-clicking
  the desktop (DESK) do the same.
- **APP-026** The list and the summary follow every saved change by themselves (a fence closed, opened, added or
  deleted).
- **APP-027** Home also has `Show desktop icons` (Windows' own icons behind the fences, DESK), a tips line and the
  profile button (PROF). [manual]

## Settings
- **APP-030** Settings says `Changes are saved automatically.` There is no Save button. Each switch takes
  effect and saves to `config.json` when clicked. The language choice takes effect on the next launch
  (APP-120).
- **APP-031** General offers `Language` (APP-120), `Theme` (APP-100), `Start with Windows` (`RunAtStartup`,
  off), `Double-click the desktop to hide fences` (`DoubleClickPeekFences`, off) and `Double-click the desktop
  to show desktop icons` (`DoubleClickDesktopToToggleIcons`, on).
- **APP-032** Fences: `Snap to screen edges and other fences` (`SnapToEdges`, on), `Snap to a grid` (`SnapToGrid`,
  off), `Keep stacked fences together` (`MoveStacksTogether`, on), `Drag the whole stack` (`DragStacksTogether`,
  off), `One open fence per stack` (`StackOneOpen`, off), `Open rolled-up fences on hover`
  (`ExpandCollapsedOnHover`, on), `Show picture and video thumbnails` (`ShowThumbnails`, on) and
  `Hide file extensions` (`HideFileExtensions`, off).
- **APP-033** Keyboard shortcuts: `Use global shortcuts` (`GlobalHotkeys`, on) and the four shortcut boxes (KEY).
- **APP-034** Organizing: `Auto-organize new desktop items` (`AutoOrganize`, off) and `Edit rules…` (ORG).
  System monitor: update interval, graph length, `Show speeds in bits` (`MonitorNetworkBits`, off),
  `Warning colors` (`MonitorWarnColors`, on), `Show public IP` (`MonitorPublicIp`, off) and the tile editor (MON).
  Layouts (LAYOUT). Updates: `Check for updates automatically` (`CheckForUpdates`, on) and `Check now` (UPD).
  Start over (APP-060).
- **APP-035** Turning `Double-click the desktop to hide fences` off while the fences are hidden shows them again.
- **APP-036** General shows `Start silently` (`StartSilently`) under `Start with Windows` only while the latter
  is on. It defaults to on for new users and anyone enabling startup later. Existing startup users without a
  saved choice keep it off. Turning the parent off preserves the saved choice.

## Hiding to the tray and closing
- **APP-040** Minimizing the window (its minimize button, `Hide to tray`, or Windows) hides it and its taskbar
  button; Pickets and its fences keep running.
- **APP-041** The first time, a tray notification says `Still running. Double-click the tray icon to restore.`;
  `TrayHintShown` (off by default) is then saved as on and the notification never shows again.
- **APP-042** The title bar's `Quit Pickets` asks first: a dialog `Close Pickets` saying
  `Minimize Pickets to the tray, or exit?` and `Your fences only stay on the desktop while Pickets is running.`,
  with `Minimize to tray` (the default), `Exit` and `Cancel`. `Minimize to tray` hides the window as in APP-040,
  `Exit` quits, and `Cancel` (or closing the dialog) leaves everything as it was.
- **APP-043** Alt+F4 on the window quits straight away, without asking.
- **APP-044** The tray menu's `Exit` quits straight away, without asking. [manual]
- **APP-045** With both switches on, signing in starts the fences and tray icon without showing the Pickets window,
  its taskbar button or the minimize hint. A first run, a manual launch or signing in with `Start silently` off
  opens the window as usual.
- **APP-046** After a silent sign-in, renaming a fence works before the main window has ever opened, even with
  global shortcuts off. Input dialogs center on the screen when the main window is hidden.

## The tray icon
- **APP-050** While Pickets runs it has a tray icon with the tooltip `Pickets` and the app's icon at Windows'
  small-icon size (from `Assets\open-fence.ico` next to the exe, else the built-in copy, else the exe's icon, else
  Windows' generic app icon; each failure is logged).
- **APP-051** Its menu, in this order: `Restore Pickets`, `Undo` (UNDO-032), a separator, `New Fence`,
  `New Folder Portal…`, `New System Monitor`, `Search Fences…`, `Show All Fences`, `Hide All Fences`,
  `Toggle Desktop Icons`, `Delete All Fences…`, `Profiles` (PROF), a separator, `Check for Updates…` and `Exit`.
- **APP-052** `Show All Fences` in the tray shows every fence not closed with ✕, the same as Home's `Show all
  fences` (APP-025); a closed fence stays closed until it is opened from the Pickets window. `Hide All Fences` hides
  every fence (as in APP-025).
- **APP-053** Double-clicking the tray icon or choosing `Restore Pickets` brings the window back (APP-071). [manual]

## Start over
- **APP-060** Settings → Start over → `Delete all fences…` and the tray's `Delete All Fences…` ask first: a dialog
  `Delete All Fences` that says nothing on the desktop is deleted, portals' folders are left alone and the layout is
  saved first, with `OK` and `Cancel`. Cancel changes nothing.
- **APP-061** OK saves the current layout as an automatic layout named `Before deleting all fences` (LAYOUT), then
  closes and removes every fence, portal and system monitor and gives the desktop back: Windows' own desktop icons
  show again, `DesktopTakenOver` is saved as off and `config.json` is saved with no fences (DESK).

## One copy at a time
- **APP-070** Only one Pickets runs per Windows session; a sandbox (CFG) counts on its own, one per sandbox folder.
- **APP-071** Manually starting Pickets again while it runs brings the running copy's window back as it was before it was
  hidden (maximized again if it was): shown, no longer minimized, in the taskbar and activated; a window that is
  already open keeps its state (a maximized one stays maximized). The new copy quits at once without changing
  anything.
- **APP-072** If the running copy doesn't answer within 5 seconds (it hangs), the new copy says
  `Another copy of Pickets is stuck and isn't responding.` (with what to do), brings the desktop icons back and
  quits. [manual]
- **APP-073** A second launch by Windows at sign-in leaves the running copy's window as it is and quits.

## Welcome
- **APP-080** On a first start (no `config.json` and no backup of it), the `Welcome to Pickets` dialog opens once
  the fences are on screen; later starts don't show it.
- **APP-081** It explains the basics in four tips (nothing changes until you say so; right-drag on empty desktop
  draws a fence and left-drag selects across fences; double-click a title to roll it up; the search shortcut
  searches every fence and the hide-or-show shortcut hides or shows all fences, naming the user's own shortcuts,
  `Ctrl+Alt+F` and `Ctrl+Alt+H` by default; with global shortcuts off that tip names Home's `Search fences` and
  `Hide all fences` instead) and offers two buttons: `Organize my desktop for me` (the default, Enter) and `I'll
  set it up myself` (Esc).
- **APP-082** `Organize my desktop for me` runs Auto-import, the same as Home's `Auto-import desktop` (ORG);
  `I'll set it up myself` or closing the dialog leaves the desktop as it is.
- **APP-083** About → `Welcome tour` opens the dialog again at any time.

## Dialogs
- **APP-090** Pickets' messages use its own dialog in the app's look instead of Windows' message box: titled with
  the caption (`Pickets` when none is given), the message below, and an icon for errors, warnings, information and
  questions; one without an icon shows none.
- **APP-091** Its buttons are `OK`; `OK` `Cancel`; `Yes` `No`; or `Yes` `No` `Cancel`, in that order, each with a
  custom label where one is given (such as `Minimize to tray`). The default button (the one asked for, else the
  first) is highlighted and pressed by Enter.
- **APP-092** Esc, the dialog's X and Alt+F4 answer `Cancel` if there is one, else `No`, else `OK`.
- **APP-093** The dialog plays the Windows sound of its icon when it opens, takes focus on its default button, and
  Ctrl+C copies its caption and message. [manual]
- **APP-094** A message is owned by, and centered on, the Pickets window that is active, otherwise it's centered on
  the screen; asked for from another thread it still opens on the app's UI thread. [manual]
- **APP-095** Input dialogs (naming a layout, a tab...) show a title, a prompt and a text box holding the suggested
  text, all of it selected, with `OK` (Enter) and `Cancel`; the title is also the window's title for screen readers
  and Alt+Tab.
- **APP-096** Borderless dialogs have a close button in the top right corner that closes the dialog without an
  answer, like Windows' X.
- **APP-097** Esc in an input dialog does what its `Cancel` does: it closes the dialog without an answer and nothing
  is changed.

## Light and dark
- **APP-100** Settings → General → `Theme` offers `System`, `Light` and `Dark` (`Theme` in `config.json`, saved as
  that word, `System` by default). The button shows the current choice followed by `▾`; picking one in its menu
  (the current one checked) switches every Pickets window at once and saves it.
- **APP-101** `System` follows Windows' app mode (`AppsUseLightTheme` under
  `HKCU\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize`; dark when it can't be read).
- **APP-102** The colors of Pickets' own windows, dialogs and menus come from `Themes/Palette.Light.xaml` and
  `Themes/Palette.Dark.xaml`, which define the same keys; the title bar of the Pickets window is `#12151C` in
  dark and `#EAECF1` in light.
- **APP-103** Under `System`, changing Windows' app mode switches Pickets live; any theme change repaints open
  fences, the Home list and dialogs' Windows title bars (dark title bar in dark, light in light) without a
  restart. [manual]
- **APP-104** The tray menu follows the theme: background `#151821`, text white in dark; background `#FBFBFD`,
  text `#1A1D24` in light (the palettes' menu background), with disabled entries in a dimmer color.

## Quitting
- **APP-110** Quitting (`Exit` in the close dialog, Alt+F4 on the window, the tray's `Exit`) saves `config.json`
  and ends Pickets with exit code 0; the desktop icons come back (DESK).
- **APP-111** Quitting also removes the tray icon and releases the global shortcuts. [manual]
- **APP-112** When the Pickets window can't be built at start, Pickets logs the error ("Startup"), brings the desktop
  icons back (if it hid them), says "Pickets couldn't start: <reason>" with "The details are in the error log:" and
  the log's path, and quits with exit code 1 instead of running on without a window; a window that never read
  config.json doesn't save over it.

## Interface language

- **APP-120** Settings → General → Language lists System default, English (US) and each bundled translation by
  its own name, including 简体中文. The current choice and restart instruction are accessible by keyboard and
  screen reader. Selecting a language saves it immediately and leaves the running interface in its current
  language until the next launch.
- **APP-121** System default follows the Windows display language at launch. Pickets looks up a string in the
  requested language, then its parents, then US English. The UI language does not change regional number or
  date formatting.
- **APP-122** In Simplified Chinese, the sidebar, Settings heading and General section, tray Restore Pickets
  command and version label use Chinese. Page IDs, user names for fences and profiles, paths and rules are
  unchanged.
- **APP-123** A translation can omit strings. Each supplied string must have a unique key from the English
  catalog, nonempty text and the same numbered placeholders as the English text, in any order. Each
  translation includes its language name.
- **APP-124** The main window uses the active catalog's language for WPF font fallback. Simplified Chinese
  descriptions in General use 14 device-independent units. English descriptions keep their original size of
  12.5. The choice takes effect on restart.
- **APP-125** Simplified Chinese covers Home, all Settings sections, About, title bar controls, profiles,
  layouts, tray commands and notifications. Settings descriptions use the same sizes as General (APP-124).
- **APP-126** Welcome, keyboard help, search, preview, rules, folder filters, input, confirmation and update
  dialogs use localized controls, messages and accessible names. The update prompt describes the same
  installation steps in each language.
- **APP-127** Fence windows, tabs, item actions, view and appearance menus, tooltips, confirmations and screen
  reader feedback use the selected language. File names and custom labels remain verbatim.
- **APP-128** System monitor settings, metric names, readings, status and screen reader text use the selected
  language. Metric identifiers, drive letters, protocol names, shortcuts and file filters keep their meaning.
- ~~**APP-129**~~ Retired, replaced by APP-131 (every bundled translation is complete, not only Simplified
  Chinese).
- **APP-130** Next to Simplified Chinese (`zh-Hans`), Pickets comes with Czech (`cs`), Danish (`da`), German
  (`de`), Spanish (`es`), Latin American Spanish (`es-419`), Finnish (`fi`), French (`fr`), Canadian French
  (`fr-CA`), Hungarian (`hu`), Indonesian (`id`), Italian (`it`), Japanese (`ja`), Korean (`ko`), Norwegian
  Bokmål (`nb`), Dutch (`nl`), Polish (`pl`), Portuguese (`pt`), Brazilian Portuguese (`pt-BR`), Romanian
  (`ro`), Russian (`ru`), Swedish (`sv`), Turkish (`tr`), Ukrainian (`uk`), Vietnamese (`vi`) and Traditional
  Chinese (`zh-Hant`).
- **APP-131** Each of these translations supplies every English key. A translation added later may be partial
  (APP-123). Windows shell text, external errors, release notes and user content can keep their original
  language.
- **APP-132** For a Windows in the Spanish of any country but Spain and Equatorial Guinea, System default uses
  Latin American Spanish.
- **APP-133** Dates in the translated Quick Look and in the translated list of saved layouts have the order and
  the clock of the Windows regional settings. In English and Simplified Chinese they keep their own format.
- **APP-134** Japanese, Korean and Traditional Chinese descriptions in General use 14 device-independent units,
  as Simplified Chinese does (APP-124).
