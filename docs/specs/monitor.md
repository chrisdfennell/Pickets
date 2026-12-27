# System monitor (MON)
A system monitor is a fence that shows live readings of the PC (CPU, memory, GPU, drives, network, battery, a
clock) as tiles instead of desktop items. Readings come from Windows itself, only for the tiles a monitor shows
and only while it can be seen. The style a monitor shares with fences (color, glass, background, transparency)
is in STYLE; the right-drag gesture that can draw a monitor is in DESK.

## Kinds of tile
- **MON-001** A tile shows one of ten kinds, listed in this order wherever tiles are added: CPU, CPU cores, Memory,
  GPU, Disk space, Disk activity, Network, Network info, Battery, Clock. config.json stores the kind as `cpu`,
  `cores`, `memory`, `gpu`, `disk`, `diskio`, `network`, `netinfo`, `battery` or `clock`.
- **MON-002** Each kind has a description, shown as the tooltip of its Add tile menu entry and in Settings' tile
  list: "Processor usage", "Usage of each processor core", "Memory in use", "Graphics processor usage", "Free space
  on a drive", "Read and write speed of your drives", "Download and upload speed", "Connection name and IP
  address", "Charge and time left", "Time and date".
- **MON-003** CPU, Memory, GPU, Disk activity and Network tiles draw a line graph; Disk space and Battery tiles a
  fill bar; the CPU cores tile one bar per core; Network info and Clock tiles neither.
- **MON-004** A monitor's tiles are saved in order in its `Tiles` list in config.json, each with `Kind`, `Drive`
  (Disk space tiles only, such as `C:`), `Label` (a name the user gave it, or null) and `Graph` (whether its graph
  or bar shows, true for a new tile).
- **MON-005** There is no tile for temperatures or fan speeds (Windows only offers them through drivers that need
  admin rights).
- **MON-006** Every tile shows "…" as its value until its first reading.

## A new monitor
- **MON-010** A new monitor starts with the tiles CPU, Memory, GPU, one Disk space tile for each fixed drive (in
  drive order), Network and Battery.
- **MON-011** A new monitor is called "System", or "System (2)", "System (3)" and so on when a fence of that name
  (in any case) already exists.
- **MON-012** System monitor on the Home page and New system monitor in Settings → System monitor each add a
  monitor 352 wide with Keep fitted to contents on; it is saved to config.json at once, with `IsMonitor` true and
  its tiles.
- **MON-013** New System Monitor in the tray menu adds a monitor the same way, and all three open it near the
  mouse. [manual]
- **MON-014** A monitor drawn by right-dragging a box on the desktop takes the box's place and size (at least 160 ×
  120) and has Keep fitted to contents off. [manual]
- **MON-015** The drives for Disk space tiles are the fixed drives that are ready and report a size, named without
  the trailing backslash ("C:"); network, removable and optical drives are left out.

## Monitors from Pickets 1.13
- **MON-020** A monitor saved by Pickets 1.13 (a `Metrics` list of readings and no `Tiles`) gets tiles when it
  opens: the readings it showed, in the order CPU, Memory, Disk space, Network, Battery, with Disk space as one
  tile per fixed drive. `Metrics` is then cleared and the monitor saved.
- **MON-021** A 1.13 monitor whose `Metrics` is null showed every reading, and gets all five.
- **MON-022** A monitor that has a `Tiles` list (even an empty one) and every fence that isn't a monitor are left
  as they are.

## Tile names
- **MON-030** A tile's name is the name the user gave it, trimmed. Without one, a Disk space tile is called
  "<volume label> (C:)", or "Disk C:" when the drive has no label, and any other tile by its kind's title.
- **MON-031** Renaming a tile (Rename tile… on the tile, or the rename button in Settings) asks for a name in
  a "Rename Tile" dialog that holds the current name. The name is trimmed. An empty name goes back to the
  usual name (`Label` null). Accepting an unchanged default name keeps it automatic so it follows the
  language.
- **MON-032** The Pickets window describes a monitor by its tile names joined with ", " ("CPU, Memory, Network"),
  or "no tiles".

