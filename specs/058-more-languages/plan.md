# Implementation plan for 25 more languages

**Branch**: `058-more-languages` | **Date**: 2026-12-27 | [Specification](spec.md)

## Technical context

The build bundles every `Strings.<culture>.resx` it finds (056) and all captions already come from the
catalog (057), so the languages are files, not code. Code changes are small: the catalog choice for Spanish,
the hint size for East Asian text, the date of a saved layout and a separate key for the lightest darkening
step, which shared the word for the light theme.

## Constitution check

I–III. The living spec changes first and each new requirement has a test.
IV–V. No setting, stored name, path or network call changes.
VI. US English stays the source catalog. Screen reader text is translated too.
VII. .NET resources only, no package.

## Verification

Compare every catalog with the English one, have each language read a second time against the English text,
look at the longest languages in a sandbox, and run the unit suite, the UI suite and the spec check.
