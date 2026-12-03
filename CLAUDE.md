# Pickets: working rules

Pickets is spec-driven. `docs/specs/` says what Pickets does, as numbered requirements; the tests say which
requirement they check; CI fails when the two drift apart. Don't veer from this, whatever the size of the change.

## Every change starts in the spec

A feature, a bug fix, a GitHub issue, a "small tweak": the order is always the same.

1. **Spec.** Find the area file in `docs/specs/` (the index is `docs/specs/README.md`; the map below says which
   area a source file belongs to) and change it first:
   - new behavior gets a **new number** (next free one in its section; a new section starts at the next multiple
     of ten);
   - changed behavior: edit the requirement's text when the ID still means the same thing; otherwise strike the
     old one through and add a new number: `- ~~**FENCE-012**~~ Retired in 1.18.0, replaced by FENCE-031.`
   - a bug: when a requirement describes the buggy behavior, fix the requirement first; when none covers it, add
     one for the right behavior;
   - **never reuse a number, never delete a requirement.**
2. **Test.** Write or change a test that names the ID at an assertion that fails without the change:
   `Assert.True(ok, "FENCE-031 ...")`, or `// FENCE-031 <what>` on the line directly above an `Assert.Equal`.
   Never cite an ID without such an assertion. Unit tests (`tests/Pickets.Tests`) first; `tests/Pickets.UiTests`
   only when a real window is needed. `[manual]` only for what needs the app on a real desktop (look and feel,
   Win32 z-order, real shell menus, real gestures); split the logic out and test it. `[todo]` = agreed, not built.
3. **Code.** Then make the change. Nothing ships that the spec doesn't say.
4. **Docs.** When README.md states a number or promises a feature, a requirement says the same thing; update both
   together.

## Before every commit

```powershell
pwsh tools/spec-check.ps1                       # strict: 0 untested, 0 problems (CI runs the same check)
dotnet test tests/Pickets.Tests -c Release
dotnet test tests/Pickets.UiTests -c Release    # when windows, the app's start-up or the desktop changed
```

The pre-commit hook runs the spec check; turn it on once per clone with `git config core.hooksPath .githooks`.

## Format

Fixed by DTM-Mods/.github `ci/README.md`, section "Specs" (and `ci/sdd-playbook.md`):
`# Area name (PREFIX)`, a short intro, `##` sections, one requirement per list item
`- **PREFIX-NNN** <one observable, testable statement>`, optional `[manual]` / `[todo]` at the end. A requirement
says what the user sees or what `config.json` stores: values, defaults, limits, edge cases. Never "works
correctly". Don't end a requirement's text with something in square brackets other than the tag.

## Which spec a source file belongs to

| Source | Spec |
|--------|------|
| FenceWindow (fence parts), FenceModel, FenceSnapper, FenceStacks, WindowBlur | `fences.md` FENCE, `style.md` STYLE |
| FenceTabs | `tabs.md` TAB |
| FenceWindow (tiles), FenceItem, FenceTiles, AppCloser, ItemDetails, RecycleBin, Shell*, IconHelper, SystemShortcuts, SerialWorker | `items.md` ITEM |
| SearchWindow, QuickLookWindow, FencesInFront | `find.md` FIND |
| Desktop*, ShowDesktopWatcher, ScreenOverlay, FenceRepair, App (icon restore, command line) | `desktop.md` DESK |
| DesktopRules, DesktopOrganizer, RulesDialog | `organize.md` ORG |
| PortalFilter, PortalFilterDialog, FenceWindow (portal parts) | `portals.md` PORTAL |
| SystemMonitor, Pdh, MonitorLayout, MonitorTile, MonitorTiles, Sparkline, *.Monitor.cs | `monitor.md` MON |
| MainWindow, MainWindow.Hub, App, Theme, TrayMenuTheme, DarkTitleBar, dialogs, Themes/ | `app.md` APP |
| GlobalHotkeys, HotkeyText, KeyboardHelpWindow | `shortcuts.md` KEY |
| UndoHistory, MainWindow.Undo | `undo.md` UNDO |
| Accessibility, automation peers, high contrast | `access.md` A11Y |
| MainWindow.Profiles, ProfileSchedule | `profiles.md` PROF |
| LayoutSnapshots, ScreenLayout, export/import | `layouts.md` LAYOUT |
| AppConfig (load/save/backup), LegacyMigration, Sandbox, StartupHelper | `config.md` CFG |
| UpdateService, UpdateDialog, Pickets.Installer | `updates.md` UPD |
| Diagnostics, error log | `support.md` DIAG |
| .github/workflows, Pickets.csproj version, docs/RELEASING.md | `release.md` REL |

A requirement that touches two areas lives in one, with "(see FENCE-020)" pointing to the other.

## Also

- **American English** everywhere people read: UI strings, README, specs, release notes, commit messages (color,
  gray, center, canceled, dialog, recognized). The spec check reports British words. Don't rename settings keys
  in `config.json` for spelling; change only the text users read.
- **Shipping:** feature branch → PR → CI green (x64 + arm64, tests, spec check) → squash-merge → bump `<Version>`
  in `Pickets/Pickets.csproj` → tag `vX.Y.Z`. A requirement retired or added names the version it changed in.
- **Tests stay offline and sandboxed:** never the real desktop, `%AppData%\Pickets`, the network, or the user's
  running Pickets; use temp folders and `PICKETS_SANDBOX`.
- No Claude attribution anywhere (commits, PRs, release notes).
