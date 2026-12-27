# Plan for pickets.win

## Design

The domain's DNS points straight at GitHub Pages: its four IPv4 and four IPv6 addresses, and `www` as an alias of
`chrisdfennell.github.io`. The domain is set in the repository's Pages settings; with a publishing workflow, GitHub
doesn't use a `CNAME` file. GitHub issues the certificate and redirects the old address.

Order: DNS first, then the Pages setting, then this change. The other way around, visitors of the old address would be
sent to a name that doesn't resolve yet.

## Constitution check

- I-III. The living requirements change first; the tests that name them fail on the old address and pass on the new one.
- IV-V. No file operations, settings, migrations or new network access in the app.
- VI-VII. No new texts, packages or services.

## Validation

Unit tests, the strict spec check, and the 27 pages at the new address after publishing.
