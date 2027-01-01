# Feature Specification: Start silently with Windows

**Feature** `066-quiet-startup` · **Created** 2026-12-30

## User Scenarios & Testing

### User Story 1 - Choose what opens at sign-in (P1)

1. **Given** I am new to Pickets or have not enabled Start with Windows, **when** I first turn it on,
   **then** Start silently appears below it, already on.
2. **Given** I turn Start silently off, **when** I turn Start with Windows off and back on, **then** the second
   switch disappears and returns with my choice intact.
3. **Given** a silent start at sign-in, **when** I open Pickets myself, **then** the running window comes up.
4. **Given** a translated interface, **when** I enable startup, **then** both switches and their descriptions use the selected language (APP-131).
5. **Given** I already use Start with Windows and have no saved Start silently choice, **when** I upgrade,
   **then** the window still opens at sign-in until I opt in.
6. **Given** I signed in silently with global shortcuts off, **when** I rename a fence before opening Pickets,
   **then** the input dialog opens and I can save the new name without opening the main window.

### Edge Cases

A first run still offers the welcome tour. A delayed Windows launch leaves an existing session alone.
An old startup entry gains the sign-in argument when its own copy refreshes it.

## Requirements

### Functional Requirements

- **FR-001** Show and save the nested switch under Start with Windows (APP-036).
- **FR-002** Distinguish sign-in from manual launches, including repeat launches (APP-045, APP-071, APP-073).
- **FR-003** Keep startup registration compatible with older entries and portable copies (CFG-040, CFG-043).
- **FR-004** Localize the new setting and its description in all bundled languages (APP-125, APP-131).
- **FR-005** Allow input dialogs to open before the main window has been shown (APP-046).

### Key Entities

`StartSilently` is a saved preference. `--startup` identifies a launch by Windows.

## Living Spec Changes

| Requirement | Area file | Change | Text in docs/specs |
|-------------|-----------|--------|--------------------|
| APP-036 | docs/specs/app.md | new | General shows `Start silently` (`StartSilently`) under `Start with Windows` only while the latter is on. It defaults to on for new users and anyone enabling startup later. Existing startup users without a saved choice keep it off. Turning the parent off preserves the saved choice. |
| APP-045 | docs/specs/app.md | new | With both switches on, signing in starts the fences and tray icon without showing the Pickets window, its taskbar button or the minimize hint. A first run, a manual launch or signing in with `Start silently` off opens the window as usual. |
| APP-046 | docs/specs/app.md | new | After a silent sign-in, renaming a fence works before the main window has ever opened, even with global shortcuts off. Input dialogs center on the screen when the main window is hidden. |
| APP-071 | docs/specs/app.md | change | Manually starting Pickets again while it runs brings the running copy's window back as it was before it was hidden (maximized again if it was): shown, no longer minimized, in the taskbar and activated; a window that is already open keeps its state (a maximized one stays maximized). The new copy quits at once without changing anything. |
| APP-073 | docs/specs/app.md | new | A second launch by Windows at sign-in leaves the running copy's window as it is and quits. |
| CFG-040 | docs/specs/config.md | change | Turning on "Start with Windows" (`RunAtStartup`) writes the startup command (CFG-043) to `Pickets` under `HKCU\Software\Microsoft\Windows\CurrentVersion\Run`. Turning it off deletes the entry. [manual] |
| CFG-043 | docs/specs/config.md | new | The startup command is the quoted path of the running executable followed by `--startup`. The refresh rules (CFG-041) compare the path alone, including for older entries without the argument. |

## Success Criteria

### Measurable Outcomes

A silent sign-in shows zero main windows. Opening Pickets manually then shows one main window in the same process.
A saved choice survives disabling startup and restarting the app.

## Assumptions

An existing Windows startup entry counts as enabled even if the saved setting is off. Update checks,
error messages and welcome behavior stay as they are.
