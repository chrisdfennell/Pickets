# Feature Specification: Download counts on the website

**Feature Branch**: `031-download-counts`

**Created**: 2026-12-04

**Status**: Implemented

**Input**: User description: "can we have the site show how many downloads per version? and total?" Decided with it: the counts are GitHub's release download counts, read when the site is published (and every hour) and written into the page, so visitors' browsers load nothing extra.

## Background

GitHub keeps a download count for every file of every release. On 2026-12-04 the 37 releases (v1.0 to v1.18.1,
including the OpenFences ones) add up to 1,655 downloads. The website shows none of this.

The privacy policy says the website "loads nothing from third-party services". Asking GitHub's API from each
visitor's browser would break that promise and run into GitHub's limit of 60 unauthenticated requests an hour per
address, so the counts are fetched when the site is published and written into the page as plain text.

## User Scenarios & Testing *(mandatory)*

### User Story 1 - See how many people downloaded Pickets (Priority: P1)

A visitor on the Download section sees the total number of downloads across every release, with the date the
count was taken and what it includes.

**Why this priority**: the total is the headline the request asks for.

**Independent Test**: run the counting step on a known release list and read the block it writes.

**Acceptance Scenarios**:

1. **Given** releases whose files were downloaded 1,000, 600 and 55 times in all, **When** the site is published,
   **Then** the Download section reads "1,655 downloads in total".
2. **Given** the counts were taken on Dec 4, 2026 at 14:17 UTC, **When** the block is read, **Then** it says "Counted on
   Dec 4, 2026 at 14:17 UTC" and that the counts are GitHub's, including updates Pickets installs itself and winget installs.
3. **Given** a draft release, **When** the site is published, **Then** its downloads aren't counted.

---

### User Story 2 - See downloads per version (Priority: P1)

A visitor opens "Downloads per version" and sees every release, newest first, with the day it came out and how
many times its files were downloaded.

**Why this priority**: asked for explicitly.

**Independent Test**: the same run as US1; read the table.

**Acceptance Scenarios**:

1. **Given** releases v1.18.1 (Dec 3, 2026, 87 downloads) and v1.18.0 (Dec 3, 2026, 29), **When** the table is
   opened, **Then** v1.18.1 comes first with "Dec 3, 2026" and 87, then v1.18.0 with 29.
2. **Given** the page loads, **When** nothing is clicked, **Then** the table is collapsed and only the total shows.

---

### User Story 3 - The numbers stay fresh without anyone touching them (Priority: P2)

The maintainer doesn't edit the counts by hand: publishing the site updates them, and an hourly run keeps them at
most about an hour old.

**Why this priority**: counts typed in by hand would go stale at once.

**Independent Test**: read the Pages workflow: it runs hourly, fetches the releases with its own token and runs the
counting step before uploading the site.

**Acceptance Scenarios**:

1. **Given** no change to the site for a week, **When** an hour passes, **Then** the site is published again with
   new counts.
2. **Given** GitHub's release list can't be read, **When** the site is published, **Then** publishing stops and the
   previous site stays up.

### Edge Cases

- A local copy of `site/` (never published) shows "Download counts are added when the site is published."
  instead of numbers.
- One download in total reads "1 download in total".
- A release without files counts 0 and is still listed.
- Tags are written into the page HTML-encoded.
- The page without the start and end markers fails the counting step instead of publishing a page without counts.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: Publishing MUST write the total of every non-draft release's download counts into the Download
  section (→ REL-064).
- **FR-002**: It MUST write a collapsed per-version table, newest first, with tag, publishing day and downloads
  (→ REL-065).
- **FR-003**: The block MUST say when the counts were taken and what they include, and visitors' browsers MUST load
  nothing for them (→ REL-066).
- **FR-004**: The site MUST be republished hourly and when the counting script changes, publishing MUST stop when the counts can't be made, and a local
  copy MUST show a placeholder (→ REL-067).

## Living Spec Changes *(mandatory)*

| Requirement | Area file | Change | Text in docs/specs |
|-------------|-----------|--------|--------------------|
| REL-060 | docs/specs/release.md | changed (one more path) | The website in `site/` is published to GitHub Pages (`https://chrisdfennell.github.io/Pickets/`) by `.github/workflows/pages.yml`, on every push to `master` that changes `site/`, `Pickets/Docs/` (the screenshots and videos it copies in), `Pickets/Assets/open-fence.png`, `tools/download-stats.ps1` (REL-064) or the workflow, and when started by hand. |
| REL-064 | docs/specs/release.md | new | When the website is published, `.github/workflows/pages.yml` reads every release of the repository from GitHub's API with the workflow's own token, and `tools/download-stats.ps1` writes the counts into the Download section of `site/index.html`, between `<!-- downloads:start -->` and `<!-- downloads:end -->`. First comes the total of every file's download count over all releases that aren't drafts: "1,655 downloads in total" (thousands separated by commas; "1 download in total" for one). |
| REL-065 | docs/specs/release.md | new | Below the total, "Downloads per version", collapsed until clicked, is a table of every release that isn't a draft, newest first: its tag, the day it was published ("Dec 3, 2026", UTC) and the sum of its files' download counts, written like the total (0 for a release without files). Tags are HTML-encoded. |
| REL-066 | docs/specs/release.md | new | The block says when the counts were taken ("Counted on Dec 4, 2026 at 14:17 UTC") and that they are GitHub's counts of release downloads, which include updates Pickets installs itself and installs through winget. The numbers are part of the page: visitors' browsers load nothing for them. |
| REL-067 | docs/specs/release.md | new | pages.yml also runs every hour, at 17 minutes past, so the counts are at most about an hour old. When the release list can't be read or the page has no markers, the counting step fails and nothing is published (the previous site stays up). A copy of `site/` that was never published shows "Download counts are added when the site is published." in their place. |

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: The published Download section shows a total equal to the sum of GitHub's counts on the day shown.
- **SC-002**: Every non-draft release appears once in the per-version table.
- **SC-003**: The counts on the live site are never more than about an hour old while GitHub runs scheduled
  workflows.
- **SC-004**: Loading the site makes no request to any host other than the site itself.

## Assumptions

- Decided (2026-12-04, recorded per the maintainer's "decide and record" rule): counts are fetched when the site is
  published, not live in the browser, to keep the privacy promise and avoid GitHub's rate limit. Changing to live
  counts later means changing REL-066 and the privacy policy together.
- Decided by the maintainer (2026-12-04): hourly rather than daily, and rather than live counts in the browser (which
  would mean telling visitors' browsers to contact GitHub's API and changing the privacy policy). With hourly
  counts the block gives the time too.
- GitHub's counts include downloads by Pickets' own updater and by winget, and repeated downloads; the page says
  so rather than calling them installs or users.
- GitHub pauses scheduled workflows in a repository with no activity for 60 days; the counts then update with the
  next push or manual run.
- The privacy policy needs no change: the site still loads nothing from third parties.
