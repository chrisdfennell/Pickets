---

description: "Task list for download counts on the website"
---

# Tasks: Download counts on the website

**Input**: Design documents from `/specs/031-download-counts/`

**Prerequisites**: plan.md, spec.md (Living Spec Changes: REL-064–067 new)

**Tests**: required by the constitution (III): each new requirement is named at an assertion seen failing first.

## Format: `[ID] [P?] [Story] Description`

## Phase 1: Living spec

- [x] T001 Change REL-060 (the counting script republishes the site) and add REL-064, REL-065, REL-066 and REL-067, word for word from the spec's table, to the Website section of
  docs/specs/release.md

## Phase 2: Failing tests

- [x] T002 [US1] Test REL-064 (total over non-draft releases, "1,655 downloads in total", "1 download in total",
  written between the markers, rest of the page untouched) by running tools/download-stats.ps1 on fixtures in
  tests/Pickets.Tests/Specs/ReleaseSpecTests.cs
- [x] T003 [US2] Test REL-065 (collapsed table, newest first, tag, "Dec 3, 2026", per-release sum, 0 without files,
  HTML-encoded tag, `--slurp` pages and a plain array both read) in tests/Pickets.Tests/Specs/ReleaseSpecTests.cs
- [x] T004 [US1] Test REL-066 ("Counted on Dec 4, 2026" from `-Now`, the GitHub/updates/winget sentence, no script,
  `src` or URL in the block) in tests/Pickets.Tests/Specs/ReleaseSpecTests.cs
- [x] T005 [US3] Test REL-067 (daily cron `17 6 * * *`; the step fetches with `GH_TOKEN: ${{ github.token }}` and
  runs the script after assembling and before uploading; bad JSON and missing markers fail and leave the page as it
  was; the checked-in page shows the placeholder) in tests/Pickets.Tests/Specs/ReleaseSpecTests.cs
- [x] T006 Run the tests and see each fail (no script, no markers, no schedule yet)

## Phase 3: User Stories 1 and 2 - Total and per-version counts (Priority: P1) 🎯 MVP

- [x] T007 [US1] [US2] Write tools/download-stats.ps1 per plan.md's design decisions
- [x] T008 [US1] Add the markers with the placeholder to the Download section of site/index.html, and styles for the
  block in site/styles.css

## Phase 4: User Story 3 - Fresh without anyone touching them (Priority: P2)

- [x] T009 [US3] Add the daily schedule and the "Download counts" step to .github/workflows/pages.yml

## Phase 5: Validate

- [x] T010 `dotnet test tests/Pickets.Tests -c Release` passes
- [x] T011 `pwsh tools/spec-check.ps1` passes
- [x] T012 Run the script on the real release list (`gh api --paginate --slurp`) against a scratch copy of the site,
  and check the block in a browser
- [x] T013 Converge, and set the spec's Status

## Dependencies

T001 → T002–T005 → T006 → T007 → T008 → T009 → T010–T013. T002–T005 all edit ReleaseSpecTests.cs, so they run in
order.

## Implementation strategy

US1 and US2 come from one script run and ship together; US3 only wires it into publishing.

## Converge

- Converged on 2026-12-04: REL-060 (changed) and REL-064–067 are in docs/specs/release.md and tested by running the
  real script on fixtures (seen failing before the script existed, and again with the sort, the per-file sum and the
  trigger path broken). The real release list gives 1,655 downloads over 37 releases; the block renders in Chrome.

## Phase 7: Hourly instead of daily (maintainer's choice, 2026-12-04)

- [x] T014 [US3] Change REL-066 (the time in "Counted on") and REL-067 (hourly) in docs/specs/release.md
- [x] T015 [US3] Change the tests for REL-066 and REL-067 in tests/Pickets.Tests/Specs/ReleaseSpecTests.cs and see
  them fail
- [x] T016 [US3] Hourly cron in .github/workflows/pages.yml and the time in tools/download-stats.ps1
- [x] T017 Tests, spec check and converge pass again
- Converged again on 2026-12-04 after the hourly change: REL-066 and REL-067 changed text, their tests failed on the
  daily cron and the date-only line, and pass with the hourly cron and the time.
