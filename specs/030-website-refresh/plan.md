# Implementation Plan: Website refresh: winget is live, and the site catches up

**Branch**: `030-website-refresh` | **Date**: 2026-12-04 | **Spec**: [spec.md](spec.md)

**Input**: Feature specification from `/specs/030-website-refresh/spec.md`

## Summary

Add a "Website" section to `docs/specs/release.md` (REL-060–063), test it in `ReleaseSpecTests` against the files
the release ships, the winget job's package id and the app's defaults, then update `site/index.html` (winget,
eight new feature cards, network sentence, spec-driven note) and README's winget item and a Show desktop bullet.
No app code changes.

## Technical Context

**Language/Version**: HTML and CSS (site), Markdown (README), C# 12 / .NET 8 (tests)

**Primary Dependencies**: none new; xUnit for the tests

**Storage**: N/A

**Testing**: `tests/Pickets.Tests/Specs/ReleaseSpecTests.cs` reads `site/index.html`, `README.md` and
`.github/workflows/pages.yml` as text. File names come from `UpdateService.MsiAssetName` (the updater's own names,
REL-023) plus the portable name pattern of REL-022; the winget id from the build workflow's `wingetcreate update`
line; shortcut defaults from `AppConfig`'s options; the undo limit from `UndoHistory.Limit`.

**Target Platform**: GitHub Pages (static site), GitHub README

**Project Type**: desktop app (website and docs)

**Performance Goals**: N/A

**Constraints**: American English (the spec check scans the site's HTML, REL-053); the site loads nothing from third
parties (privacy policy); keep the existing styles and section layout.

**Scale/Scope**: one HTML page, one README item plus one bullet, four requirements, four tests

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

- **I. Living spec**: the site's promises get requirements (REL-060–063); the feature cards follow requirements
  that exist (listed unchanged in the spec's table). Pass.
- **II. Spec Kit flow**: this folder. Pass.
- **III. Test-first**: REL-060–063 each get assertions that fail on today's site/README (winget "approves" wording,
  no `winget upgrade`, no `Ctrl+Alt+Space`/`Ctrl+Alt+P`/30 steps on the site) or that are seen failing by a
  reverted edit (REL-060, REL-061). Pass.
- **IV. User's files first**: no effect. Tests read repository files only. Pass.
- **V. Private and quiet**: the site's network sentence now names both calls, matching the privacy policy. Pass.
- **VI. Accessible and clear**: new cards keep the `aria-hidden` glyphs and text; American English. Pass.
- **VII. Simple**: no new project or dependency. Pass.

## Design decisions

- **Where the requirements live**: `release.md`, new section `## Website` from REL-060 (next multiple of ten after
  the Spec-driven gates' 050s); pages.yml is a workflow, which the map gives to REL.
- **Text-level tests**: the HTML is checked as text with tags removed and whitespace collapsed, so markup changes
  (e.g. `<code>` around a command) don't break them; the winget checks look inside the paragraph that holds the
  install command, so "admin" elsewhere on the page can't satisfy them.
- **Expected values come from the app**, not literals, where the app has them (MSI names, hotkey defaults, undo
  limit), so a changed default fails until the site follows.
- **Hero**: a one-line `winget install chrisdfennell.Pickets` under the download buttons, so the fastest install is
  visible without scrolling.

## Project Structure

### Documentation (this feature)

```text
specs/030-website-refresh/
├── spec.md
├── checklists/requirements.md
├── plan.md              # This file
└── tasks.md
```

### Source Code (repository root)

```text
docs/specs/release.md                              # REL-060..063
tests/Pickets.Tests/Specs/ReleaseSpecTests.cs      # tests naming REL-060..063
site/index.html                                    # the website
README.md                                          # winget item, Show desktop bullet
```

**Structure Decision**: no new files outside the feature folder.

## Complexity Tracking

None.
