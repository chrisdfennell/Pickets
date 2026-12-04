# Implementation Plan: A stalled update download fails instead of freezing the window

**Branch**: `052-stalled-download` | **Date**: 2026-12-04 | **Spec**: [spec.md](spec.md)

**Input**: Feature specification from `/specs/052-stalled-download/spec.md`

## Summary

Two faults:

1. `UpdateDialog.Install_Click` catches every `OperationCanceledException` as "the window was closed". `HttpClient`
   reports its own time-out (`Timeout`, 5 minutes, until the answer's headers) as a `TaskCanceledException`, so a
   time-out leaves the window as it was: "Downloading update…", buttons disabled.
2. `UpdateService.DownloadAsync` reads the body after `ResponseHeadersRead`, where `HttpClient.Timeout` no longer
   applies, so a body that stops arriving waits forever.

Fix:

- `UpdateService.StallTimeout` (internal, 60 seconds; tests set it shorter): a linked `CancellationTokenSource` with
  `CancelAfter(StallTimeout)` set before the request and again after the answer and after every piece read. A
  cancellation that isn't the caller's token becomes `TimeoutException("Nothing arrived from the server for 60
  seconds.")` (the client's own 5-minute time-out included).
- `UpdateDialog.DownloadFailureText(Exception, bool closedByUser)` (internal static): null when the window was
  closed, else "The update couldn't be downloaded: " + the reason. `Install_Click` uses it with
  `_download.IsCancellationRequested`, so only the window's own cancellation is quiet.

## Technical Context

**Language/Version**: C# 12 on .NET 8

**Primary Dependencies**: none new

**Storage**: N/A

**Testing**: `tests/Pickets.Tests/Specs/UpdateSpecTests.cs`, with the fake `HttpMessageHandler` (now able to answer
asynchronously): one that never answers, one whose content stream sends 100 bytes and then waits; `StallTimeout` set
to 200 ms; no real network and no real minute of waiting

**Target Platform**: Windows 10/11, x64 and arm64

**Project Type**: desktop app

**Performance Goals**: N/A

**Constraints**: a slow but moving download never times out

**Scale/Scope**: one method and one catch

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

- **I. Living spec**: UPD-025 and UPD-026 new, written first. Pass.
- **II. Spec Kit flow**: this folder. Pass.
- **III. Test-first, cited**: the UPD-025 test waits at most 10 seconds for the stalled download to fail and fails
  first (it never ends); the UPD-026 test fails first on today's "every cancellation is quiet". Pass.
- **IV–V**: no effect (the fake handler keeps tests offline). Pass.
- **VI. Accessible and clear**: the window tells the reason. Pass.
- **VII. Simple**: one linked token, one static method. Pass.

## Project Structure

### Documentation (this feature)

```text
specs/052-stalled-download/
├── spec.md
├── checklists/requirements.md
├── plan.md              # This file
└── tasks.md
```

### Source Code (repository root)

```text
Pickets/Services/UpdateService.cs                  # StallTimeout, DownloadAsync
Pickets/Dialogs/UpdateDialog.xaml.cs               # DownloadFailureText, Install_Click
docs/specs/updates.md                              # UPD-025, UPD-026
tests/Pickets.Tests/Specs/UpdateSpecTests.cs       # UPD-025, UPD-026
```

**Structure Decision**: existing files only.

## Complexity Tracking

None.
