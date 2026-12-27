# Implementation Plan: The website in every language of the app

**Branch**: `website-languages` | **Date**: 2026-12-27 | **Spec**: [spec.md](spec.md)

**Input**: Feature specification from `/specs/060-website-languages/spec.md`

## Summary

`site/index.html` gets `data-t` marks on its texts, a language picker and a Languages section.
`tools/build-site.ps1` fills the marked texts from `site-text/<culture>.json` and writes `<culture>/index.html`.
`pages.yml` runs it before the download counts, which `tools/download-stats.ps1` then writes into all 27 pages in each
page's language.

## Technical Context

**Language/Version**: PowerShell 7 (scripts), HTML/CSS, JSON (texts), C# 12 / .NET 8 (tests)

**Primary Dependencies**: none new; no site generator

**Storage**: N/A

**Testing**: `ReleaseSpecTests` runs both scripts on a copy of `site/` in a temp folder, offline, and compares every
page with the English one and with the app's `.resx` files. Layout and looks are checked by hand in a browser.

**Target Platform**: GitHub Actions `ubuntu-latest`, GitHub Pages

**Project Type**: desktop app (website pipeline)

**Performance Goals**: 26 pages in a few seconds; the hourly run stays short

**Constraints**: no scripts, cookies or outside requests; American English in the source; no redirects

**Scale/Scope**: one new script, 26 text files of about 160 texts, one changed script, one workflow, one stylesheet

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

- **I. Living spec**: REL-068 and REL-070 to REL-076 state what the pages show. Pass.
- **II. Spec Kit flow**: this folder. Pass.
- **III. Test-first**: each requirement is named at an assertion seen failing; REL-076's look is checked by hand, its
  fonts by a test. Pass.
- **IV. User's files first**: the app isn't touched; tests write to temp folders only. Pass.
- **V. Private and quiet**: no script, cookie or outside request, tested on every page (REL-075). Pass.
- **VI. Accessible and clear**: `lang` on each page and on each language's link, `<details>` that keyboards and screen
  readers handle, the current language marked with `aria-current`. Pass.
- **VII. Simple**: one short script instead of a framework, and no second copy of the page. Pass.

## Design decisions

- **Marks**: `data-t="id"` for an element's text, `data-t-alt`, `data-t-aria-label` and `data-t-content` for an
  attribute. The marks are left out of the translated pages.
- **Placeholders**: `{0}`, `{1}` stand for the English element's shortcuts and code, `<0>words</0>` for its links and bold
  parts, both in English order. Addresses, commands and shortcuts so exist once, in the English page, and can't be
  mistranslated.
- **Strict**: a missing text, an unused text or a wrong placeholder throws, naming the language and the text.
- **Addresses**: relative links get `../`; canonical and `hreflang` addresses are absolute, as search engines ask.
- **Picker**: `<details>` with a list of links, in the header and again as the list in the Languages section. No
  redirect: a visitor who opens a link gets the language of that link.
- **Counts**: `download-stats.ps1` reads `<html lang>`. English keeps its code and its output; any other language takes
  its sentence, headings and date formats from `site-text/` and its number format from .NET's culture.
- **Fonts**: a `--font` variable, with other values under `:lang(ja)`, `:lang(ko)`, `:lang(zh-Hans)` and
  `:lang(zh-Hant)`. Only fonts already on the visitor's device.

## Project Structure

### Documentation (this feature)

```text
specs/060-website-languages/
├── spec.md
├── plan.md              # This file
└── tasks.md
```

### Source Code (repository root)

```text
docs/specs/release.md                              # REL-060, REL-064, REL-068, REL-070..076
tests/Pickets.Tests/Specs/ReleaseSpecTests.cs      # their tests
site/index.html                                    # marks, picker, Languages section
site/privacy.html                                  # picker
site/styles.css                                    # picker, list, fonts, wrapping
site-text/<culture>.json                           # new: the texts of 26 languages
tools/build-site.ps1                               # new: writes the translated pages
tools/download-stats.ps1                           # counts in the page's language
.github/workflows/pages.yml                        # build the pages, count on each
docs/TRANSLATING.md                                # how to translate the website
```

**Structure Decision**: the texts sit outside `site/`, because everything in `site/` is published.

## Complexity Tracking

None.
