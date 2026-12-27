---

description: "Task list for the website as a backyard"
---

# Tasks: The website as a backyard

**Input**: Design documents from `/specs/062-website-backyard/`

**Prerequisites**: plan.md, spec.md (Living Spec Changes: REL-080 to REL-088 new)

**Tests**: required by the constitution (III): each requirement is named at an assertion seen failing.

## Format: `[ID] [P?] [Story] Description`

## Phase 1: Living spec

- [x] T001 Add REL-080 to REL-088 in docs/specs/release.md

## Phase 2: Failing tests (tests/Pickets.Tests/Specs/ReleaseSpecTests.cs)

- [x] T002 [US1] Test REL-080, REL-083, REL-084, REL-085 and REL-086
- [x] T003 [US2] Test REL-082, and REL-070 and REL-075 for `srcset` and the site's own fonts and pictures
- [x] T004 [US3] Test REL-081
- [x] T005 [US2] Test REL-087
- [x] T006 See each fail on the old page

## Phase 3: Page

- [x] T007 [US1] Fonts with their licenses in site/fonts/
- [x] T008 [US1] [US2] [US3] New layout in site/index.html and site/styles.css
- [x] T009 [US2] New and changed texts in site-text/ for 26 languages
- [x] T010 [US2] `srcset` in tools/build-site.ps1
- [ ] T011 [US1] Final pictures of the yard in site/yard/

## Phase 4: Pictures of the app

- [x] T012 [US2] The lawn, the close-ups and the drawn frames in tools/Screenshots and tools/DemoVideo
- [ ] T013 [US2] New pictures and videos in Pickets/Docs with the final lawn

## Phase 4b: The page as one yard (second draft)

- [x] T017 [US1] [US2] [US3] REL-080 to REL-084 and REL-087 say what the new layout shows; the tests for them seen failing
- [x] T018 [US2] Fences and windows by themselves in tools/Screenshots, light and dark
- [x] T019 [US1] [US2] [US3] Lawn, wall, track and clothesline in site/index.html and site/styles.css, English
- [ ] T020 [US2] The changed English texts in site-text/ for 26 languages, once the English page is approved

## Phase 5: Validate

- [ ] T014 Look at the pages at 360 to 5120 px, day and dusk, in English, German, Finnish, Hungarian, Russian and Japanese
- [x] T015 `dotnet test tests/Pickets.Tests -c Release` and `pwsh tools/spec-check.ps1` pass
- [ ] T016 Converge, and set the spec's Status

## Dependencies

T001 → T002-T005 → T006 → T007-T013 → T014-T016.
