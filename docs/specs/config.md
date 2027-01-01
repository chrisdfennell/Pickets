# Settings file (CFG)
Where Pickets keeps its settings and fences, how they are saved so a crash or a damaged file never loses them, moving
over from OpenFences, the sandbox for trying a build next to the installed Pickets, and starting with Windows.

## The settings file
- **CFG-001** Settings and fences are kept in `config.json` in the settings folder: `%AppData%\Pickets`, or
  `<sandbox>\AppData` in a sandbox (CFG-030). The folder is created when Pickets starts.
- **CFG-002** config.json is saved after every change, as indented JSON with enum values written as names
  (`"Theme": "System"`).
- **CFG-003** A save writes `config.json.tmp`, flushes it to disk and then swaps it in, so config.json is never
  half-written; the config.json it replaces is kept as `config.json.bak`. The very first save (no config.json yet)
  makes no backup. No `.tmp` file is left behind.
- **CFG-004** A save that fails is logged in the error log ("SaveConfig"), the temporary file is deleted and Pickets
  keeps running; config.json stays as it was.
- **CFG-005** Settings files from older versions that hold only a list of fences are read as those fences with
  default settings. Settings missing from config.json take their defaults.
- **CFG-006** A number that JSON can't hold (infinity or NaN) is saved in config.json as 0, so it never stops the
  settings from being saved; for a rule's number, 0 matches nothing (ORG-008), as infinity did.

## A damaged settings file
- **CFG-010** When config.json is missing but `config.json.bak` exists, Pickets starts from the backup without asking.
- **CFG-011** When config.json can't be read, it is renamed to `config.damaged-yyyyMMdd-HHmmss.json` in the same
  folder (never overwritten: when that name is taken, `-2`, `-3`… is added before `.json`), the fences and settings
  come from config.json.bak, and Pickets says "Your Pickets settings file was damaged, so your fences were restored
  from the last backup." followed by "The damaged file was kept as:" and its path.
- **CFG-012** When config.json can't be read and there is no readable backup, Pickets starts with a fresh layout and
  says "Your Pickets settings file couldn't be read and no backup was available, so Pickets is starting with a fresh
  layout.", also naming the damaged copy.
- **CFG-013** When neither config.json nor config.json.bak exists, it is a first start: Pickets starts with a new
  config (CFG-021).
- **CFG-014** When a damaged config.json can't be renamed, the next save replaces it without making it the backup:
  config.json.bak keeps the last good config.
- **CFG-015** A config.json (or config.json.bak) that holds `null` for `Options`, `Fences`, `Profiles` or `Rules` is
  read as if that entry were missing (CFG-005) and isn't treated as damaged; `null` entries in those lists are
  dropped, and a fence, tab, profile or rule whose list or name is `null` gets an empty list or its default name
  ("Fence", "Tab", "Profile"; a rule's fence "Documents").

## What config.json holds
- **CFG-020** config.json has five top-level entries: `Fences` (the fences on screen), `Options` (the settings),
  `Profiles` and `ActiveProfile` (see PROF-001) and `Rules` (the auto-organize rules, in order).
- **CFG-021** A new config has no fences, no profiles, no active profile and two rules: programs go to "Apps",
  anything else to "Documents".
- **CFG-022** The options this area owns default to: start with Windows off (`RunAtStartup`), update checks on
  (`CheckForUpdates`) and no skipped version (`SkippedVersion`).
- **CFG-023** Pickets saves `system`, `en-US` or a bundled tag such as `zh-Hans` in `Options.Language`.
  A first start without config.json or its backup uses `system`. A saved config or recovered backup with
  a missing, null or unknown language opens in English.

## Moving over from OpenFences
- **CFG-025** On the first start after the rename, `%AppData%\OpenFences` (fences, layouts, error log) is moved to
  `%AppData%\Pickets`, only when Pickets has no folder of its own yet; if the move fails, Pickets starts with a fresh
  folder. A sandbox never does this. [manual]
- **CFG-026** An "OpenFences" start-with-Windows entry is removed and replaced by Pickets' own. [manual]

## Sandbox
- **CFG-030** When the environment variable `PICKETS_SANDBOX` names a folder (spaces around it trimmed, a relative
  path made absolute), Pickets runs as a sandbox: settings, layouts and the error log go to `<folder>\AppData`, and
  `<folder>\Desktop` is the desktop. Both folders are created at start.
- **CFG-031** A sandbox's desktop is only `<folder>\Desktop`: the real and public desktops are not shown or changed,
  and new desktop files go there.
- **CFG-032** Without the variable (or with an empty one), the settings folder is `%AppData%\Pickets` and the desktop
  is the user's desktop plus the public desktop; new desktop files go to the user's desktop.
- **CFG-033** A sandbox runs next to the installed Pickets and next to sandboxes in other folders: its single-copy
  names get a suffix made from the folder (the same for the same folder in any letter case). A normal copy has no
  suffix.
- **CFG-034** A sandbox never checks for updates (see UPD-002).
- **CFG-035** A sandbox never writes or reads the start-with-Windows entry: it never starts with Windows. [manual]

## Start with Windows
- **CFG-040** Turning on "Start with Windows" (`RunAtStartup`) writes the startup command (CFG-043) to `Pickets`
  under `HKCU\Software\Microsoft\Windows\CurrentVersion\Run`. Turning it off deletes the entry. [manual]
- **CFG-041** At start, the startup entry is written again with the running Pickets.exe's path only when it belongs
  to this copy: when it is missing while the setting is on, when it already points at this Pickets.exe, or when the
  file it points at no longer exists (a moved or updated copy). An entry that points at another Pickets.exe that
  still exists (the installed copy, when a portable one starts) is left alone. The switch shows on whenever the entry
  exists.
- **CFG-042** Only turning "Start with Windows" itself on or off writes or deletes the startup entry; changing any
  other setting leaves it as it is, also when it points at another copy (CFG-041).
- **CFG-043** The startup command is the quoted path of the running executable followed by `--startup`. The refresh
  rules (CFG-041) compare the path alone, including for older entries without the argument.
