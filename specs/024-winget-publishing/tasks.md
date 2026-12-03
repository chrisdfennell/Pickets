---

description: "Task list for releases reaching winget again"
---

# Tasks: Releases reach winget again

**Input**: Design documents from `/specs/024-winget-publishing/`

**Prerequisites**: plan.md, spec.md (Living Spec Changes: REL-041 changed, REL-043 new)

**Tests**: MANDATORY (constitution III).

## Format: `[ID] [P?] [Story] Description`

## Phase 1: Research and living spec

- [x] T001 Read the CI logs of every failed winget job (1.15.0–1.18.0) and record the three causes in spec.md
- [x] T002 Compare winget-releaser, komac and wingetcreate (plan.md, Research); pick wingetcreate 1.28.1.0 and take
  its SHA-256 from the release asset's digest, confirmed by hashing one download
- [x] T003 Rewrite REL-041 and add REL-043 in docs/specs/release.md, word for word

**Checkpoint**: `pwsh tools/spec-check.ps1 -Report` lists REL-043 as untested

---

## Phase 2: User Story 1 and 2 - A release becomes a winget pull request; no token, no noise (Priority: P1)

### Tests (write first, see them fail) ⚠️

- [x] T004 [US1] [US2] Rewrite the REL-041 test in tests/Pickets.Tests/Specs/ReleaseSpecTests.cs: after the release,
  on Windows; only the skip step runs without the token; no winget-releaser; a pinned wingetcreate download, its
  SHA-256 checked, then `update chrisdfennell.Pickets --version $version --urls ... --submit` with exactly the two
  for-everyone MSIs (compared with `UpdateService.MsiAssetName`) and their architectures; the exit code checked;
  the token only in environment variables
- [x] T005 Run it: it fails (the job still uses winget-releaser)

### Implementation

- [x] T006 [US1] [US2] Replace the winget-releaser step with the "Submit to winget (wingetcreate)" step in
  .github/workflows/build.yml
- [x] T007 Run: the REL-041 test passes

---

## Phase 3: User Story 3 - The token is set up right the first time (Priority: P2)

- [x] T008 [US3] REL-043 test in ReleaseSpecTests.cs: the winget section of docs/RELEASING.md names the classic
  token's `public_repo` and `workflow` scopes, the refusal without `workflow`, and no longer mentions
  winget-releaser
- [x] T009 [US3] Run it: it fails
- [x] T010 [US3] Rewrite the winget section of docs/RELEASING.md
- [x] T011 Run: it passes

---

## Phase 4: Validate

- [x] T012 `pwsh tools/spec-check.ps1` passes (strict)
- [x] T013 `dotnet test tests/Pickets.Tests -c Release` passes
- [x] T014 Mutation check: add a just-for-me MSI URL, switch the download to `aka.ms/wingetcreate/latest`, put
  `--token` on the command line, drop the token condition; the REL-041 test fails each time
- [x] T015 Converge: spec, plan, tasks and code agree

## Dependencies & Execution Order

- T001–T003 first; then US1/US2 (T004–T007), then US3 (T008–T011); validate last.

## Converge

- Converged on 2026-12-03. Seen failing first: the REL-041 test on the winget-releaser step, the REL-043 test on
  the old RELEASING.md section. Mutations caught by the REL-041 test: an extra just-for-me MSI URL, the download
  switched to `aka.ms/wingetcreate/latest`, `--token` on the command line, the token condition replaced by
  `always()`, the SHA-256 check disabled. The workflow parses as YAML and the step's script parses as PowerShell.
  Found on the way: the 1.18.0 failure was the token's missing `workflow` scope, not the action failing to load
  (that was 1.16.3 only), so REL-043 was added; and the REL-043 test compares the doc with whitespace collapsed,
  since the phrases wrap across lines. Not verifiable here: a real submission (needs a tag and the token) and
  running the pinned wingetcreate.exe (it was downloaded and its SHA-256 matched, but not run).
