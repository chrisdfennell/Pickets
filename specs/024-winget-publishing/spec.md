# Feature Specification: Releases reach winget again

**Feature Branch**: `024-winget-publishing`

**Created**: 2026-12-03

**Status**: Implemented

**Input**: User description: "The Publish to winget job fails on every release since 1.16.2 because `vedantmgoyal9/winget-releaser@v2` no longer loads. Find the current, maintained way to submit a new version of an existing winget package from GitHub Actions on release, pinned to a version; keep the job skipping cleanly when the WINGET_TOKEN secret is empty, keep identifier chrisdfennell.Pickets and only the for-everyone MSIs."

## Background: why the job failed

The "Publish to winget" job failed on every tagged release from 1.15.0 to 1.18.0, for three different reasons
(read from the CI logs):

| Releases | Failure |
|----------|---------|
| 1.15.0–1.16.2, 1.17.0, 1.17.1 | "Package chrisdfennell.Pickets does not exist in the winget-pkgs repository": the first version wasn't in winget yet (1.17.1 was accepted by hand on 2026-11-25). |
| 1.16.3 | "Failed to load vedantmgoyal9\winget-releaser\v2\action.yml ... Required property is missing: shell": the action's moving `v2` tag pointed at a broken commit for a day (fixed upstream 2026-10-07). |
| 1.18.0 | The action loaded, then `komac sync-fork` failed: "Status 422: refusing to allow a Personal Access Token to create or update workflow `.github/workflows/scriptAnalyzer.yaml` without `workflow` scope". |

So the action did load again by 1.18.0; what broke that release is the token's scopes. Two things change: the
mechanism (a pinned, checksum-checked Microsoft tool instead of an action behind a moving tag that installs the
latest of its own tools on every run) and the documented token scopes.

## User Scenarios & Testing *(mandatory)*

### User Story 1 - A release becomes a winget pull request by itself (Priority: P1)

The maintainer pushes the tag `v1.19.0`. After the GitHub Release is published, CI opens a pull request at
microsoft/winget-pkgs that updates `chrisdfennell.Pickets` to 1.19.0 with the two for-everyone MSIs of that release,
so `winget upgrade Pickets` offers the new version once Microsoft merges it.

**Why this priority**: it's the whole point of the job, and it has never succeeded.

**Independent Test**: read the winget job in `.github/workflows/build.yml`: one step, after the release, runs a
pinned wingetcreate on Windows with the tag's version and the two MSI URLs, and submits.

**Acceptance Scenarios**:

1. **Given** the tag `v1.19.0` and the `WINGET_TOKEN` secret, **When** the release job has published the release,
   **Then** the winget job runs `wingetcreate update chrisdfennell.Pickets --version 1.19.0` with
   `.../releases/download/v1.19.0/Pickets-x64.msi|x64` and `.../releases/download/v1.19.0/Pickets-arm64.msi|arm64`
   and `--submit`.
2. **Given** the downloaded wingetcreate.exe, **When** its SHA-256 isn't the pinned one, **Then** the job stops
   before running it.
3. **Given** wingetcreate exits with an error, **When** the step ends, **Then** the job fails (the release itself is
   already published and unaffected).

---

### User Story 2 - No token, no noise (Priority: P1)

A fork or a clone without the `WINGET_TOKEN` secret pushes a tag. The winget job says "No WINGET_TOKEN secret;
skipping winget." and succeeds without downloading or running anything.

**Why this priority**: forks and test tags must not fail on a secret they can't have.

**Independent Test**: every step but the skip message is conditioned on `env.WINGET_TOKEN != ''`.

**Acceptance Scenarios**:

1. **Given** no `WINGET_TOKEN` secret, **When** a `v` tag is pushed, **Then** only the skip message runs and the job
   succeeds.

---

### User Story 3 - The token is set up right the first time (Priority: P2)

The maintainer follows docs/RELEASING.md to create the token. It says the classic token needs the `public_repo`
and `workflow` scopes and why, so the 1.18.0 failure doesn't repeat.

**Why this priority**: with the wrong scopes every submission fails the way 1.18.0 did, whatever tool is used
(wingetcreate syncs the fork too).

**Independent Test**: read the winget section of docs/RELEASING.md.

**Acceptance Scenarios**:

1. **Given** docs/RELEASING.md, **When** the maintainer reads the winget section, **Then** it names the
   `public_repo` and `workflow` scopes and the error that the missing `workflow` scope gives.

### Edge Cases

- The token is never printed and never on a command line: it reaches wingetcreate only as the environment variable
  `WINGET_CREATE_GITHUB_TOKEN`, which GitHub masks in logs.
- The just-for-me MSIs and the portable exes are never sent to winget (the existing manifest has one machine-scope
  `wix` installer per architecture, and wingetcreate fails when the number of URLs doesn't match).
- The architecture is given with each URL (`|x64`, `|arm64`), so wingetcreate doesn't have to guess it from the
  file.
- A newer wingetcreate is adopted on purpose: change the version in the URL and the SHA-256 together.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: After the release, the winget job MUST submit the tag's version of `chrisdfennell.Pickets` with only
  `Pickets-x64.msi` (x64) and `Pickets-arm64.msi` (arm64), using a pinned wingetcreate checked by its SHA-256
  (→ REL-041).
- **FR-002**: Without the `WINGET_TOKEN` secret the job MUST skip cleanly (→ REL-041).
- **FR-003**: The token MUST reach wingetcreate only through the environment (→ REL-041).
- **FR-004**: docs/RELEASING.md MUST name the token's `public_repo` and `workflow` scopes (→ REL-043).

## Living Spec Changes *(mandatory)*

| Requirement | Area file | Change | Text in docs/specs |
|-------------|-----------|--------|--------------------|
| REL-041 | docs/specs/release.md | changed | After the release, a winget job on Windows submits the tag's version (without the `v`) of `chrisdfennell.Pickets` to winget with Microsoft's wingetcreate, a pinned release whose SHA-256 is checked before it runs, and only the release's for-everyone MSIs: `Pickets-x64.msi` as x64 and `Pickets-arm64.msi` as arm64. The token reaches wingetcreate only through the environment (`WINGET_CREATE_GITHUB_TOKEN`), never on the command line; without the `WINGET_TOKEN` secret the job is skipped. |
| REL-043 | docs/specs/release.md | new | docs/RELEASING.md says `WINGET_TOKEN` is a classic personal access token with the `public_repo` and `workflow` scopes: submitting first syncs the maintainer's fork of microsoft/winget-pkgs, and GitHub refuses that sync without `workflow` when the upstream changed its own workflow files. |

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: The next tagged release with a correctly scoped token opens a pull request at microsoft/winget-pkgs
  without anyone touching it.
- **SC-002**: A tag pushed without the secret never fails the winget job.

## Assumptions

- The job can't be run for real from here: it needs a tag, a published release and the maintainer's token. The
  tests check the job's shape offline; the real submission is checked on the next release (SC-001). The pinned
  wingetcreate.exe was downloaded once and its SHA-256 matched the digest GitHub lists for the release asset, but
  it wasn't run.
- `chrisdfennell.Pickets` 1.17.1 is in microsoft/winget-pkgs (two installers, x64 and arm64, `wix`, machine scope),
  so `update` has a base; REL-042 (first version by hand) is done.
- The maintainer's existing token gets the `workflow` scope added (or a new one is created); the fork
  `chrisdfennell/winget-pkgs` exists.
- `windows-latest` has the Visual C++ runtime wingetcreate.exe needs (Microsoft's own repositories run it the same
  way there).
