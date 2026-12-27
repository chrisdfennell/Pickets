# Feature Specification: The website in every language of the app

**Feature Branch**: `website-languages`

**Created**: 2026-12-27

**Status**: Implemented

**Input**: User description: "Make the Pickets website say which languages the app speaks, and make the page itself available in all of them."

## Background

Pickets 1.19.0 speaks 27 languages (APP-130), but the website doesn't mention it and is in English only. Someone who
reads only Japanese can use the app but can't read what it is or how to install it.

The privacy policy promises that the website sets no cookies and loads nothing from other services, so a translation
service, a script that swaps texts or a remembered language is out. The translated pages are plain pages with plain
links between them.

## User Scenarios & Testing *(mandatory)*

### User Story 1 - See that Pickets speaks my language (Priority: P1)

A visitor to the English page sees that Pickets speaks 27 languages, finds their own by its own name and reads how to
switch.

**Why this priority**: it is the first thing the request asks for, and it works without any translated page.

**Independent Test**: compare the names on the page with `Language_Name` in the app's text files.

**Acceptance Scenarios**:

1. **Given** the English page, **When** the Languages section is read, **Then** it says "27 languages" and lists
   Deutsch, 日本語, Українська and the others, each once.
2. **Given** a translation is added to the app but not to the page, **When** the tests run, **Then** one fails and names
   the language.

---

### User Story 2 - Read the page in my language (Priority: P1)

A visitor opens the picker in the header, chooses their language and reads the same page in it: same sections, same
downloads, same shortcuts, with the names of things exactly as the app shows them in that language.

**Why this priority**: the second half of the request.

**Independent Test**: build the pages into a copy of the site and compare each with the English page.

**Acceptance Scenarios**:

1. **Given** JavaScript is off, **When** the picker is clicked and Deutsch chosen, **Then** `de/` opens in German.
2. **Given** the German page, **When** its links, file names, commands and shortcuts are compared with the English
   page's, **Then** they are the same.
3. **Given** a browser set to French, **When** the English page is opened, **Then** it stays in English.
4. **Given** the Japanese page, **When** the privacy policy's link is read, **Then** it says that the policy is in
   English.

---

### User Story 3 - The counts in my language (Priority: P2)

The hourly download counts appear on every page, with the numbers and dates of its language.

**Why this priority**: without it, translated pages would show a placeholder where the English one shows numbers.

**Independent Test**: run the counting script on a German and a Japanese page with a known release list.

**Acceptance Scenarios**:

1. **Given** 1,655 downloads, **When** the site is published, **Then** the German page says 1.655 and the English page
   still says "1,655 downloads in total".
2. **Given** a release of Dec 3, 2026, **When** the German table is opened, **Then** it says 3. Dezember 2026.

### Edge Cases

- A text missing from a language's file, one the page doesn't use, or a placeholder left out stops publishing; the
  previous site stays up.
- Long German, Finnish and Russian words wrap at 360 px instead of widening the page.
- A copy of `site/` that was never published has no translated pages: the links in the picker lead nowhere until
  `tools/build-site.ps1` has run.
- Fence names the app never translates (Apps, Documents, System) stay as they are in every language.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: The English page MUST state the number of languages, name each in its own name and say how to switch, and
  a test MUST tie the list to the app's text files (→ REL-068).
- **FR-002**: There MUST be a complete page per bundled translation, with the same facts, links and shortcuts as the
  English one (→ REL-070), republished when its sources change (→ REL-060).
- **FR-003**: Every page MUST offer all languages with plain links and MUST NOT redirect (→ REL-071).
- **FR-004**: Search engines and screen readers MUST be told each page's language and its other versions (→ REL-072).
- **FR-005**: The download counts MUST be on every page in its language (→ REL-064, REL-073).
- **FR-006**: The privacy policy MUST stay the one English text, and links to it MUST say so (→ REL-074).
- **FR-007**: The website MUST stay free of scripts, cookies and requests to others (→ REL-075).
- **FR-008**: Every page MUST be readable from 360 px up, in suitable fonts (→ REL-076).

## Living Spec Changes *(mandatory)*

