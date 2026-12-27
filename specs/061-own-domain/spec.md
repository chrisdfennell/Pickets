# Feature specification: The website at pickets.win

**Branch**: `061-own-domain` | **Status**: Implemented | **Input**: "pickets.win is now mine. Make it work with Pickets' GitHub page."

## User stories

### US1. Find the website at its own address (P1)

1. **Given** a browser, **when** I open `https://pickets.win/`, **then** I see the Pickets website over a secure connection.
2. **Given** `https://www.pickets.win/`, **when** I open it, **then** I end up at `https://pickets.win/`.
3. **Given** a link to the old address, such as `https://chrisdfennell.github.io/Pickets/de/`, **when** I open it, **then** I end up on the same page at the new address.

### US2. Reach it from the app and the readme (P1)

1. **Given** About, **when** I press Website or Privacy policy, **then** the page at the new address opens.
2. **Given** a search engine, **when** it reads any language's page, **then** the page names its new address as the canonical one.

## Functional requirements

- **FR-001** The website is published by the same workflow and served at the root of `https://pickets.win/` (REL-060).
- **FR-002** The app's two website buttons open the new addresses (APP-007).
- **FR-003** Canonical and alternate addresses of all 27 pages use the new address (REL-072, text unchanged).

## Living Spec Changes

| Requirement | Area file | Change | Text in docs/specs |
|-------------|-----------|--------|--------------------|
| REL-060 | docs/specs/release.md | changed (the address) | The website in `site/` is published to GitHub Pages (`https://pickets.win/`) by `.github/workflows/pages.yml`, on every push to `master` that changes `site/`, `Pickets/Docs/`, `Pickets/Assets/open-fence.png`, `site-text/`, `tools/build-site.ps1`, `tools/download-stats.ps1` or the workflow, and when started by hand. |
| APP-007 | docs/specs/app.md | changed (two addresses) | The link buttons open their page in the default browser: `https://pickets.win/`, `https://github.com/chrisdfennell/Pickets`, `https://github.com/chrisdfennell/Pickets/issues` and `https://pickets.win/privacy.html`. |

## Edge cases and scope

Installed versions keep opening the old address, which GitHub redirects. Links between the pages are relative and stay
as they are. The website's look, texts and downloads don't change here. Email at the domain is out of scope.

## Success criteria

- **SC-001** Every page of the site loads at the new address over HTTPS, and the old address leads to it.
