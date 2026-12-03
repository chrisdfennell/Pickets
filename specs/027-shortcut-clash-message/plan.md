# Implementation Plan: Pickets' own shortcuts clashing are named as such

**Branch**: `027-shortcut-clash-message` | **Date**: 2026-12-03 | **Spec**: [spec.md](spec.md)

**Input**: Feature specification from `/specs/027-shortcut-clash-message/spec.md`

## Summary

`ApplyHotkeySetting` registers the four shortcuts one after the other; Windows refuses the second registration of the
same keys, and `RegisterHotkey` reports any refusal as another app. Add a pure
`HotkeyText.RepeatedFrom(IReadOnlyList<(string Name, string Text)>)` that returns, for each shortcut, the name of an
earlier one with the same keys (or null), and `HotkeyText.RepeatMessage(text, name)`. `ApplyHotkeySetting` flags
repeats with that message and doesn't register them.

## Technical Context

**Language/Version**: C# 12 on .NET 8

**Primary Dependencies**: Win32 RegisterHotKey (unchanged)

**Storage**: N/A

**Testing**: unit tests in `tests/Pickets.Tests/Specs/ShortcutSpecTests.cs` on the pure functions (no real hotkeys)

**Target Platform**: Windows 10/11, x64 and arm64

**Project Type**: desktop app

**Performance Goals**: N/A

**Constraints**: tests never register the user's real shortcuts

**Scale/Scope**: two small functions, one loop

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

- **I. Living spec**: KEY-024 written first. Pass.
- **II. Spec Kit flow**: this folder. Pass.
- **III. Test-first, cited**: the tests fail first (functions missing, then the message). Pass.
- **IV–V**: no effect. Pass.
- **VI. Accessible and clear**: the message names the real cause. Pass.
- **VII. Simple**: pure functions. Pass.

## Project Structure

### Documentation (this feature)

```text
specs/027-shortcut-clash-message/
├── spec.md
├── checklists/requirements.md
├── plan.md              # This file
└── tasks.md
```

### Source Code (repository root)

```text
Pickets/Services/HotkeyText.cs                    # RepeatedFrom, RepeatMessage
Pickets/MainWindow.xaml.cs                        # ApplyHotkeySetting uses them
docs/specs/shortcuts.md                           # KEY-024
tests/Pickets.Tests/Specs/ShortcutSpecTests.cs    # KEY-024
```

**Structure Decision**: existing files only.

## Complexity Tracking

None.
