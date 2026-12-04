# Feature Specification: A stalled update download fails instead of freezing the window

**Feature Branch**: `052-stalled-download`

**Created**: 2026-12-04

**Status**: Implemented

**Input**: User description: "The update window can freeze on 'Downloading update…' with Install and Skip grayed out: a request that times out is taken for the window being closed, and a download that stalls partway never ends"

## User Scenarios & Testing *(mandatory)*

### User Story 1 - A stalled download says so and can be tried again (Priority: P1)

A user clicks "Install now". The server doesn't answer, or the file stops arriving partway (a dropped Wi-Fi, a
proxy that holds the connection). Today the window can stay on "Downloading update…" for good, with "Install now"
and "Skip this version" grayed out: a request that times out is treated as if the window was closed, and once the
file started arriving nothing times out at all. After the fix the download fails after 60 seconds without any data,
the window says "The update couldn't be downloaded: Nothing arrived from the server for 60 seconds." and the buttons
work again.

**Why this priority**: a frozen window with grayed-out buttons leaves the user nothing to do but close it, with no
idea why, and the update never happens.

**Independent Test**: download from a fake server that never answers, and from one that stops partway, with a short
time limit; read the window's text for a failure that isn't the window closing.

**Acceptance Scenarios**:

1. **Given** "Install now" and a server that sends no answer, **When** 60 seconds pass, **Then** the download fails
   with "Nothing arrived from the server for 60 seconds."
2. **Given** a download that stops arriving partway, **When** 60 seconds pass without a byte, **Then** the download
   fails the same way.
3. **Given** a download that fails with a time-out, **When** the window shows it, **Then** it says "The update
   couldn't be downloaded:" with the reason, and "Install now" and "Skip this version" can be clicked again.
4. **Given** a download running, **When** the user closes the window, **Then** nothing is shown and the download
   stops (unchanged).

### Edge Cases

- A slow download that keeps arriving, however slowly, never times out: the 60 seconds start again with every piece.
- The whole download may take longer than 60 seconds.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: A download MUST fail after 60 seconds without any data, before or during the file (→ UPD-025).
- **FR-002**: Only closing the window MUST end a download quietly; any other failure, a canceled request included,
  MUST be shown (→ UPD-026, UPD-022).

## Living Spec Changes *(mandatory)*

| Requirement | Area file | Change | Text in docs/specs |
|-------------|-----------|--------|--------------------|
| UPD-025 | docs/specs/updates.md | new | A download fails when nothing arrives for 60 seconds, while waiting for the server's answer or partway through the file, with the reason "Nothing arrived from the server for 60 seconds."; a download that keeps arriving, however slowly, never times out. |
| UPD-026 | docs/specs/updates.md | new | Only closing the window ends a download quietly; a download that fails any other way, a canceled or timed-out request included, shows "The update couldn't be downloaded: <reason>" (UPD-022). |

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: The update window never stays on "Downloading update…" for more than 60 seconds without data.
- **SC-002**: Every failed download shows its reason and leaves the buttons usable.

## Assumptions

- Decision (recorded): 60 seconds without any data, measured from the request and again from every piece of the
  file. It replaces the client's own 5-minute limit for the update download (which only covered the wait for the
  answer); the update check keeps its limit.
- The partly downloaded file is left in `%TEMP%\Pickets-Update`; the next try writes over it.
