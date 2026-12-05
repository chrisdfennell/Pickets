# Implementation Plan: Shortcut boxes let Tab through and can record Pickets' own keys

**Branch**: `047-shortcut-box-keys` | **Date**: 2026-12-04 | **Spec**: [spec.md](spec.md)

**Input**: Feature specification from `/specs/047-shortcut-box-keys/spec.md`

## Summary

`HotkeyBox_PreviewKeyDown` in `Pickets/MainWindow.Hub.cs` set `e.Handled = true` before looking at the key. It now
first asks the new pure `HotkeyText.MovesFocus(modifiers, key)` (Tab with no modifier other than Shift) and lets such
a key through. `GlobalHotkeys` gets `Suspend()` (unregisters every shortcut with Windows but keeps their ids, keys and
actions) and `Resume()` (registers them again under the same ids); the boxes' `GotKeyboardFocus` suspends and
`LostKeyboardFocus` resumes. Recording a new shortcut still re-registers everything through `ApplyHotkeySetting`.

## Technical Context

**Language/Version**: C# 12 on .NET 8

**Primary Dependencies**: WPF, user32 RegisterHotKey/UnregisterHotKey; no third-party packages

**Storage**: none new

**Testing**: unit tests in `tests/Pickets.Tests/Specs/ShortcutSpecTests.cs` on a constructor-less MainWindow with
real `GlobalHotkeys` on message-only windows, using rare combinations (`Ctrl+Alt+Shift+F21`) nobody else holds

**Target Platform**: Windows 10/11, x64 and arm64

**Project Type**: desktop app

**Performance Goals**: N/A

**Constraints**: tests never register the user's real shortcuts

**Scale/Scope**: one pure function, two small methods, three handler edits

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

- **I. Living spec**: KEY-025 and KEY-026 written first. Pass.
- **II. Spec Kit flow**: this folder. Pass.
- **III. Test-first, cited**: both tests fail first. Pass.
- **IV–V**: no effect. Pass.
- **VI. Accessible and clear**: removes a keyboard trap. Pass.
- **VII. Simple**: no new types. Pass.

## Project Structure

### Documentation (this feature)

```text
specs/047-shortcut-box-keys/
├── spec.md
├── checklists/requirements.md
├── plan.md              # This file
└── tasks.md
```

### Source Code (repository root)

```text
Pickets/Services/HotkeyText.cs                    # MovesFocus
Pickets/Services/GlobalHotkeys.cs                 # Suspend, Resume
Pickets/MainWindow.Hub.cs                         # HotkeyBox_GotFocus, _LostFocus, _PreviewKeyDown
docs/specs/shortcuts.md                           # KEY-025, KEY-026
tests/Pickets.Tests/Specs/ShortcutSpecTests.cs    # KEY-025, KEY-026
```

**Structure Decision**: existing files only.

## Complexity Tracking

None.
