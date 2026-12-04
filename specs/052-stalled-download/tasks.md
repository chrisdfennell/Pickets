---

description: "Task list for a stalled update download"
---

# Tasks: A stalled update download fails instead of freezing the window

**Input**: Design documents from `/specs/052-stalled-download/`

**Prerequisites**: plan.md, spec.md (Living Spec Changes: UPD-025 new, UPD-026 new)

**Tests**: MANDATORY (constitution III).

## Format: `[ID] [P?] [Story] Description`

## Phase 1: Living spec

- [x] T001 Add UPD-025 and UPD-026 to docs/specs/updates.md exactly as the Living Spec Changes table says

## Phase 2: User Story 1 - A stalled download says so and can be tried again (Priority: P1) 🎯 MVP

- [x] T002 [US1] Let the fake handler in tests/Pickets.Tests/Specs/UpdateSpecTests.cs answer asynchronously
- [x] T003 [US1] Tests: `StallTimeout` is 60 seconds; with 200 ms, a server that never answers and a file that stops
  after 100 bytes each fail within 10 seconds with "Nothing arrived from the server for 60 seconds." (UPD-025);
  `UpdateDialog.DownloadFailureText` shows a `TaskCanceledException` that isn't the window closing, and nothing when
  the window closed (UPD-026)
- [x] T004 [US1] Add `StallTimeout` (unused) and `DownloadFailureText` with today's rule; run: the tests fail
- [x] T005 [US1] DownloadAsync: the linked time-out token and the TimeoutException; Install_Click: DownloadFailureText
- [x] T006 [US1] Run the update tests: they pass

## Phase 3: Validate

- [x] T007 `pwsh tools/spec-check.ps1` passes (strict)
- [x] T008 `dotnet test tests/Pickets.Tests -c Release` passes
- [x] T009 Mutation check: the failing run in T004
- [x] T010 Converge: spec, plan, tasks and code agree
- [x] T011 CI (Round 3 PR): the slow-file case timed out on a busy x64 runner with the test's 200 ms limit; the test now
  uses 1 s (20 times the 50 ms gaps between pieces). UPD-025's 60 s is unchanged.

## Converge

- Converged on 2026-12-04; the mutation check is the failing run in T004 (the never-answering server was still
  waiting after 10 seconds; a canceled request gave no text). The tests use a 200 ms limit and the fake handler, so
  nothing waits a real minute and nothing goes online.