## Processor and memory
- **MON-040** CPU usage is the share of the time between two readings that the processors were busy: (kernel +
  user − idle) / (kernel + user), where kernel time includes idle time, kept within 0 to 100. It is 0 when no time
  passed or the idle time went backwards.
- **MON-041** The CPU tile shows "37%", the detail "Up <time since Windows started>" ("2 d 5 h", "3 h 12 min" or
  "45 min"), and a graph of the percentage.
- **MON-042** CPU cores usage is each logical processor's busy share, worked out like MON-040, in core order across
  every processor group. It is empty when the number of cores changed between two readings.
- **MON-043** The CPU cores tile shows the average of the cores ("41%"), the detail "8 logical cores" (or "1
  core") and one bar per core; with no core readings it is left as it was.
- **MON-044** Memory in use is the physical memory minus what is available. The Memory tile shows the share in use
  ("62%", 0% when the total is unknown), the detail "<used> of <total>" ("9.9 GB of 16 GB") and a graph of the
  percentage.
- **MON-045** GPU usage is worked out the way Task Manager does: each engine's use (an instance name from `luid_`
  on) is added up over every app, negative values counting as 0, and the busiest engine is the reading, kept
  within 0 to 100; 0 with no engines.
- **MON-046** The GPU tile shows "35%", the detail "Graphics" and a graph of the percentage; a reading without a
  GPU value leaves the tile as it was.

## Drives
- **MON-050** A Disk space tile shows "<free> free", the detail "<used>% of <total> used" ("71% of 476 GB used")
  and a bar filled to the used share. A reading that doesn't have its drive leaves the tile as it was.
- **MON-051** Disk activity is read from the Windows performance counters `\PhysicalDisk(_Total)\Disk Read
  Bytes/sec` and `\PhysicalDisk(_Total)\Disk Write Bytes/sec`, and GPU usage from `\GPU Engine(*)\Utilization
  Percentage`, by their English names so they work in every Windows language.
- **MON-052** The Disk activity tile shows the read and write speeds added up ("12 MB/s"), the detail "R <read> · W
  <write>" and a graph of the total; a reading without both speeds leaves the tile as it was.

## Network
- **MON-060** Network speed is the bytes received and sent per second, added up over the adapters, from their byte
  counts at two readings. An adapter that appeared, went away or whose count went backwards in between is left
  out; with no time between the readings the speed is 0.
- **MON-061** The adapters counted are those that are up and aren't loopback or tunnel adapters; the connection
  shown by Network info is the first of them with a gateway, by its name and first IPv4 address. [manual]
- **MON-062** The Network tile shows "↓ <download speed>", the detail "↑ <upload speed>" and a graph of both added
  up; its list row shows both ("↓ 2 MB/s  ↑ 300 KB/s").
- **MON-063** The Network info tile shows the local IPv4 address and, as its detail, the connection's name. Without
  a connection it shows "Offline" with the detail "No internet connection".

## Battery and clock
- **MON-070** The battery reading is the charge (whole percent), whether the PC is plugged in, whether it is
  charging, and, on battery, the time left when Windows knows it. A PC without a battery, or whose battery state
  is unknown, has no battery reading, and Battery tiles count as not available there. [manual]
- **MON-071** The Battery tile shows "64%", a bar filled to the charge, and the detail "Charging", "Plugged in",
  "<time> left" or "On battery", in that order of preference.
- **MON-072** Battery time reads "less than a minute" under 60 seconds, then "45 min", "2 h" or "3 h 12 min".
- **MON-073** The Clock tile shows the time in the user's short time format and the detail "<weekday>, <month and
  day>" ("Thursday, December 3"), with no graph.

