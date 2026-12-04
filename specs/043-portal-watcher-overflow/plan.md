# Implementation Plan: A portal catches up after its watcher misses changes

**Branch**: `043-portal-watcher-overflow` | **Date**: 2026-12-04 | **Spec**: [spec.md](spec.md)

**Input**: Feature specification from `/specs/043-portal-watcher-overflow/spec.md`

## Summary

`NavigatePortal` in `Pickets/FenceWindow.xaml.cs` creates the portal's `FileSystemWatcher` with the default 8 KB
buffer, and its `Error` handler only runs `CheckPortalFolderStillThere`, which does nothing while the folder exists.
Create the watcher in `NewPortalWatcher(folder)` with `InternalBufferSize = 64 KB`; route `Error` to
`OnPortalWatcherError`, which asks `AfterWatcherError(isPortal, unavailable, folderExists)`: unavailable when the
folder is gone, otherwise restart the watcher (off and on) and `ScheduleReload()` (300 ms, as PORTAL-011).
`CheckPortalFolderStillThere` stays for `ReloadItems`' own failures (calling a reload from there could loop).

## Technical Context

**Language/Version**: C# 12 on .NET 8

**Primary Dependencies**: WPF; FileSystemWatcher

**Storage**: none

**Testing**: xUnit unit test in `tests/Pickets.Tests/Specs/PortalSpecTests.cs` (the decision and the buffer size, temp
folder); UI test in `tests/Pickets.UiTests/Specs/PortalSpecUiTests.cs` that pauses the watcher, adds a file, raises
an overflow error and waits for the file to show

**Target Platform**: Windows 10/11, x64 and arm64

**Project Type**: desktop app

**Performance Goals**: one reload per burst (debounced 300 ms)

**Constraints**: never reload in a loop from a folder that can't be read

**Scale/Scope**: two small static methods, one handler

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

- **I. Living spec**: PORTAL-015 added first. Pass.
- **II. Spec Kit flow**: this folder. Pass.
- **III. Test-first, cited**: the PORTAL-015 unit test fails with the old decision and default buffer; the UI test
  fails while the handler only checks the folder. Pass.
- **IV–VI**: no effect. Pass.
- **VII. Simple**: no new types beyond a small enum. Pass.

## Project Structure

### Documentation (this feature)

```text
specs/043-portal-watcher-overflow/
├── spec.md
├── checklists/requirements.md
├── plan.md              # This file
└── tasks.md
```

### Source Code (repository root)

```text
Pickets/FenceWindow.xaml.cs                         # NewPortalWatcher, AfterWatcherError, OnPortalWatcherError
docs/specs/portals.md                               # PORTAL-015
tests/Pickets.Tests/Specs/PortalSpecTests.cs        # PORTAL-015
tests/Pickets.UiTests/Specs/PortalSpecUiTests.cs    # PORTAL-015 (wiring)
```

**Structure Decision**: existing files only.

## Complexity Tracking

None.
