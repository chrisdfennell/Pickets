## What changes for the user

<!-- One or two sentences. -->

## Spec

<!-- The Spec Kit feature folder and the living-spec requirements this PR adds, changes or retires,
     e.g. "specs/007-fit-shrinks/: FENCE-070 (changed), FENCE-075 (new)". -->

- [ ] It has a feature folder `specs/NNN-short-name/` with spec.md (Living Spec Changes table), plan.md and tasks.md, all tasks done
- [ ] `/speckit-converge` reports "Converged"
- [ ] The living spec (`docs/specs`) changed first: new behavior has a new number, dropped behavior is struck through (numbers are never reused)
- [ ] Each new or changed requirement is named by a test at an assertion that fails without the change (or is `[manual]`)
- [ ] `pwsh tools/spec-check.ps1` passes
- [ ] `dotnet test tests/Pickets.Tests` passes (and `tests/Pickets.UiTests` when windows or the desktop changed)
- [ ] README.md still agrees with the spec
