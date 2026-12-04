# Implementation Plan: An update keeps the desktop shortcut choice

**Branch**: `050-update-keeps-shortcut-choice` | **Date**: 2026-12-04 | **Spec**: [spec.md](spec.md)

**Input**: Feature specification from `/specs/050-update-keeps-shortcut-choice/spec.md`

## Summary

`Package.wxs` gives `DESKTOPSHORTCUT` the default `1` in the Property table, and the desktop shortcut component is
conditioned on `DESKTOPSHORTCUT = "1"`. The in-app updater (and winget) run the new MSI with `/passive`, so the
default applies and the MajorUpgrade installs the shortcut again.

Fix in the MSI:

1. `DESKTOPSHORTCUT` keeps `Secure="yes"` but loses its `Value`.
2. AppSearch looks for the shortcut the old version made: property `PICKETSDESKTOPLNK` from a `DirectorySearch`
   `Path="[DesktopFolder]" Depth="0"` with a `FileSearch Name="Pickets.lnk"`. `DesktopFolder` is the Public desktop
   for the per-machine package (ALLUSERS=1) and the user's desktop for the per-user one, so each searches where it
   installs. AppSearch runs before RemoveExistingProducts, so the old shortcut is still there.
3. `SetProperty Id="DESKTOPSHORTCUT" Value="1" After="AppSearch" Sequence="first"` with the condition
   `NOT DESKTOPSHORTCUT AND NOT (WIX_UPGRADE_DETECTED AND NOT PICKETSDESKTOPLNK)`: a value given on the command line
   wins; a first install defaults to 1; an upgrade defaults to 1 only when the shortcut is there.
   `Sequence="first"` runs it once (in the UI sequence with the wizard, else in the execute sequence), so a box
   unticked in the wizard stays unticked.

The component condition and the checkbox are unchanged. `UpdateService` is unchanged.

## Technical Context

**Language/Version**: WiX Toolset 5 (`Package.wxs`); C# 12 on .NET 8 for tests

**Primary Dependencies**: WixToolset.Sdk 5.0.2, WixToolset.UI.wixext (unchanged)

**Storage**: none (the desktop itself is the record)

**Testing**: `tests/Pickets.Tests/Specs/UpdateSpecTests.cs` reads `Package.wxs` as XML and evaluates the
SetProperty condition for each case with a small MSI-condition evaluator (NOT, AND, OR, parentheses, `=`)

**Target Platform**: Windows 10/11, x64 and arm64

**Project Type**: desktop app installer

**Performance Goals**: N/A

**Constraints**: both MSIs (per-machine and per-user) from the one file; UpgradeCodes unchanged

**Scale/Scope**: one property, one search, one SetProperty

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

- **I. Living spec**: UPD-044 narrowed to a first install, UPD-048 new, written first. Pass.
- **II. Spec Kit flow**: this folder. Pass.
- **III. Test-first, cited**: the UPD-048 test evaluates the installer's rule for an upgrade without the shortcut and
  fails on today's `Package.wxs` (no rule, the default 1 applies). Pass.
- **IV. The user's desktop comes first**: what the user removed stays removed. Pass.
- **V–VI**: no effect. Pass.
- **VII. Simple**: no custom action code, no registry value; three elements. Pass.

## Project Structure

### Documentation (this feature)

```text
specs/050-update-keeps-shortcut-choice/
├── spec.md
├── checklists/requirements.md
├── plan.md              # This file
└── tasks.md
```

### Source Code (repository root)

```text
Pickets.Installer/Package.wxs                      # DESKTOPSHORTCUT default, AppSearch, SetProperty
docs/specs/updates.md                              # UPD-044, UPD-048
tests/Pickets.Tests/Specs/UpdateSpecTests.cs       # UPD-044, UPD-048
```

**Structure Decision**: existing files only.

## Complexity Tracking

None.
