# Implementation Plan: The website as a backyard

**Branch**: `site-backyard` | **Date**: 2026-12-27 | **Spec**: [spec.md](spec.md)

**Input**: Feature specification from `/specs/063-website-backyard/spec.md`

## Summary

New layout in `site/index.html` and a new `site/styles.css`; the marks, texts and build of the 27 languages stay as they
are. New pictures of the yard in `site/yard/`, fonts in `site/fonts/`. `tools/Screenshots` and `tools/DemoVideo` put the
app in front of the same lawn, and `tools/DemoVideo` draws its frames instead of recording the screen.

## Technical Context

**Language/Version**: HTML/CSS, PowerShell 7 (build), JSON (texts), C# 12 / .NET 8 (tools, tests)

**Primary Dependencies**: none new in the app or the site; the tools use ffmpeg as before

**Storage**: N/A

**Testing**: `ReleaseSpecTests` on the built pages and the stylesheet; layout by eye at 360 to 5120 px, day and dusk

**Target Platform**: GitHub Pages, current browsers

**Project Type**: desktop app (website)

**Performance Goals**: pictures as WebP in two widths; everything below the first screen loads when it is reached

**Constraints**: no script, cookie or outside request; 27 languages; American English in the source

**Scale/Scope**: one page, one stylesheet, 26 text files, two tools

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

- **I. Living spec**: REL-080 to REL-088 state what the page shows. Pass.
- **II. Spec Kit flow**: this folder. Pass.
- **III. Test-first**: REL-080 to REL-087 are named at assertions seen failing on the old page; REL-088 needs eyes and a
  keyboard. Pass.
- **IV. User's files first**: the app isn't touched; the tools use temp folders and made-up files. Pass.
- **V. Private and quiet**: fonts and pictures come from the site itself (REL-075). Pass.
- **VI. Accessible and clear**: contrast is tested, focus and high contrast are checked by hand, videos wait for the
  visitor. Pass.
- **VII. Simple**: no script, no framework, one stylesheet. Pass.

## Design decisions

- **World**: painted white, grass, weathered wood and dark ink by day; slate, dark grass and lamp light at dusk. Orange
  belongs to the document that got out and is used nowhere else.
- **One yard**: a tile of lawn repeats behind the whole page and continues the first picture. Nothing on it is a card or a
  band. Longer text stands on the board wall. Each section is laid out in hundredths of the composition (`--u`), which
  grows to 2600 px; below 1180 px the same pieces follow each other in their own order and sizes.
- **Track**: one drawn line with lazy bends, thick and thin, kept as a mask (`art/yard/trail.py`) that shows pressed grass.
  It runs under the windows from the first picture to the wall, and again to the pen. On a phone it runs down one side and crosses over between sections.
- **First screen**: labels are placed in percent of the picture and sized with it.
- **Features**: every fence is a cut-out of the real app, drawn alone with nothing behind it, and lies on the lawn. The tour
  hangs on a clothesline. The rest is running text in four groups.
- **Lettering**: National Park, drawn after the routed signs of the US parks, for headings and text. The Cyrillic letters
  come from Nunito, whose strokes end round as well.
- **`srcset`**: `build-site.ps1` puts `../` in front of these addresses too.
- **Videos**: no `autoplay`, since without a script a page can't stop a video for people who ask for less motion.

## Project Structure

```text
site/index.html, site/styles.css      layout and look
site/yard/, site/fonts/               pictures and fonts
site-text/*.json                      16 new texts, 1 changed, 6 dropped, in 26 languages
tools/build-site.ps1                  srcset
tools/Screenshots, tools/DemoVideo    the lawn behind the app, close-ups, frames drawn instead of recorded
tests/Pickets.Tests/Specs/ReleaseSpecTests.cs
```

## Complexity Tracking

None.
