---

description: "Task list for the spec check surviving a network hiccup"
---

# Tasks: The spec check survives a network hiccup

**Input**: Design documents from `/specs/023-spec-check-download-retry/`

**Prerequisites**: plan.md, spec.md (Living Spec Changes: REL-054 new)

**Tests**: MANDATORY (constitution III).

## Format: `[ID] [P?] [Story] Description`

## Phase 1: Living spec

- [x] T001 Add REL-054 to the "Spec-driven gates" section of docs/specs/release.md, word for word

**Checkpoint**: `pwsh tools/spec-check.ps1 -Report` lists REL-054 as untested

---

## Phase 2: User Story 1 and 2 - Downloads are retried (Priority: P1, P2)

### Tests (write first, see them fail) ⚠️

- [x] T002 [US1] [US2] Test in tests/Pickets.Tests/Specs/SpecKitSpecTests.cs: the "Spec coverage" step's curl has
  `--retry 5`, `--retry-delay 5`, `--retry-all-errors` and `--ssl-no-revoke`; `tools/spec-check.ps1` tries 3
  times with `Start-Sleep -Seconds 5` between tries, and the cached-copy fallback comes after the tries (REL-054)
- [x] T003 Run it: it fails on the current build.yml and script

### Implementation

- [x] T004 [US1] Add the curl options in .github/workflows/build.yml
- [x] T005 [US2] Add the retry loop in tools/spec-check.ps1
- [x] T006 Run: the REL-054 test passes, the REL-050 and REL-053 tests still pass

---

## Phase 3: Validate

- [x] T007 `pwsh tools/spec-check.ps1` passes (strict) and downloads both scripts
- [x] T008 `dotnet test tests/Pickets.Tests -c Release` passes
- [x] T009 Run the step's curl line locally once to see the options are accepted by the installed curl
- [x] T010 Converge: spec, plan, tasks and code agree

## Dependencies & Execution Order

- T001 first; then the test (T002–T003), then the changes (T004–T006); validate last.

## Converge

- Converged on 2026-12-03. The REL-054 test was seen failing twice: first on the curl line, then (with build.yml
  fixed) on the missing local loop. The local loop was also run against an unknown host: with no cached copy it
  stopped with "Can't download spec_coverage.py and there's no cached copy" after about 10 seconds; with one, it
  warned "Offline: using the cached ..." for both scripts. The curl line was run once with the installed curl
  (8.x, Schannel) to see the options accepted.
