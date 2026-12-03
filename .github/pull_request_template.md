## What changes for the user

<!-- One or two sentences. -->

## Spec

<!-- The requirements this PR adds, changes or retires, e.g. "FENCE-031 (new), ITEM-014 (changed)". -->

- [ ] The spec changed first: new behavior has a new number, dropped behavior is struck through (numbers are never reused)
- [ ] Each new or changed requirement is named by a test at an assertion that fails without the change (or is `[manual]`)
- [ ] `pwsh tools/spec-check.ps1` passes
- [ ] `dotnet test tests/Pickets.Tests` passes (and `tests/Pickets.UiTests` when windows or the desktop changed)
- [ ] README.md still agrees with the spec