## Units
- **MON-080** Sizes are shown like Explorer: 1024-based B, KB, MB, GB, TB, PB, with one decimal under 10 ("1.5
  KB", "3 GB") and whole numbers from 10 ("15 KB", "250 MB").
- **MON-081** Speeds are sizes per second ("1.2 MB/s"). With Show speeds in bits they are 8 times as many bits,
  1000-based: bps, Kbps, Mbps, Gbps, Tbps ("10 Mbps"). A negative speed counts as 0.
- **MON-082** Show speeds in bits (`MonitorNetworkBits`, off by default) applies to the Network and Disk activity
  tiles.

## Graphs
- **MON-090** A graph keeps the graph length divided by the update interval in readings (2 minutes at 2 seconds:
  60), at least 2 and at most 600; a tile not yet told keeps 60.
- **MON-091** When the graph length or the interval changes, a graph keeps its newest readings and drops the
  oldest beyond its new length.
- **MON-092** CPU, CPU cores, Memory and GPU graphs have a fixed top of 100%; Disk space and Battery bars are
  filled between 0 and 1.
- **MON-093** Network and Disk activity graphs scale to the largest reading they show, but at least 64 KB/s, so a
  quiet line stays near the bottom.
- **MON-094** A skipped reading (see MON-157) leaves a gap in the line graphs of every monitor that is on screen,
  but not in bars; a gap doesn't count toward the scale, and a graph with nothing drawn yet gets no gap.
- **MON-095** Graphs and bars use the monitor's color, or blue (#3B82F6) when it has none.
- **MON-096** A graph is a filled line that grows in from the right edge, with gaps as breaks in the line. [manual]
- **MON-097** A tile whose graph is turned off (`Graph` false) shows no graph, bar or bars.

## Warning colors
- **MON-100** CPU, CPU cores (by the average), GPU and Memory readings are amber from 75% and red from 90%.
- **MON-101** Disk space is amber from 90% used and red from 95% used.
- **MON-102** Battery is amber at 20% or less and red at 10% or less, and never while plugged in.
- **MON-103** Network, Disk activity, Network info and Clock readings never turn amber or red.
- **MON-104** Warning colors (`MonitorWarnColors`) are on by default; turned off, no reading changes color.
- **MON-105** On a dark fence body an amber reading is #FBBF24 and a red one #F87171; on a light body (a light
  color at least half opaque) #B45309 and #C81E1E.
- **MON-106** What a screen reader says for a reading ends in ", high" or ", very high" (Disk space: ", nearly
  full" or ", almost full"; Battery: ", low" or ", very low") at amber and red, whether warning colors are on or
  not.

## What a screen reader says
- **MON-110** CPU and GPU tiles read "<name>, 37 percent"; Memory "<name>, 62 percent used, <used> of <total>";
  CPU cores "<name>, 41 percent across 8 cores, busiest 97 percent".
- **MON-111** Disk space tiles read "<name>, <free> free of <total>"; Disk activity "<name>, reading <speed>, writing
  <speed>"; Network "<name>, receiving <speed>, sending <speed>".
- **MON-112** Network info reads "<name>, <connection>, local address <address>", or "<name>, offline"; Battery
  "<name>, 64 percent, <detail>"; Clock "<name>, <time>, <date>".

## Tiles on a monitor
- **MON-120** A monitor shows its tiles in the order of its list. A Disk space tile whose drive isn't in the latest
  reading is left off (unless the reading has no drives); GPU, CPU cores, Disk activity and Battery tiles are left
  off while this PC can't give them (see MON-140).
- **MON-121** Adding, removing or reordering tiles keeps the other tiles' graphs and their history.
- **MON-122** A monitor's fence menu has Add tile and Edit tiles…, calls Icon size "Tile size", and has no Open
  folder, Sort, system shortcuts, Open all, Close all or Add tab.
- **MON-123** Add tile lists every kind of tile in order, each with its description as tooltip. A kind already on
  the monitor is grayed out. Disk space has an entry per fixed drive ("<label> (C:)", or "C:" without a label),
  grayed out when that drive has a tile, and is itself grayed out when every drive has one. A kind this PC can't
  give reads "<title> (not on this PC)" and is grayed out.
- **MON-124** Choosing a tile in Add tile puts it at the end of the monitor, saves, and announces "Added <name>".
- **MON-125** A tile's right-click menu has Open details, Rename tile…, Show graph (Show bar for Disk space and
  Battery; none for Network info and Clock) checked when the graph shows, Show public IP (Network info only),
  Move earlier, Move later, Add tile, Edit tiles… and Remove tile (Delete).
