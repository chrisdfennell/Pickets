# Implementation Plan: Releases reach winget again

**Branch**: `024-winget-publishing` | **Date**: 2026-12-03 | **Spec**: [spec.md](spec.md)

**Input**: Feature specification from `/specs/024-winget-publishing/spec.md`

## Summary

Replace the `vedantmgoyal9/winget-releaser@v2` step of the winget job with one PowerShell step on
`windows-latest` that downloads Microsoft's wingetcreate 1.28.1.0 from its GitHub release, checks its SHA-256,
and runs `wingetcreate update chrisdfennell.Pickets --version <tag without v> --urls <x64 MSI>|x64
<arm64 MSI>|arm64 --submit`, with the token in `WINGET_CREATE_GITHUB_TOKEN`. The skip step stays. REL-041's text
names the new mechanism; REL-043 makes docs/RELEASING.md state the token's scopes, which is what actually failed
1.18.0.

## Research

Options looked at (2026-12-03):

| Option | Maintained | Pinnable | Fork sync needs `workflow` scope | Notes |
|--------|------------|----------|----------------------------------|-------|
| `vedantmgoyal9/winget-releaser` | yes (commits 2026-10) | only by commit SHA; its only tag `v2` is moved | yes (`komac sync-fork`) | installs `cargo-binstall@main` and the latest komac on every run, so pinning the action doesn't pin what runs; `v2` broke 1.16.3 |
| komac directly | yes (2.17.2, 2026-11-03) | yes | yes | third-party binary; would need its own install step |
| **Microsoft wingetcreate** | yes (1.28.1.0, 2026-11-11) | yes: a release asset with a published SHA-256 | yes (`merge-upstream` before the branch) | Microsoft's own tool; Microsoft runs it the same way in its repositories' release workflows (Terminal, Edit, PowerToys) |

**Decision**: wingetcreate 1.28.1.0, downloaded from
`https://github.com/microsoft/winget-create/releases/download/v1.28.1.0/wingetcreate.exe` and checked against
SHA-256 `63D980BA79E97042395BD6EB5992C2DB9E01E9E7A8A22958A95C288F27310413` (the digest GitHub lists for that
asset, and the hash of the file downloaded once while planning).

**Rationale**: it's the package manager team's own tool and the documented way to update a manifest from CI
(winget-create README, "Using Windows Package Manager Manifest Creator in a CI/CD pipeline"; doc/update.md); one
exact binary runs every time, so an upstream change can't break a release unannounced the way `v2` did; nothing
else is installed at run time. Every option syncs the fork first, so the `workflow` scope is needed whichever is
chosen (REL-043).

**Sources**: https://github.com/microsoft/winget-create (README and doc/update.md at v1.28.1.0; `GitHub.cs`
`UpdateForkedRepoWithUpstreamCommits`), https://github.com/microsoft/edit/blob/main/.github/workflows/winget.yml,
https://github.com/microsoft/terminal/blob/main/.github/workflows/winget.yml,
https://github.com/vedantmgoyal9/winget-releaser (README: "classic PAT with the `public_repo` and `workflow`
scopes").

## Technical Context

**Language/Version**: GitHub Actions YAML and PowerShell 7 (`shell: pwsh`); C# 12 on .NET 8 for the tests

**Primary Dependencies**: wingetcreate 1.28.1.0 (standalone exe), run only in CI

**Storage**: N/A

**Testing**: unit test in `tests/Pickets.Tests/Specs/ReleaseSpecTests.cs` reading the winget job through
`RelSpecWorkflow`, and docs/RELEASING.md as text; the MSI names are compared with
`UpdateService.MsiAssetName(InstallKind.AllUsers, arch)` (REL-023)

**Target Platform**: GitHub Actions `windows-latest` (wingetcreate is Windows-only)

**Project Type**: desktop app (this is release tooling)

**Performance Goals**: a 40 MB download and one submission per release

**Constraints**: the token is never printed or put on a command line; no network in tests

**Scale/Scope**: one job, one doc section, two requirements, one test rewritten and one added

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

- **I. Living spec**: REL-041 rewritten and REL-043 added first, word for word from the table. Pass.
- **II. Spec Kit flow**: this folder. Pass.
- **III. Test-first, cited**: the REL-041 test is rewritten for the new step and the REL-043 test added; both fail
  on the current build.yml and RELEASING.md before the change. The real submission can't run offline; the spec's
  Assumptions say so, and nothing in REL-041/043 needs `[manual]` because each clause is in the files the tests
  read. Pass.
- **IV. User's files**: not touched. Pass.
- **V. Private and quiet**: CI only; the app makes no new call. Pass.
- **VI. Accessible and clear**: the skip message stays; RELEASING.md explains the scopes. Pass.
- **VII. Simple**: one step replaces one step; no new project or package. Pass.

## Project Structure

### Documentation (this feature)

```text
specs/024-winget-publishing/
├── spec.md
├── checklists/requirements.md
├── plan.md              # This file
└── tasks.md
```

### Source Code (repository root)

```text
.github/workflows/build.yml                     # the winget job's submit step
docs/RELEASING.md                               # winget section: wingetcreate, token scopes
docs/specs/release.md                           # REL-041 changed, REL-043 new
tests/Pickets.Tests/Specs/ReleaseSpecTests.cs   # REL-041 and REL-043 tests
```

**Structure Decision**: existing files only.

## Complexity Tracking

None.
