# Updates and installers (UPD)
How Pickets finds a newer release on GitHub, offers it and installs it on request while keeping the fences, how it
tells which kind of install it is, and the two installers built from `Pickets.Installer`.

## Checking for updates
- **UPD-001** Pickets asks GitHub for the latest release of `chrisdfennell/Pickets`
  (`https://api.github.com/repos/chrisdfennell/Pickets/releases/latest`), sending the User-Agent
  `Pickets-Updater/<version>` and accepting `application/vnd.github+json`.
- **UPD-002** The first automatic check is 10 seconds after Pickets starts and then one every 24 hours, each only
  while Settings → "Check for updates automatically" (`CheckForUpdates`, on by default) is on. A sandbox never
  checks.
- **UPD-003** Settings → "Check now" (or "Check for Updates…" in the tray menu) checks at once, whatever the
  setting. When there is nothing newer it says "You're up to date (version <x.y.z>).", and when the check fails
  "Couldn't check for updates:" with the reason. [manual]
- **UPD-004** An automatic check that fails (offline, rate-limited, an error from GitHub) says nothing; the failure
  is logged ("Update check").
- **UPD-005** A draft or prerelease is never offered.
- **UPD-006** A release is offered only when its tag is a newer version than the running one. A leading `v` or `V`
  and anything from a `+` or `-` on are ignored, and missing parts count as 0 (1.2 is 1.2.0.0); a tag that isn't a
  version offers nothing.
- **UPD-007** The running version is the app's informational version (the version it was built with, see REL-012).
- **UPD-008** An offered update carries the release notes (the release's text), its release page (or
  `https://github.com/chrisdfennell/Pickets/releases` when GitHub gives none), the installer for this kind of install
  and architecture (UPD-031), matched ignoring case, and that installer's SHA-256 when GitHub publishes a `sha256:`
  digest for it. Without a matching installer the update has none.
- **UPD-009** Automatic checks stay quiet about a version the user skipped; "Check now" offers it anyway. Only one
  update window is open at a time.

## The update window
- **UPD-010** The window (titled "Pickets Update") says "Pickets <x.y.z> is available", shows the release notes under
  "What's new" (trimmed, or "No release notes." when there are none) and has the buttons "Skip this version",
  "Later" and the install button.
- **UPD-011** A portable copy says "You have <x.y.z>. This copy wasn't installed with the installer, so download the
  new version from the release page." and its button "Open download page" opens the release page and closes the
  window.
- **UPD-012** An installed copy with an installer in the release says "You have <x.y.z>. Installing closes Pickets,
  updates it, and starts it again. Your fences are kept.", with " (Windows will ask for permission)" after "updates
  it" for an install for everyone, and its button is "Install now". [manual]
- **UPD-013** "Skip this version" and "Later" (or Esc) close the window without installing.
- **UPD-014** After "Skip this version", Pickets stores the version as `SkippedVersion` (x.y.z) in config.json.
  [manual]
- **UPD-015** An installed copy offered a release without an installer for this copy says "You have <x.y.z>. This
  release has no installer for this copy, so download the new version from the release page.", with the same "Open
  download page" button.

## Installing
- **UPD-020** "Install now" downloads the installer to `%TEMP%\Pickets-Update` as `Pickets-<x.y.z>-<arch>.msi` (or
  `Pickets-<x.y.z>-<arch>-user.msi` for a just-for-me install), showing its progress.
- **UPD-021** When the release publishes a SHA-256 for the installer and the download doesn't match it, the download
  is deleted and the update stops with "The downloaded update didn't match its published checksum, so it wasn't
  installed." An update without an installer stops with "This release has no installer for this PC."
- **UPD-022** A failed download shows "The update couldn't be downloaded:" with the reason in the window and lets the
  user try again; closing the window cancels the download. [manual]
- **UPD-023** After the download, a hidden PowerShell helper waits up to 60 seconds for Pickets to exit, runs
  `msiexec /i "<installer>" /passive /norestart /l*v "<folder>\install.log"` (the log next to the installer), waits
  for it, then starts Pickets again from the same path. Paths with quotes are passed safely.
- **UPD-024** Pickets then closes normally (fences saved, desktop icons back) so the installer can replace it; an
  install for everyone shows one Windows permission prompt, a just-for-me install none. If the helper can't be
  started, Pickets says "The update couldn't be started:" with the reason and keeps running. [manual]
- **UPD-025** A download fails when nothing arrives for 60 seconds, while waiting for the server's answer or partway
  through the file, with the reason "Nothing arrived from the server for 60 seconds."; a download that keeps
  arriving, however slowly, never times out.
- **UPD-026** Only closing the window ends a download quietly; a download that fails any other way, a canceled or
  timed-out request included, shows "The update couldn't be downloaded: <reason>" (UPD-022).

## Install kinds
- **UPD-030** The kind of install comes from where Pickets runs, ignoring case: inside Program Files or Program Files
  (x86) is an install for everyone, inside `%LocalAppData%\Programs` a just-for-me install, anywhere else portable. A
  folder that only starts with the same name (`Program FilesX`, `ProgramsOld`) doesn't count.
- **UPD-031** Each kind updates from its own installer: `Pickets-<arch>.msi` for everyone (and when looking for a
  portable copy), `Pickets-<arch>-user.msi` just for me; `<arch>` is `arm64` on ARM64 and `x64` otherwise.

## The installers
- **UPD-040** Both installers come from `Pickets.Installer/Package.wxs`: product "Pickets" by "Fennell", the version
  passed in by the build, the app icon in Add/Remove Programs and the help link
  `https://github.com/chrisdfennell/Pickets`. They hold the whole published app folder, compressed into the MSI.
- **UPD-041** The installer for everyone is per-machine (so Windows asks for admin rights) and installs to
  `Program Files\Pickets` (the 64-bit Program Files on 64-bit Windows). The just-for-me installer
  (`-p:PerUser=true`) is per-user and installs to `%LocalAppData%\Programs\Pickets` without asking.
- **UPD-042** The two kinds have fixed UpgradeCodes that never change: for everyone
  `B8E7B0C2-2F4A-4C9E-9D3F-7A1E6C5D4B30`, just for me `5F1D3C9A-7B2E-4E84-A6C1-0D9B8E2F4A71`. A newer installer of the
  same kind replaces the installed version in place; an older one stops with "A newer version of [ProductName] is
  already installed."
- **UPD-043** The Start menu gets "Pickets" and "Pickets - Restore desktop icons" (Pickets.exe with
  `--restore-icons`, "Show your desktop icons again if Pickets stopped unexpectedly").
- **UPD-044** A first install makes a "Pickets" desktop shortcut unless "Create a desktop shortcut" is unticked on
  the setup's Options page, or `DESKTOPSHORTCUT=0` is given to a silent install.
- **UPD-045** The setup wizard goes Welcome → Options → ready to install → install → finish; Modify isn't offered in
  Add/Remove Programs.
- **UPD-046** Without a version from the build, the installers are version 1.0.0.0; the installer project builds the
  for-everyone kind unless `PerUser` is `true`, and each kind keeps its own intermediate files.
- **UPD-047** To switch kinds, the user uninstalls one and installs the other; fences and settings stay because they
  live in `%AppData%\Pickets`, not in the install folder. [manual]
- **UPD-048** An upgrade over an installed Pickets (the in-app update, `winget upgrade` or a newer installer) makes
  the desktop shortcut only when a "Pickets" shortcut is on that desktop now (the Public desktop for the installer
  for everyone, the user's own for just me), so one that was unticked or deleted stays gone; `DESKTOPSHORTCUT=1` or
  `0` given to the upgrade decides instead.