- **MON-126** Move earlier and Move later swap the tile with its neighbor and save; they are grayed out on the
  first and last tile. Remove tile removes it, saves and announces "Removed <name>". Show graph turns the graph on
  or off and saves.
- **MON-127** Edit tiles… opens the Pickets window on Settings → System monitor, showing that monitor's tiles.
  [manual]
- **MON-128** Tile size Small, Medium and Large make tiles 124, 156 and 196 wide, their value text 17, 22 and 28,
  and their graphs 22, 30 and 40 high.
- **MON-129** With View → List a monitor shows one row per tile: its name, a small graph and a one-line reading,
  which is the value unless the kind has its own (MON-062, MON-162). A row's tooltip is the tile's detail line
  followed by "Double-click for more details", or just that without a detail.

## Opening details and the keyboard
- **MON-130** Double-clicking a tile, its Open details, or Enter on it opens: Disk space, the drive in Explorer;
  Network and Network info, Windows' network status settings; Battery, the battery saver settings; Clock, the date
  and time settings; every other tile, Task Manager. [manual]
- **MON-131** On a monitor the arrow keys move between tiles (up and down by a row of tiles, or one in a list),
  Home and End go to the first and last, Delete removes the focused tile and keeps the focus at its place, and
  the menu key opens its menu; Delete and Enter never act on desktop items there. [manual]

## What this PC can show
- **MON-140** GPU and Disk activity count as available until a check on the counter thread finds they aren't (no
  GPU counter, or one without engines; no disk read counter); then monitors drop those tiles and Settings marks
  them. CPU cores are available when Windows gives each processor's times. CPU, Memory, Disk space, Network,
  Network info and Clock are always available.
- **MON-141** GPU and Disk activity counters are only read on a thread of their own; a counter call that takes
  more than 15 seconds gives no reading, and from then on no counter is read.
- **MON-142** Readings come from Windows itself, with no extra software and no admin rights. [manual]
- **MON-143** After a counter call took too long, GPU and Disk activity count as not available until Pickets
  restarts, and the other tiles carry on. [manual]

## When monitors read
- **MON-150** Settings' Update every offers 1, 2, 5 or 10 seconds, 2 by default (`MonitorIntervalSeconds`); a
  value edited into config.json is kept within 1 to 10 seconds, as README says. A new interval applies to readings
  at once.
- **MON-151** Settings' Graph length offers 1, 2, 5 or 10 minutes, 2 by default (`MonitorHistoryMinutes`).
- **MON-152** Each reading reads only the kinds that some monitor's tiles show; the rest of the reading stays empty
  (0, no drives, no battery, no connection).
- **MON-153** A monitor that is open reads every kind of tile it has. Rolled up (and not peeking open), it reads
  only the kinds whose line graph is on, so a fence that peeks open shows the last few minutes; hidden or closed
  it reads nothing.
- **MON-154** While a monitor is rolled up, a reading changes only its graph tiles; the others keep their last
  values.
- **MON-155** Readings stop while no monitor reads anything and while the PC is locked, and start again (with a
  reading straight away) when one does and the PC is unlocked.
- **MON-156** A kind of tile that a monitor starts showing while readings run (a tile added, a monitor that appears,
  or a rolled-up one that opens or peeks open) gets its first reading straight away, not at the next interval; when a
  reading is still running then, the new one follows as soon as it ends.
- **MON-157** Nothing is read while a fullscreen app or game is in front or Windows is in presentation mode; that
  reading is skipped. [manual]
- **MON-158** A reading changes only the tiles of the kinds it was taken for: a tile whose kind it didn't read keeps
  what it showed ("…" before its first reading), its graph gets no point and a Disk space tile keeps its volume name;
  the Clock tile needs no reading, and made-up readings (MON-190) count as every kind.

## Public IP
- **MON-160** Show public IP (`MonitorPublicIp`) is off by default. With it off, nothing is asked and Network info
  shows the connection's name.
