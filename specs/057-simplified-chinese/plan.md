# Implementation plan for Simplified Chinese

**Branch**: `057-simplified-chinese` | **Date**: 2026-12-25 | [Specification](spec.md)

## Technical context

Build on the native .NET 8 resource pilot in 056. Use the existing WPF markup extension for captions,
tooltips and accessible names and Loc.Get or Loc.Format in C# for the WPF and WinForms surfaces.
Keep format arguments, shell paths, filters, shortcut syntax, tags and file names separate from captions.
Identify built-in labels at the point of display. Apply the language to secondary windows and menus.
Keep external release text, Windows shell commands, diagnostic output and vendor names intact.

## Constitution check

I–III. Extend the living spec and exercise representative resource and UI assertions before code.
IV–V. Use disposable desktops and profiles. Leave monitor labels unset when a default is accepted unchanged. Do not change update behavior, storage or networking.
VI. Follow Principle VI as amended in 056. English stays the source catalog. Cover keyboard and screen reader text.
VII. Reuse .NET resources and the existing UI controls. No third-party package or new production project.

## Complexity tracking

No new framework or tooling is required to contribute translations. The native catalogs are the only
translation source in the application. Keep English behavior under test in addition to Chinese coverage.

The first-start UI tests read expected captions through a shared ResourceManager helper because the Windows language varies. Keep explicit assertions for English and Chinese in the catalog and language-switch tests.

## Verification

Run the offline unit and sandbox UI suites, compare the catalogs, inspect unlocalized literals,
exercise the published application in a separate sandbox and check the living spec.
