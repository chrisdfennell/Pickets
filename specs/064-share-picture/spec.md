# Feature specification: A picture when the website is shared

**Branch**: `064-share-picture` | **Status**: Implemented | **Input**: "Add a preview picture for links to pickets.win."

## User stories

### US1. See what Pickets is before opening the link (P1)

1. **Given** a chat or a social network that shows previews, **when** somebody shares `https://pickets.win/`, **then** the preview shows the fenced lawn with the name Pickets, the page's title and its first sentence.
2. **Given** a link to another language's page, such as `https://pickets.win/de/`, **when** it is shared, **then** the title and the sentence are in that language and the preview leads to that page.

## Functional requirements

- **FR-001** Every language's page names the picture, its own title, first sentence and address for previews (REL-089).

## Living Spec Changes

| Requirement | Area file | Change | Text in docs/specs |
|-------------|-----------|--------|--------------------|
| REL-089 | docs/specs/release.md | new | A link to any of the website's language pages, shared where links get a preview, shows the fenced lawn with the name Pickets (`site/share.jpg`, 1200 x 630) and that page's own title, first sentence and address. |

## Edge cases and scope

The labels in the picture are English in every language. The privacy policy gets no preview. Services keep a preview for
a while, so links shared earlier may stay without one.

## Success criteria

- **SC-001** All 27 pages name a picture that loads.
