# Feature Specification: The website as a backyard

**Feature Branch**: `site-backyard`

**Created**: 2026-12-27

**Status**: Draft

**Input**: User description: "The website looks AI-made. Make it a backyard with real picket fences: files lying in the grass on one side, sorted into pens on the other, and one file that got out."

## Background

The website has the look of a template: a blue and violet gradient, everything centered, twenty equal cards with symbol
icons and five rows with a picture on one side and text on the other. Nothing in it belongs to Pickets.

Pickets is named after picket fences and calls its boxes fences. The new page takes that literally. What the page says
stays: the tour, every feature, the languages, the six downloads, the counts, open source, signing and privacy.

## User Scenarios & Testing *(mandatory)*

### User Story 1 - See what Pickets does at a glance (Priority: P1)

A visitor opens the page and sees stray files on a lawn and the same kind of files sorted into labeled pens, with one
sentence and one button next to them.

**Why this priority**: it is the first screen, and what was asked for.

**Independent Test**: open the page at 1440 x 900 and at 360 x 740.

**Acceptance Scenarios**:

1. **Given** a window of 1440 x 900, **When** the page opens, **Then** the headline, the button and all three labeled
   pens are in view.
2. **Given** the German page, **When** it opens, **Then** the boards say Dokumente, Bilder and Ordner.
3. **Given** a 5120 px wide screen, **When** the page opens, **Then** the page's composition is at most 2600 px wide in the
   middle, and the lawn goes on beside it with pens and windows of its own.

---

### User Story 2 - Read about every feature (Priority: P1)

A visitor scrolls on, sees the main features with pictures of the app, and finds all others as short text in four groups.

**Why this priority**: no fact may get lost.

**Independent Test**: compare the features named before and after.

**Acceptance Scenarios**:

1. **Given** the twenty features of the old page, **When** the new page is read, **Then** each is there.
2. **Given** any of the 27 languages, **When** its page is built, **Then** no text is missing or left in English.

---

### User Story 3 - Follow the file that got out (Priority: P2)

A visitor who scrolls meets the same orange document again and again, until it is back in its pen at the download.

**Why this priority**: it is what people remember, but the page works without it.

**Independent Test**: look for the orange document on the page.

**Acceptance Scenarios**:

1. **Given** the page, **When** it is scrolled from top to bottom, **Then** the document is met four times below the first
   picture, the last time in its pen.
2. **Given** a screen reader, **When** it reaches one of these pictures, **Then** it says what the document is doing.

### Edge Cases

- A dark system setting shows the yard at dusk with a lamp.
- With animation effects off, or for anyone who doesn't press play, nothing on the page moves.
- Long German, Finnish and Hungarian headlines make the first picture taller instead of running into the pens.
- Windows high contrast puts a plain ground behind the text on the picture.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: The page MUST open with the yard and its labeled pens (→ REL-080), readable from 360 px up (→ REL-076).
- **FR-002**: The document that got out MUST appear where the spec says, with a description (→ REL-081).
- **FR-003**: Every feature of the old page MUST stay, the smaller ones as running text (→ REL-082), in every language
  (→ REL-070).
- **FR-004**: The page MUST have a day and a dusk version (→ REL-083) and enough contrast in both (→ REL-084).
- **FR-005**: Nothing MUST move by itself (→ REL-085).
- **FR-006**: The lettering MUST come from the site's own folder with its license (→ REL-086), and nothing from another host
  (→ REL-075).
- **FR-007**: The pictures of the app MUST stand on the same lawn and be made without recording the screen (→ REL-087).
- **FR-008**: Keyboard and high-contrast users MUST be able to use everything (→ REL-088).

## Living Spec Changes *(mandatory)*

| Requirement | Area file | Change | Text in docs/specs |
|-------------|-----------|--------|--------------------|
| REL-080 | docs/specs/release.md | new | The website's first picture is a lawn with fenced pens, edge to edge, in a wide version from 1180 px and an upright one below. The boards on the pens of the wide version are labeled Documents, Pictures and Folders with text of the page, in the page's language, not with letters in the picture. The lawn goes on behind the whole page; what takes more reading (the smaller features, the languages, the downloads after the first, open source and signing) stands on a white board wall. |
| REL-081 | docs/specs/release.md | new | One orange document got out of its pen and left a wandering track in the grass from the first picture on, lost in places and found again near its stops, on a phone too. It appears in four places down the page: squeezing through a fence in the Features section, lying in the grass at the search, leaning on a post under the languages, and back in its pen in the Download section. Its alternative text says what is seen, in the page's language. |
| REL-082 | docs/specs/release.md | new | The features without a picture of their own stand as running text, each with its name in bold, twelve in four groups: "Where fences stay" (snap, stacks, several monitors), "While you work" (fences in front, Show desktop, open and close all), "Keeping and undoing" (layouts, profiles, undo) and "Looks and accessibility" (light or dark, accessibility, Windows' own menus). |
| REL-083 | docs/specs/release.md | new | The website follows the visitor's light or dark setting: the yard by day, or the same yard at dusk with a lamp. The pictures of the yard behind text come in both versions, and the pictures of fences and of the Pickets window are in the light or dark theme to match. |
| REL-084 | docs/specs/release.md | new | Text on the website's plain grounds, links and the main button included, has a contrast of at least 4.5:1, by day and at dusk. Small text on the lawn stands on a darker mown strip. |
| REL-085 | docs/specs/release.md | new | Nothing on the website moves by itself: videos start when the visitor plays them and have controls, and a link within the page jumps instead of gliding when Windows' animation effects are off. |
| REL-086 | docs/specs/release.md | new | The website's lettering is National Park, with Nunito for Cyrillic letters. The font files are in `site/fonts/`, each with the text of its SIL Open Font License. |
| REL-087 | docs/specs/release.md | new | The screenshots and videos in `Pickets/Docs/` show made-up files and readings in front of the website's lawn (`site/yard/wallpaper-day.webp`), or a single fence or window with nothing behind it, which the website lays on its own lawn. `tools/Screenshots` and `tools/DemoVideo` draw them from the app's own windows and never record the screen. |
| REL-088 | docs/specs/release.md | new | Keyboard focus is outlined on every link, button, video and list of the website, and Windows high-contrast themes keep every text readable, the text on the first picture included. [manual] |

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: No sideways scrolling at 360 px in any language.
- **SC-002**: All 27 pages build, with no text missing.
- **SC-003**: No card with a symbol icon, no gradient and no centered text block is left on the page.
- **SC-004**: No two neighboring sections have the same layout, and a phone loads less than 2.5 MB before a video is played.

## Assumptions

- The privacy policy keeps its text and gets the new look.
- Two texts were said twice on the old page (search and Quick Look, each as a card and as a row, and the system monitor's
  card). Each is now said once; the facts of both are kept.
- The pictures of the yard are made for this site and live in `site/yard/`.
- National Park has no Cyrillic letters. Chinese, Japanese and Korean use the fonts of the visitor's system, as before.
