---

description: "Task list for the website refresh: winget is live, and the site catches up"
---

# Tasks: Website refresh: winget is live, and the site catches up

**Input**: Design documents from `/specs/030-website-refresh/`

**Prerequisites**: plan.md, spec.md (Living Spec Changes: REL-060–063 new; 14 requirements unchanged that the site
now shows)

**Tests**: required by the constitution (III): each new requirement is named at an assertion seen failing first.

## Format: `[ID] [P?] [Story] Description`

## Phase 1: Living spec

- [x] T001 Add the section `## Website` with REL-060, REL-061, REL-062 and REL-063, word for word from the spec's
  table, to docs/specs/release.md

## Phase 2: Failing tests

- [x] T002 [US1] Test REL-060 (pages.yml publishes `site/` on pushes to `master` touching `site/**`,
  `Pickets/Docs/**`, the icon or the workflow, and by hand) in tests/Pickets.Tests/Specs/ReleaseSpecTests.cs
- [x] T003 [US2] Test REL-061 (all six release file names, built from `UpdateService.MsiAssetName` and the portable
  pattern, in the site's Download section and README's Install section) in
  tests/Pickets.Tests/Specs/ReleaseSpecTests.cs
- [x] T004 [US1] Test REL-062 (the winget job's package id; the site's and README's winget paragraph give
  `winget install <id>`, mention admin permission and the for-everyone installer, give `winget upgrade <id>`, and
  have no "approve" wording) in tests/Pickets.Tests/Specs/ReleaseSpecTests.cs
- [x] T005 [US3] Test REL-063 (the site names `AppOptions`' four default shortcuts and `UndoHistory.Limit` steps)
  in tests/Pickets.Tests/Specs/ReleaseSpecTests.cs
- [x] T006 Run the tests and see REL-062 and REL-063 fail on today's site and README; for REL-060 and REL-061, which
  today's files already satisfy, break the input once (drop a file name, a path trigger) and see them fail

## Phase 3: User Story 1 - Install with winget from the website (Priority: P1) 🎯 MVP

- [x] T007 [US1] Rewrite the winget step in the Download section and add a winget line under the hero buttons in
  site/index.html
- [x] T008 [P] [US1] Rewrite README's winget item in README.md

## Phase 4: User Story 2 - The download options match the release (Priority: P1)

- [x] T009 [US2] Confirm the Download section of site/index.html and README.md name all six files (T003 green)

## Phase 5: User Story 3 - The site shows what Pickets does today (Priority: P2)

- [x] T010 [US3] Add feature cards for stacks, Show desktop, fences in front, Open all / Close all, profiles, undo,
  light and dark, and accessibility, each as its requirement says, in site/index.html
- [x] T011 [US3] Name both network calls in the code-signing section's summary in site/index.html
- [x] T012 [P] [US3] Add a Show desktop (Win+D) bullet (DESK-100) to README.md's "Stays out of your way"

## Phase 6: User Story 4 - Contributors learn how Pickets is built (Priority: P3)

- [x] T013 [US4] Add the spec-driven note with a link to docs/specs to the Open source section of site/index.html

## Phase 7: Validate

- [x] T014 `dotnet test tests/Pickets.Tests -c Release` passes
- [x] T015 `pwsh tools/spec-check.ps1` passes (strict, American English on the site's HTML)
- [x] T016 Open site/index.html locally in a browser and check the new cards, the hero line and the Download section
  render in the existing style
- [x] T017 Converge: every FR and acceptance scenario has its change, and the spec's Status is set

## Dependencies

T001 → T002–T005 → T006 → T007–T013 → T014–T017. T007 and T008 touch different files; T010, T011 and T013 all edit
site/index.html, so they run in order.

## Implementation strategy

US1 (winget) is the MVP: it fixes the one thing the site gets wrong. US2 is a guard with no visible change; US3 and
US4 fill in what the site leaves out.

## Converge

- Converged on 2026-12-04: REL-060–063 are in docs/specs/release.md and tested (REL-062/063 seen failing on the old
  site, REL-060/061 by breaking the input once); the website shows winget as live and the eight newer features; README
  says the same about winget and Show desktop.