| Requirement | Area file | Change | Text in docs/specs |
|-------------|-----------|--------|--------------------|
| REL-060 | docs/specs/release.md | changed (two more paths) | The website in `site/` is published to GitHub Pages (`https://chrisdfennell.github.io/Pickets/`) by `.github/workflows/pages.yml`, on every push to `master` that changes `site/`, `Pickets/Docs/` (the screenshots and videos it copies in), `Pickets/Assets/open-fence.png`, `site-text/` or `tools/build-site.ps1` (REL-070), `tools/download-stats.ps1` (REL-064) or the workflow, and when started by hand. |
| REL-064 | docs/specs/release.md | changed (every page) | When the website is published, `.github/workflows/pages.yml` reads every release of the repository from GitHub's API with the workflow's own token, and `tools/download-stats.ps1` writes the counts into the Download section of `site/index.html` and of every translated page (REL-070, in its own language: REL-073), between `<!-- downloads:start -->` and `<!-- downloads:end -->`. First comes the total of every file's download count over all releases that aren't drafts: "1,655 downloads in total" (thousands separated by commas; "1 download in total" for one). |
| REL-068 | docs/specs/release.md | new | The website's Languages section says that Pickets speaks 27 languages and names each one by its own name, the `Language_Name` of the English texts and of every bundled translation (APP-130), so the number and the names are always those of the app. It also says that a new installation starts in the Windows display language when it is one of them, and that Settings → General → Language, then quitting and reopening Pickets, switches (APP-120). |
| REL-070 | docs/specs/release.md | new | Next to the English page there is one page per bundled translation (APP-130), at `<culture>/index.html`, for example `de/` and `zh-Hant/`. `tools/build-site.ps1` writes them when the website is published, from `site/index.html` and `site-text/<culture>.json`; they are not kept in the repository. Each has the English page's sections, links, pictures, file names, commands and shortcuts, and every other text in its own language. A missing or unknown text, or a missing or repeated placeholder, stops publishing with an error that names the language and the text. |
| REL-071 | docs/specs/release.md | new | Every page, the privacy policy included, has a language picker in its header: a list of the 27 languages, each a plain link in its own name, that opens and closes without JavaScript. The page's own language is marked as the current one. Nobody is sent to another language automatically. |
| REL-072 | docs/specs/release.md | new | Every page states its language (`<html lang>`), has its title and description in that language, names itself as the canonical address and lists all 27 pages as `hreflang` alternates, with the English page as `x-default`. |
| REL-073 | docs/specs/release.md | new | On a translated page the download counts (REL-064 to REL-067) are in the page's language: the sentence, the table's title and headings, the numbers and the dates and times (in UTC). A page in a language without texts fails the counting step. |
| REL-074 | docs/specs/release.md | new | The privacy policy is in English only. Every link to it on a translated page says that it is in English. |
| REL-075 | docs/specs/release.md | new | No page of the website has a script or sets a cookie, and none loads anything from another host. |
| REL-076 | docs/specs/release.md | new | The pages fit from 360 px wide to a desktop window without scrolling sideways, whatever the length of the words. Japanese, Korean and Chinese pages use fonts made for that language. |

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: 27 pages, each reachable from every other in two clicks.
- **SC-002**: No English sentence on a translated page, other than in screenshots.
- **SC-003**: No request to another host from any page.
- **SC-004**: No sideways scrolling at 360 px on any page.

## Assumptions

- The translated pages are generated when the site is published, not kept in the repository. 26 copies would change with
  every edit to the page and could be forgotten; the American English check reads `site/*.html`, which would trip on
  other languages; and the tests build the pages from the same sources, so a mistake shows before the merge.
- `site/index.html` stays the hand-written English page and is the template at the same time, so the English page can
  still be opened and edited directly.
- The translations were written with the app's own texts at hand, so that names of settings and features match. Native
  readers haven't checked them; corrections go to `site-text/`.
- The screenshots and the video stay in English.
- The total is worded "Downloads in total: 1,655" in the translations, which avoids the plural forms of 26 languages.
- One sentence on the English page was wrong and is corrected: a rolled-up system monitor doesn't stop reading, it
  reads just what its graphs need (MON-153, MON-155).
