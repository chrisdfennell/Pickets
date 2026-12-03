# Implementation Plan: Age rules with a huge number or a vanished item

**Branch**: `fix/spec-bugs` | **Date**: 2026-12-03 | **Spec**: [spec.md](spec.md)

**Input**: Feature specification from `/specs/003-age-rule-limits/spec.md`

**Note**: Written after the fact. The change was made and committed as 9a1e55a before Pickets adopted Spec Kit.

## Summary

`DesktopRules.ResolveTargetFence` computed the cutoff as `now.AddDays(-amount)`, which throws for a number reaching
back before `DateTime.MinValue`. A new `AgeCutoff(now, days)` returns `DateTime.MinValue` for such a number (nothing
is older than it), so the rule matches nothing and the loop goes on. `LastWrite` now returns `DateTime.MaxValue`
("never old") for a path that no longer exists, instead of the 1601 date Windows reports.

## Technical Context

**Language/Version**: C# 12 on .NET 8 (`net8.0-windows`)

**Primary Dependencies**: WPF with a little WinForms; no third-party packages in the app

**Storage**: `config.json` in `%AppData%\Pickets` with `config.json.bak`; rules are read from it, nothing new is
stored

**Testing**: xUnit: `tests/Pickets.Tests` (unit) and `tests/Pickets.UiTests` (real windows)

**Target Platform**: Windows 10 and 11, x64 and arm64

**Project Type**: desktop app

**Performance Goals**: none new; one extra exists check per item for an age rule

**Constraints**: tests use files in a temp folder

**Scale/Scope**: 1 source file, 1 living spec area (ORG), 1 test file

## Constitution Check

| Principle | Check | Result |
|-----------|-------|--------|
| I. Living spec is the source of truth | ORG-006 changed in `docs/specs/organize.md` | Pass |
| II. Every change goes through Spec Kit | Made before Spec Kit was adopted; this folder is its record | Recorded after the fact |
| III. Test-first, tests name what they check | `RulesTests.A_huge_number_of_days_matches_nothing_and_the_next_rule_still_runs` (3 cases) and `An_item_that_is_gone_is_never_old` cite ORG-006 at real assertions | Pass |
| IV. The user's files and desktop come first | Rules only decide which fence shows an item; no file is touched; tests use a temp folder | Pass |
| V. Private and quiet | No network, nothing new runs | Pass |
| VI. Accessible and clear | No UI text changed | Pass |
| VII. Simple | One static helper in the existing `DesktopRules`; no project, dependency or abstraction | Pass |

## Project Structure

### Documentation (this feature)

```text
specs/003-age-rule-limits/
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
└── Services/
    └── DesktopRules.cs           # AgeCutoff, LastWrite, ResolveTargetFence
docs/specs/organize.md            # ORG-006
tests/Pickets.Tests/RulesTests.cs
```

**Structure Decision**: The existing single WPF app; the fix stays inside `DesktopRules`, and the tests sit with the
other rule tests in `tests/Pickets.Tests/RulesTests.cs`.

## Complexity Tracking

No Constitution Check violations to justify.
