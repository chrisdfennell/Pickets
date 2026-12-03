# Feature Specification: The spec check survives a network hiccup

**Feature Branch**: `023-spec-check-download-retry`

**Created**: 2026-12-03

**Status**: Implemented

**Input**: User description: "The v1.18.0 release build failed once because curl in the CI step Spec coverage got `curl: (35) schannel: ... CRYPT_E_REVOCATION_OFFLINE` fetching spec_coverage.py/american_english.py from raw.githubusercontent.com. Make the download robust: retries with a delay and `--ssl-no-revoke`; do the same in tools/spec-check.ps1 (retry a few times before falling back to the cached copy)."

## User Scenarios & Testing *(mandatory)*

### User Story 1 - A release isn't lost to one failed download (Priority: P1)

The maintainer pushes a release tag. The x64 build's first step after the version downloads the two checker scripts
from DTM-Mods/.github. When the runner can't reach the certificate revocation server for a moment (Windows schannel
reports `CRYPT_E_REVOCATION_OFFLINE`) or the download fails once for any other reason, curl tries again a few
seconds later instead of failing the build, so the release goes out without a rerun.

**Why this priority**: the v1.18.0 release build failed exactly this way and had to be run again by hand.

**Independent Test**: read the "Spec coverage" step in `.github/workflows/build.yml`: the curl command retries on
any error with a delay and doesn't depend on the revocation lookup.

**Acceptance Scenarios**:

1. **Given** the download of `spec_coverage.py` fails once with any error, **When** the "Spec coverage" step runs,
   **Then** curl tries again 5 seconds later, up to 5 retries, and the step only fails when every try failed.
2. **Given** the runner can't reach the certificate revocation server, **When** curl connects to
   raw.githubusercontent.com, **Then** it skips the revocation lookup (`--ssl-no-revoke`) and still checks the
   certificate itself.

---

### User Story 2 - The local check doesn't give up on the first try (Priority: P2)

A contributor runs `pwsh tools/spec-check.ps1` (or the pre-commit hook does) on a flaky connection. A failed
download is tried again before the script falls back to the cached copy in `.dtm-ci/`, so a passing blip doesn't
leave the contributor on an outdated checker.

**Why this priority**: the local check should behave like CI; the cached copy already covers being offline.

**Independent Test**: read `tools/spec-check.ps1`: each script is tried 3 times, 5 seconds apart, and only then
does the cached copy (or the "no cached copy" error) come in.

**Acceptance Scenarios**:

1. **Given** the first download of a script fails and the second succeeds, **When** `tools/spec-check.ps1` runs,
   **Then** it uses the freshly downloaded script and prints no "Offline" warning.
2. **Given** all 3 tries fail and a cached copy exists, **When** the script runs, **Then** it warns
   "Offline: using the cached <name>" and goes on.
3. **Given** all 3 tries fail and there is no cached copy, **When** the script runs, **Then** it stops with "Can't
   download <name> and there's no cached copy".

### Edge Cases

- Truly offline locally: the script now waits about 10 seconds per file before it uses the cached copy (3 tries,
  5 seconds apart); that's the price of not giving up on a blip.
- An HTTP error from GitHub (say a 503) is retried too in CI (`--retry-all-errors` together with `-f`).
- The American English scan (REL-053) uses the script the same step downloaded, so it benefits without changes.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: CI MUST retry each checker script download on any error, 5 times, 5 seconds apart, without the
  Windows certificate revocation lookup (→ REL-054).
- **FR-002**: `tools/spec-check.ps1` MUST try each download 3 times, 5 seconds apart, before it falls back to the
  cached copy (→ REL-054).
- **FR-003**: Everything REL-050 and REL-053 say stays true (same scripts, same source, same strict check).

## Living Spec Changes *(mandatory)*

| Requirement | Area file | Change | Text in docs/specs |
|-------------|-----------|--------|--------------------|
| REL-054 | docs/specs/release.md | new | A failed download of the checker scripts doesn't fail the check on the first try: CI's curl retries each script on any error, 5 times, 5 seconds apart, and skips the Windows certificate revocation lookup (`--ssl-no-revoke`); `tools/spec-check.ps1` tries each script 3 times, 5 seconds apart, before it falls back to the cached copy. |

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: A single failed download (any error) no longer fails a CI build or a release.
- **SC-002**: The local check uses the cached copy only after 3 failed tries.

## Assumptions

- `--ssl-no-revoke` only turns off the revocation lookup of Windows schannel; the certificate chain and host name
  are still checked, so the download is still from GitHub over verified TLS. Other curl builds ignore the option.
- The curl in Git Bash on `windows-latest` is version 7.71 or newer, which has `--retry-all-errors`.
- The real failure can't be reproduced on demand; the change is checked by reading the workflow and the script
  (the same way REL-050 is), not by running CI against a broken network.
