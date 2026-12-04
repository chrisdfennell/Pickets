# Implementation Plan: Download counts on the website

**Branch**: `031-download-counts` | **Date**: 2026-12-04 | **Spec**: [spec.md](spec.md)

**Input**: Feature specification from `/specs/031-download-counts/spec.md`

## Summary

A PowerShell script, `tools/download-stats.ps1`, takes GitHub's release list (as a JSON file) and the site's
`index.html`, and replaces the marked block in the Download section with the total and a collapsed per-version
table. `pages.yml` fetches the list with `gh api` and the workflow token, runs the script before uploading, and gets a
hourly schedule. The checked-in page keeps a placeholder between the markers.

## Technical Context

**Language/Version**: PowerShell 7 (script; `pwsh` is on GitHub's Ubuntu and Windows runners and is already needed
for `tools/spec-check.ps1`), HTML/CSS, C# 12 / .NET 8 (tests)

**Primary Dependencies**: `gh` CLI on the runner (preinstalled) for the paginated API call; nothing new in the app

**Storage**: N/A (the counts live only in the published page)

**Testing**: `ReleaseSpecTests` runs `pwsh -NoProfile -NonInteractive -File tools/download-stats.ps1` on fixture
JSON and a copy of a small page in a temp folder (offline: the script reads files only), and reads `pages.yml` as
text for the schedule, the token and the step order.

**Target Platform**: GitHub Actions `ubuntu-latest` (pages job), GitHub Pages

**Project Type**: desktop app (website pipeline)

**Performance Goals**: N/A (about 40 releases, one API page)

**Constraints**: no request from visitors' browsers (privacy policy); deterministic output for tests (`-Now`
parameter); American English; dates in `MMM d, yyyy` with the invariant culture.

**Scale/Scope**: one script, one workflow, one page block, a few CSS rules, four requirements

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

- **I. Living spec**: REL-064–067 state what the page shows and when. Pass.
- **II. Spec Kit flow**: this folder. Pass.
- **III. Test-first**: the tests run the real script on fixtures and fail until it exists and behaves; pages.yml's
  shape is asserted before the workflow is changed. Pass.
- **IV. User's files first**: tests use temp folders only; nothing touches the app or the desktop. Pass.
- **V. Private and quiet**: the app is untouched; the site still loads nothing from anywhere else (REL-066 is
  tested by checking the block has no script, no `src` and no URL). Pass.
- **VI. Accessible and clear**: a real `<table>` with header cells inside `<details>`/`<summary>`, which keyboards
  and screen readers handle natively. Pass.
- **VII. Simple**: one script, no new project or package. The tests start `pwsh`, a process the repo already
  relies on. Pass.

## Design decisions

- **Script input**: the output of `gh api --paginate --slurp`, an array of pages (each an array of releases); a
  plain array is accepted too. Anything else, or a release without `tag_name`, stops the script with an error.
- **Counting**: drafts skipped; per release the sum of `assets[].download_count` (missing assets → 0); total = sum
  of those. Sorted by `published_at`, newest first.
- **Formatting**: numbers `N0` invariant ("1,655"); dates `MMM d, yyyy` invariant in UTC; tags HTML-encoded.
- **Failure**: `$ErrorActionPreference = 'Stop'`; markers must occur exactly once (start before end), otherwise
  the script throws and leaves the page as it was; the workflow step (bash, `-e -o pipefail`) then fails, and the
  deploy never runs.
- **Freshness**: `schedule: cron: '17 * * * *'`, every hour at 17 minutes past (off the hour, as GitHub
  recommends); the block shows the time it was counted, `MMM d, yyyy 'at' HH:mm 'UTC'`.

## Project Structure

### Documentation (this feature)

```text
specs/031-download-counts/
├── spec.md
├── checklists/requirements.md
├── plan.md              # This file
└── tasks.md
```

### Source Code (repository root)

```text
docs/specs/release.md                              # REL-064..067
tests/Pickets.Tests/Specs/ReleaseSpecTests.cs      # tests naming REL-064..067
tools/download-stats.ps1                           # new: writes the counts into the page
.github/workflows/pages.yml                        # fetch, run the script, hourly schedule
site/index.html                                    # markers with the placeholder
site/styles.css                                    # the block's table
```

**Structure Decision**: one new script in `tools/`, next to `spec-check.ps1`.

## Complexity Tracking

None.
