# Implementation plan for issue #30

**Branch**: `056-localization-pilot` | **Date**: 2026-12-25 | [Specification](spec.md)

## Summary

Read the existing configuration once, including backup recovery, before constructing the main window's
controls. Resolve the UI language for this launch only. Reuse the General row style, checked menu and
immediate config save. The saved selection can differ from the running language until the next launch.

## Technical context

C# 12, .NET 8, WPF, WinForms tray and xUnit on Windows 10/11. Build both the regular output and bundled
EXE. No new package, project, online lookup, background work, updater change or file migration.

- `AppOptions.Language` defaults to US English for existing data. Only the true first run picks the
  system setting. Keep settings page tags, file paths and rule targets out of resources.
- The SDK compiles string-only catalogs to satellite assemblies. Derive available cultures from the
  resource file names at build time and retain that list in assembly metadata, also in a single file.
- Use an explicit UI culture with ResourceManager. Keep the process's number and date culture intact.
  US English is the neutral catalog. A language names itself so the picker is readable in any locale.
- Share lookups between MainWindow XAML, MainWindow.Hub, the tray and version formatting. Provide the
  pending choice and restart hint to screen readers. Test the actual config, language menu, resources,
  accessibility names, restored page and sandbox restart.
- Verify one extra partial catalog with a disposable build. Keep resource validation in tests.
- Set the main window's WPF language from the active catalog. Keep the existing fonts and use a
  style derived from the normal hint style for General. Check both languages at minimum width.

## Constitution check

I and II. Define APP-030, APP-031, APP-120 through APP-124 and CFG-023 in the living spec and this folder.
III. Run failing assertions before production edits. IV. Use temporary config data and sandbox windows.
V. Ship resources offline. VII. Use built-in runtime facilities.

VI. The English-only rule prevented Pickets from shipping translated controls and screen-reader labels.
Amend it in this pilot so both can use the same translations and fall back to US English. The README,
specs, release notes and commits stay in American English. Redefining a principle raises the constitution
to 2.0.0. This does not change the app version.

## Complexity tracking

| Addition | Why it is needed | Simpler option considered |
| --- | --- | --- |
| Shared catalog and XAML extension | One lookup path for WPF, C# and the tray | Duplicating strings would allow the surfaces to disagree. |
| Build-time catalog list | A new translation needs a single resource file | Enumerating directories misses bundled resources. |

## Verification

Check the unit and UI suites, spec coverage, partial translations, bad placeholders, and the published
Windows builds. Verify English and Simplified Chinese with temporary data. Record platform limits separately.
