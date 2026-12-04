# Feature Specification: Website refresh: winget is live, and the site catches up

**Feature Branch**: `030-website-refresh`

**Created**: 2026-12-04

**Status**: Implemented

**Input**: User description: "Website refresh: winget is live and the site catches up with 1.14–1.18.1. chrisdfennell.Pickets is now in the Windows Package Manager (1.17.1, 1.18.0 and 1.18.1 merged at microsoft/winget-pkgs), but the website (site/index.html, published to https://chrisdfennell.github.io/Pickets/ by pages.yml) and README still say winget is "submitted ... available once Microsoft approves it". Update both: winget install chrisdfennell.Pickets works today, installs the for-everyone x64/arm64 MSI (REL-041, so Windows asks for admin), and winget upgrade chrisdfennell.Pickets updates it alongside Pickets' own updater. Also bring the website's feature list up to date with what README and the living spec already say but the site doesn't show (last site refresh was 1.13): stacks, Show desktop / Win+D, fences in front of windows, Open all / Close all, desktop profiles, undo, light/dark, accessibility, and the open-source section should say Pickets is spec-driven with GitHub Spec Kit. Add a testable website requirement in release.md so the site's install options can't drift from what a release ships and what the winget job submits."

## Background

`winget show chrisdfennell.Pickets` (2026-12-04) finds version 1.18.1; microsoft/winget-pkgs holds 1.17.1, 1.18.0
and 1.18.1. The website's Download section and README's Install list still call the package "submitted" and
"available once Microsoft approves it". The site was last refreshed with 1.13, so it doesn't show stacks, Show
desktop, fences in front, Open all / Close all, profiles, undo, light and dark, or accessibility, all of which
README and the living spec already describe. Its code-signing paragraph also says the only network traffic is the
update check, which hasn't been true since the opt-in public IP lookup (MON, privacy policy).

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Install with winget from the website (Priority: P1)

