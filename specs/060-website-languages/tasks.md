---

description: "Task list for the website in every language of the app"
---

# Tasks: The website in every language of the app

**Input**: Design documents from `/specs/060-website-languages/`

**Prerequisites**: plan.md, spec.md (Living Spec Changes: REL-060 and REL-064 changed, REL-068 and REL-070 to REL-076 new)

**Tests**: required by the constitution (III): each requirement is named at an assertion seen failing.

## Format: `[ID] [P?] [Story] Description`

## Phase 1: Living spec

- [x] T001 Change REL-060 and REL-064 and add REL-068 and REL-070 to REL-076 in docs/specs/release.md

## Phase 2: Failing tests (tests/Pickets.Tests/Specs/ReleaseSpecTests.cs)

- [x] T002 [US1] Test REL-068: number and names against `Language_Name` in Pickets/Resources, and how to switch
- [x] T003 [US2] Test REL-060 and REL-070: paths, one page per translation, same links, code, shortcuts and pictures, no text
  left unmarked, links that resolve, and the errors of build-site.ps1
- [x] T004 [US2] Test REL-071, REL-072, REL-074, REL-075 and REL-076 on every page
- [x] T005 [US3] Test REL-064 and REL-073: the counts on every page, German and Japanese numbers and dates
- [x] T006 See each fail

## Phase 3: User Story 1 - See that Pickets speaks my language (Priority: P1)

- [x] T007 [US1] Add the Languages section to site/index.html

## Phase 4: User Story 2 - Read the page in my language (Priority: P1)

- [x] T008 [US2] Mark the texts and add the picker in site/index.html, and the picker in site/privacy.html
- [x] T009 [US2] Write tools/build-site.ps1
- [x] T010 [US2] Write site-text/<culture>.json for 26 languages, each with the names from its .resx, and re-read each against
  the English page
- [x] T011 [US2] Picker, list, fonts and wrapping in site/styles.css
- [x] T012 [US2] Build the pages in .github/workflows/pages.yml

## Phase 5: User Story 3 - The counts in my language (Priority: P2)

- [x] T013 [US3] Counts in the page's language in tools/download-stats.ps1, on every page in .github/workflows/pages.yml

## Phase 6: Validate

- [x] T014 [P] Describe the website's texts in docs/TRANSLATING.md
- [x] T015 `dotnet test tests/Pickets.Tests -c Release` and `pwsh tools/spec-check.ps1` pass
- [x] T016 Look at the pages at 360 and 1280 px in English, German, Finnish, Russian, Japanese, Traditional Chinese and
  Vietnamese, with the picker closed and open
- [x] T017 Converge, and set the spec's Status

## Dependencies

T001 → T002–T005 → T006 → T007–T013 → T014–T017. T002–T005 edit the same file, so they run in order.

## Converge

- Converged on 2026-12-27: REL-060, REL-064, REL-068 and REL-070 to REL-076 are in docs/specs/release.md and tested by
  running both scripts on a copy of the site. The tests for the workflow, the counts and the fonts failed before that
  code existed; the others were seen failing with the page, the texts or the script broken on purpose.
- Measured in Edge on all 28 pages at 360, 800, 925, 1000 and 1280 px: nothing wider than the page, and the picker's
  list inside the window. English output of the counting script: byte for byte as before.