- **MON-161** Show public IP is one setting, switched in Settings → System monitor or by the Network info tile's
  Show public IP (with the tooltip "Asks Cloudflare's icanhazip.com for the address the internet sees (it sees
  your address too)"); the tile's switch turns the setting on or off (see MON-176).
- **MON-162** With it on, the Network info detail reads "Public <address>", "Public looking up…" while the answer
  for this connection is awaited, or "Public unavailable" when the lookup failed; its list row reads "<local> ·
  <public>" once the public address is known, and a screen reader hears ", public address <address>".
- **MON-163** The public address is asked of `https://ipv4.icanhazip.com/`, with a 10-second timeout and the
  User-Agent "Pickets/<version>".
- **MON-164** It is asked only while a Network info tile reads, never while offline, and never while a lookup is
  still running: when there is no answer for the current connection (a new local address) or the last answer is
  15 minutes old.
- **MON-165** Turning it off forgets the answer, so turning it on again asks at once; an answer that arrives after
  it was turned off is dropped.
- **MON-166** An answer counts only if it is a full IPv4 address (with dots) or an IPv6 address (with colons);
  anything else, such as "123", a web page or nothing, counts as a failed lookup.
- **MON-167** An answer only counts for the connection it was asked on: after switching networks the tile shows
  "looking up…" until the new answer, not the old network's address.
- **MON-168** A failed lookup on a new connection shows "unavailable"; a failed re-check on the same connection
  keeps showing the address it had.

## Settings → System monitor
- **MON-170** Settings → System monitor has Update every, Graph length, Show speeds in bits, Warning colors and Show
  public IP, then the tile editor; a new update interval or graph length applies to every monitor at once and is
  saved.
- **MON-171** The tile editor shows one monitor's tiles. With several monitors a button with the monitor's name
  and "▾" chooses which; the hint reads "Choose a monitor, then add, remove, rename and reorder its tiles.", with
  one monitor "Add, remove, rename and reorder this monitor's tiles.", and with none "You don't have a system
  monitor yet. Add one with New system monitor.".
- **MON-172** Each tile's row shows its name and, joined by " · ", its kind's title when it was renamed, the kind's
  description, and "not available on this PC" when this PC can't give it.
- **MON-173** A row has a Graph switch (Bar for Disk space and Battery; none for Network info and Clock) named
  "Show graph for <name>", and buttons named "Move <name> up", "Move <name> down", "Rename <name>" and "Remove
  <name>"; the up button is hidden on the first row and the down button on the last.
- **MON-174** The row's buttons and switch, and Add tile ▾ (the same choices as MON-123), change the monitor's
  tiles; the change shows on the monitor and is saved.
- **MON-175** Reset asks "Put the usual tiles back on “<name>”?" (OK or Cancel) and, on OK, gives the monitor the
  tiles of a new monitor (MON-010), without the user's names.
- **MON-176** Switching Show speeds in bits, Warning colors or Show public IP (in Settings or on a Network info
  tile) applies to every monitor at once and is saved. [manual]
- **MON-177** The "Add a tile" row in Settings → System monitor says "Readings this PC can't give are grayed out.
  You can also right-click a tile on the monitor."

## Monitors and desktop items
- **MON-180** A monitor holds no desktop items: items added or dropped on it are ignored, and config.json says so
  only through `IsMonitor` (no extra field).
- **MON-181** Repairing the fences leaves monitors alone, even one with the same name as a fence.
- **MON-182** While searching every fence, a monitor's tiles fade to 25% and count as no matches.
- **MON-183** A rolled-up monitor shows no item count.
- **MON-184** A system monitor without tiles, whether it opened that way or its last tile was removed, shows the
  hint "Pick what to show: fence menu → Add tile" while it is open; the hint goes away when a tile is added.
- **MON-185** A monitor is saved with `IsMonitor`, its `Tiles` and (from 1.13) its `Metrics`, and loads back the
  same.

## Screenshots
- **MON-190** For screenshots, made-up readings can replace the PC's: nothing on the PC is read any more, every
  kind of tile counts as available, and the readings are shown oldest first so graphs have history.
