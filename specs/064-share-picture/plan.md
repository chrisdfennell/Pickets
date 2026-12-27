# Plan for the share picture

## Design

Open Graph tags in `site/index.html`, marked like every other translated text, so `tools/build-site.ps1` fills in each
language's title, sentence and picture description from the texts it has. The script already gives each page its canonical
address; it does the same for the preview's. The picture is the page's own first picture by day with only the icon and
the name on it.

## Constitution check

- I-III. The living requirement and its test come with the change.
- IV-VII. No new texts, packages, services, settings or network access.

## Validation

Unit tests, the strict spec check, and the 27 pages after publishing.
