# Implementation Plan: A damaged settings file never costs the last good backup

**Branch**: `fix/spec-bugs` | **Date**: 2026-12-03 | **Spec**: [spec.md](spec.md)

**Input**: Feature specification from `/specs/002-damaged-config-keeps-backup/spec.md`

**Note**: Written after the fact. The change was made and committed as 9d1a5dc before Pickets adopted Spec Kit.

## Summary

`MainWindow.FreeDamagedPath(dir, now)` picks the first free name `config.damaged-yyyyMMdd-HHmmss.json`, then `-2`,
`-3`…, and `LoadConfig` uses it instead of a fixed name. When the rename still fails, `LoadConfig` sets
`_skipBackupOnce`; `SaveConfig` then calls `File.Replace` with no backup name, so the damaged config.json is replaced
without becoming config.json.bak, and clears the flag after a successful write.

## Technical Context

**Language/Version**: C# 12 on .NET 8 (`net8.0-windows`)

**Primary Dependencies**: WPF with a little WinForms; no third-party packages in the app

**Storage**: `config.json` in `%AppData%\Pickets` with `config.json.bak`; this change touches how a damaged
config.json is set aside and when the backup is written, not what config.json holds

**Testing**: xUnit: `tests/Pickets.Tests` (unit) and `tests/Pickets.UiTests` (real windows)

**Target Platform**: Windows 10 and 11, x64 and arm64

**Project Type**: desktop app

**Performance Goals**: none new; a save is still one `File.Replace`

**Constraints**: tests work in a temp folder, never in `%AppData%\Pickets`

**Scale/Scope**: 1 source file, 1 living spec area (CFG), 1 test file

## Constitution Check

| Principle | Check | Result |
|-----------|-------|--------|
| I. Living spec is the source of truth | CFG-011 changed and CFG-014 added in `docs/specs/config.md` | Pass |
| II. Every change goes through Spec Kit | Made before Spec Kit was adopted; this folder is its record | Recorded after the fact |
| III. Test-first, tests name what they check | `ConfigSpecTests.A_damaged_copy_never_overwrites_an_earlier_one` (CFG-011) and `A_damaged_config_that_stayed_in_place_never_becomes_the_backup` (CFG-014) cite the IDs at real assertions | Pass |
| IV. The user's files and desktop come first | Enforces "a backup that a damaged file can never overwrite"; tests use a temp folder | Pass |
| V. Private and quiet | No network, nothing new runs | Pass |
| VI. Accessible and clear | Messages unchanged | Pass |
| VII. Simple | One static helper and one flag in the existing `MainWindow`; no project, dependency or abstraction | Pass |

## Project Structure

### Documentation (this feature)

```text
specs/002-damaged-config-keeps-backup/
├── spec.md
├── checklists/
│   └── requirements.md
├── plan.md              # This file
└── tasks.md
```

No research.md, data-model.md, quickstart.md or contracts/: a small fix with no open questions and no new data.

### Source Code (repository root)

```text
Pickets/
└── MainWindow.xaml.cs            # FreeDamagedPath, _skipBackupOnce, LoadConfig, SaveConfig
docs/specs/config.md              # CFG-011, CFG-014
tests/Pickets.Tests/Specs/ConfigSpecTests.cs
```

**Structure Decision**: The existing single WPF app. The naming moves into the static `FreeDamagedPath` so a unit
test checks it directly; the save path is tested through `SaveConfig` on a settings window in a temp folder.

## Complexity Tracking

No Constitution Check violations to justify.