A visitor who prefers a package manager opens the website's Download section, sees `winget install
chrisdfennell.Pickets` offered as working today, learns it installs Pickets for everyone on the PC (so Windows
asks for admin permission) and that `winget upgrade chrisdfennell.Pickets` updates it.

**Why this priority**: the site tells visitors the command doesn't work yet; it does.

**Independent Test**: read the Download section of `site/index.html` and README's Install list.

**Acceptance Scenarios**:

1. **Given** the website's Download section, **When** a visitor reads the winget option, **Then** it gives
   `winget install chrisdfennell.Pickets`, says it installs the for-everyone installer with an admin prompt and
   that `winget upgrade chrisdfennell.Pickets` updates it, and doesn't mention waiting for approval.
2. **Given** README's Install list, **When** read, **Then** its winget item says the same.
3. **Given** the winget job in CI, **When** its package id is compared with the site's and README's command,
   **Then** they are the same id.

---

### User Story 2 - The download options match the release (Priority: P1)

A visitor picks an installer by the file name the site gives and finds exactly that file on the release page.

**Why this priority**: a wrong file name sends people to the wrong download, or none.

**Independent Test**: every file a release produces (REL-022) is named on the site and in README.

**Acceptance Scenarios**:

1. **Given** the six release files `Pickets-x64-user.msi`, `Pickets-arm64-user.msi`, `Pickets-x64.msi`,
   `Pickets-arm64.msi`, `Pickets-x64-portable.exe` and `Pickets-arm64-portable.exe`, **When** the site's Download
   section and README's Install section are read, **Then** each name appears in both.

---

### User Story 3 - The site shows what Pickets does today (Priority: P2)

A visitor reading "What it does" sees the features added since 1.13: stacks (FENCE-090–093), fences staying
visible on Show desktop (DESK-100), fences in front of windows (FIND-040), Open all / Close all (ITEM-103,
ITEM-104), desktop profiles (PROF-023), undo (UNDO-011, UNDO-030), light and dark (APP-100) and accessibility
(A11Y-010, A11Y-040), with the shortcuts and numbers the app actually uses.

**Why this priority**: the site undersells the app, but nothing on it is wrong apart from winget and the network
sentence.

**Independent Test**: each feature card states what its requirement says; the shortcuts and the undo limit on the
site equal the app's defaults.

**Acceptance Scenarios**:

1. **Given** the feature list, **When** read, **Then** it has a card for each of the eight features above.
2. **Given** the shortcuts the site names, **When** compared with the app's defaults, **Then** they are
   Ctrl+Alt+F, Ctrl+Alt+H, Ctrl+Alt+Space and Ctrl+Alt+P, and the undo card says up to 30 steps.
3. **Given** the code-signing section, **When** it sums up the network traffic, **Then** it names the update
   check (can be turned off) and the public IP lookup (off unless turned on), as the privacy policy does.

---

### User Story 4 - Contributors learn how Pickets is built (Priority: P3)

A would-be contributor reading the Open source section learns that Pickets is spec-driven with GitHub Spec Kit:
numbered requirements in `docs/specs`, tests that name them, a feature folder per change.

**Why this priority**: nice to know before opening a pull request; README already says it.

**Independent Test**: read the Open source section.

**Acceptance Scenarios**:

1. **Given** the Open source section, **When** read, **Then** it links the living spec and says each change starts
   with a requirement and a test that names it.

### Edge Cases

- winget installs only the for-everyone MSIs (REL-041); the just-for-me MSIs and the portable exe are never offered
  through it, so the site must not suggest `winget` gives a no-admin install.
- Pickets' own updater and `winget upgrade` both install the same for-everyone MSI, so either keeps a winget install
  current; the site says Pickets updates itself, and winget can too.
- The site is published only when `site/`, the copied screenshots and videos, the icon or the workflow change
  (REL-060); a README-only change doesn't republish it.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: The website MUST be published to GitHub Pages by `pages.yml` when its sources change or by hand
  (→ REL-060).
- **FR-002**: The website's Download section and README's Install section MUST name all six release files
  (→ REL-061).
- **FR-003**: Both MUST give `winget install chrisdfennell.Pickets` (the id the winget job submits), say it installs
  for everyone with an admin prompt and that `winget upgrade chrisdfennell.Pickets` updates it, and MUST NOT say it
  waits for approval (→ REL-062).
- **FR-004**: The website's shortcuts MUST be the app's defaults and its undo limit the app's limit (→ REL-063).
- **FR-005**: The website's feature list MUST show stacks, Show desktop, fences in front, Open all / Close all,
  profiles, undo, light and dark, and accessibility as their requirements describe them (FENCE-090–093, DESK-100,
  FIND-040, ITEM-103, ITEM-104, PROF-023, UNDO-011, UNDO-030, APP-100, A11Y-010, A11Y-040; unchanged).
- **FR-006**: The code-signing section's network summary MUST name the update check and the opt-in public IP lookup
  (constitution V; unchanged requirements).
- **FR-007**: The Open source section MUST say Pickets is spec-driven with GitHub Spec Kit and link `docs/specs`.

## Living Spec Changes *(mandatory)*

| Requirement | Area file | Change | Text in docs/specs |
|-------------|-----------|--------|--------------------|
| REL-060 | docs/specs/release.md | new | The website in `site/` is published to GitHub Pages (`https://chrisdfennell.github.io/Pickets/`) by `.github/workflows/pages.yml`, on every push to `master` that changes `site/`, `Pickets/Docs/` (the screenshots and videos it copies in), `Pickets/Assets/open-fence.png` or the workflow, and when started by hand. |
| REL-061 | docs/specs/release.md | new | The website's Download section and README's Install section name all six files a release ships (REL-022): `Pickets-x64-user.msi`, `Pickets-arm64-user.msi`, `Pickets-x64.msi`, `Pickets-arm64.msi`, `Pickets-x64-portable.exe` and `Pickets-arm64-portable.exe`. |
| REL-062 | docs/specs/release.md | new | Both give `winget install chrisdfennell.Pickets`, the package the winget job submits (REL-041), say it installs the for-everyone installer, so Windows asks for admin permission, and that `winget upgrade chrisdfennell.Pickets` updates it; neither says the package is waiting for Microsoft's approval. |
| REL-063 | docs/specs/release.md | new | The shortcuts the website names are the app's defaults: `Ctrl+Alt+F` search (FIND-001), `Ctrl+Alt+H` hide or show all, `Ctrl+Alt+Space` fences in front (FIND-040) and `Ctrl+Alt+P` next profile (PROF-024) (see KEY-001); it says undo keeps up to 30 steps (UNDO-011). |
| FENCE-090 | docs/specs/fences.md | unchanged (the website now shows it) | as it reads today |
| FENCE-091 | docs/specs/fences.md | unchanged (the website now shows it) | as it reads today |
| FENCE-092 | docs/specs/fences.md | unchanged (the website now shows it) | as it reads today |
| FENCE-093 | docs/specs/fences.md | unchanged (the website now shows it) | as it reads today |
| DESK-100 | docs/specs/desktop.md | unchanged (the website and README now show it) | as it reads today |
| FIND-040 | docs/specs/find.md | unchanged (the website now shows it) | as it reads today |
| ITEM-103 | docs/specs/items.md | unchanged (the website now shows it) | as it reads today |
| ITEM-104 | docs/specs/items.md | unchanged (the website now shows it) | as it reads today |
| PROF-023 | docs/specs/profiles.md | unchanged (the website now shows it) | as it reads today |
| UNDO-011 | docs/specs/undo.md | unchanged (the website now shows it) | as it reads today |
| UNDO-030 | docs/specs/undo.md | unchanged (the website now shows it) | as it reads today |
| APP-100 | docs/specs/app.md | unchanged (the website now shows it) | as it reads today |
| A11Y-010 | docs/specs/access.md | unchanged (the website now shows it) | as it reads today |
| A11Y-040 | docs/specs/access.md | unchanged (the website now shows it) | as it reads today |

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: A visitor can copy a winget command from the website that installs the current version, with no
  wording that says it might not work.
- **SC-002**: All six release file names on the site and in README match the files on the latest release page.
- **SC-003**: Every shortcut and number on the site matches the app; a change to a default or to the release's file
  names without updating the site fails the tests.
- **SC-004**: The eight features added since 1.13 each have a card in "What it does".

## Assumptions

- The site keeps its current look (styles.css, layout, sections); only text and feature cards change, plus small
  additions in the same style (no new pages, no new images; the existing screenshots and videos still show the
  current app).
- README gets only the winget wording and a Show desktop bullet; its other sections already match the spec (018).
- The privacy policy already describes both network calls correctly and is left as it is.
- The live site updates when the change is merged to `master` (REL-060); nothing is published from the branch.
