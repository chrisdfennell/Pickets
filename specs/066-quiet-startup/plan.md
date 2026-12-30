# Implementation plan for silent startup

[Feature specification](spec.md)

## Summary

Use one startup command for both sign-in modes. Read the preference from the usual settings after the main
window has initialized fences, the tray and shortcuts. Skip the initial Show for silent starts. Keep manual
activation, the welcome tour and icon recovery working. Skip saving placement for a window that never opened.
Resolve a missing `StartSilently` choice after checking the Windows startup entry and before binding Settings.
Keep existing startup users opted out. Only set the main window as an input dialog's owner when it is visible.

## Technical context

.NET 8, WPF and xUnit. Bind the nested row's visibility directly to the parent switch so clicking it updates the
page immediately. Use the existing setting change handler and compare only executable paths on startup refresh.

Use the existing localized setting styles and resource keys for the parent switch. Add a title and hint for
the child switch to all 27 catalogs. Keep language selection before XAML initialization on the first run.

## Constitution check

The living spec and failing tests precede code. No changes to desktop ownership, networking or file operations.
Use the accessible SettingSwitch and sandbox process tests. No new packages or projects.

## Project structure

- Pickets/Models/AppConfig.cs and Pickets/MainWindow.xaml for the saved preference and switch.
- Pickets/Services/StartupHelper.cs, Pickets/App.xaml.cs and Pickets/MainWindow*.cs for startup and restore.
- Pickets/Dialogs/InputDialog.xaml.cs for prompts before the main window opens.
- docs/specs/app.md, docs/specs/config.md, README.md and tests in both test projects.

## Complexity tracking

No new dependencies or services.
