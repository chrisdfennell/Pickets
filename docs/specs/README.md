# Specs

What Pickets must do, as numbered requirements. The tests in `tests/` (`dotnet test tests/Pickets.Tests` and
`dotnet test tests/Pickets.UiTests`) name the IDs they check; `spec_coverage.py` (DTM-Mods/.github, `ci/README.md`,
section "Specs") lists the requirements no test covers, and the CI build runs it with `--strict`.

New work starts here: change the spec first, then the code and the tests. A requirement that is dropped is
struck through and stays (`~~**FENCE-012**~~ Retired in 1.18.0, replaced by FENCE-031.`); its number is never used
again.

| File | Area | IDs |
|------|------|-----|
| [fences.md](fences.md) | Fences: create, move, resize, snap, lock, roll up and peek, fit to contents, close and delete, stacks | `FENCE-` |
| [tabs.md](tabs.md) | Tabs inside a fence | `TAB-` |
| [style.md](style.md) | How each fence looks: colors, glass, backgrounds, transparency, title size, icon size, icons or list | `STYLE-` |
| [items.md](items.md) | Tiles in a fence: which items show, selection, drag and drop, move to fence, rename, recycle, the shell menu, open all and close all, keyboard, details, icons and thumbnails | `ITEM-` |
| [find.md](find.md) | Search every fence, Quick Look, fences in front of windows | `FIND-` |
| [desktop.md](desktop.md) | The desktop: taking it over, hiding and restoring icons, the Desktop fence, repair, right-drag, lasso, double-click, Show desktop | `DESK-` |
| [organize.md](organize.md) | Auto-organize rules, Auto-Import, recent files | `ORG-` |
| [portals.md](portals.md) | Folder portals: browsing, filters, unreachable folders | `PORTAL-` |
| [monitor.md](monitor.md) | System monitor fences: readings, tiles, graphs, warnings, public IP | `MON-` |
| [app.md](app.md) | The Pickets window, tray, settings, language, welcome, theme, one copy at a time | `APP-` |
| [shortcuts.md](shortcuts.md) | Global shortcuts and the F1 help | `KEY-` |
| [undo.md](undo.md) | Undo | `UNDO-` |
| [access.md](access.md) | Accessibility: screen readers, keyboard focus, high contrast | `A11Y-` |
| [profiles.md](profiles.md) | Desktop profiles and their schedule | `PROF-` |
| [layouts.md](layouts.md) | Saved layouts, export and import, placement on every monitor setup | `LAYOUT-` |
| [config.md](config.md) | The settings file, its backup, moving over from OpenFences, the sandbox, starting with Windows | `CFG-` |
| [updates.md](updates.md) | Update checks, install kinds, the installers | `UPD-` |
| [support.md](support.md) | Diagnostics and the error log | `DIAG-` |
| [release.md](release.md) | The CI build, release assets, versioning and the website | `REL-` |

Tags at the end of a requirement: `[manual]` only checkable with the app running on a real desktop (no test
needed), `[todo]` planned, not built.

These specs use American English (color, center, gray, canceled, dialog). It is also the source and
fallback for translated UI text and screen-reader labels.
