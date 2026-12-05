# Implementation Plan: A shortcut another app took while a shortcut box had focus is let go for good

**Branch**: `codex-review-fixes` | **Date**: 2026-12-05 | **Spec**: [spec.md](spec.md)

**Input**: Feature specification from `/specs/054-retaken-shortcut-let-go/spec.md`

## Summary

`GlobalHotkeys.Resume()` (`Pickets/Services/GlobalHotkeys.cs`) walks `_keys`; when `RegisterHotKey` fails it drops
the id from `_actions` only. The id stays in `_keys`, so the next `Suspend`/`Resume` pair registers it again if the
keys are free by then, with no action behind it; `Suspend` and `UnregisterAll` walk `_actions`, so nothing ever
releases it. Settings re-registers by disposing the old instance (`MainWindow.xaml.cs`), so the orphan survives that
too and the new registration is refused with a KEY-023 "already used by another app" message about Pickets itself.

Fix: drop the id from both `_actions` and `_keys` when re-registering fails (collect the failed ids first, then
remove them, so the dictionary isn't changed while it is enumerated). The shortcut then stays off until the next
full registration (KEY-022) or start, as KEY-027 says.

## Technical Context

**Language/Version**: C# 12 on .NET 8

**Primary Dependencies**: WPF `HwndSource`; Win32 `RegisterHotKey`/`UnregisterHotKey`

**Storage**: none

**Testing**: xUnit, `tests/Pickets.Tests/Specs/ShortcutSpecTests.cs`, with two message-only windows and a key
combination nobody uses (`Ctrl+Alt+Shift+F20`, not used by the other tests there), as the KEY-025 test does.

**Target Platform**: Windows 10/11, x64 and arm64

**Project Type**: desktop app

**Performance Goals**: n/a

**Constraints**: n/a

**Scale/Scope**: one method

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

- **I. Living spec**: KEY-027 added. Pass.
- **II. Spec Kit flow**: this folder. Pass.
- **III. Test-first, cited**: the KEY-027 assertions fail while the key record stays behind. Pass.
- **IV. User's files and desktop**: no effect. Pass.
- **V. Private and quiet**: Pickets no longer holds keys it doesn't use. Pass.
- **VI**: no effect. Pass.
- **VII. Simple**: one method changed, no new members. Pass.

## Project Structure

### Documentation (this feature)

```text
specs/054-retaken-shortcut-let-go/
├── spec.md
├── checklists/requirements.md
├── plan.md              # This file
└── tasks.md
```

No research.md, data-model.md or contracts: nothing unknown, no data, no interface.

### Source Code (repository root)

```text
Pickets/Services/GlobalHotkeys.cs                 # Resume drops the key record too
docs/specs/shortcuts.md                           # KEY-027
tests/Pickets.Tests/Specs/ShortcutSpecTests.cs    # KEY-027
```

**Structure Decision**: existing files only.

## Complexity Tracking

None.
