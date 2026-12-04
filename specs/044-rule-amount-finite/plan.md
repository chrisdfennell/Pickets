# Implementation Plan: An endless rule number can't stop the settings from being saved

**Branch**: `044-rule-amount-finite` | **Date**: 2026-12-04 | **Spec**: [spec.md](spec.md)

**Input**: Feature specification from `/specs/044-rule-amount-finite/spec.md`

## Summary

`RulesDialog.TrySave` accepted any `double.TryParse` result above 0, and .NET parses `1e400` and `∞` as infinity.
Move the check into a pure `RulesDialog.AmountProblem(kind, text, culture, out amount)` that also refuses anything
above 36500 (infinity included) with the new warning, and call it from `TrySave`. As a safety net, `MainWindow`'s
config `JsonOpts` gets a `double` converter that writes a number that isn't finite as 0 (reading is unchanged), so
`SaveConfig` can no longer throw on one.

## Technical Context

**Language/Version**: C# 12 on .NET 8

**Primary Dependencies**: WPF, System.Text.Json; no third-party packages

**Storage**: `config.json` (`Rules[].Amount`; any number written as 0 when it isn't finite)

**Testing**: unit tests: `AmountProblem` in `tests/Pickets.Tests/Specs/OrganizeSpecTests.cs` (ORG-037);
`SaveConfig` on a constructor-less MainWindow in a temp folder in `tests/Pickets.Tests/Specs/ConfigSpecTests.cs`
(CFG-006)

**Target Platform**: Windows 10/11, x64 and arm64

**Project Type**: desktop app

**Performance Goals**: N/A

**Constraints**: tests stay in temp folders (constitution IV)

**Scale/Scope**: one pure method, one small converter, two call sites

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

- **I. Living spec**: ORG-037 and CFG-006 written first. Pass.
- **II. Spec Kit flow**: this folder. Pass.
- **III. Test-first, cited**: both tests are seen failing before the fix. Pass.
- **IV. User's files and desktop**: settings are saved again where they silently weren't. Pass.
- **V. Private and quiet**: no effect. Pass.
- **VI. Accessible and clear**: the warning says what is allowed. Pass.
- **VII. Simple**: one pure method and one converter of a few lines; no dependency. Pass.

## Project Structure

### Documentation (this feature)

```text
specs/044-rule-amount-finite/
├── spec.md
├── checklists/requirements.md
├── plan.md              # This file
└── tasks.md
```

### Source Code (repository root)

```text
Pickets/Dialogs/RulesDialog.xaml.cs               # AmountProblem, TrySave uses it
Pickets/Models/AppConfig.cs                       # FiniteNumberConverter
Pickets/MainWindow.xaml.cs                        # JsonOpts gets the converter (one line)
docs/specs/organize.md                            # ORG-037
docs/specs/config.md                              # CFG-006
tests/Pickets.Tests/Specs/OrganizeSpecTests.cs    # ORG-037
tests/Pickets.Tests/Specs/ConfigSpecTests.cs      # CFG-006
```

**Structure Decision**: existing files only.

## Complexity Tracking

None.
