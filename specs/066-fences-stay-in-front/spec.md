# Feature specification: Fences don't get stuck in front of apps

**Branch**: `066-fences-stay-in-front` | **Status**: Implemented | **Input**: "Once in a while fences stay in front of my
apps, and not all of them. I didn't ask for that."

## User stories

### US1. My apps are never covered by fences I didn't ask for (P1)

1. **Given** the desktop is shown (Win+D) and the fences are lifted above it, **when** an app comes to the front on a
   busy PC, before Windows has put the desktop back down, **then** every fence goes back behind the app and stays there.
2. **Given** some fences are above an app for any reason, **when** another window comes to the front, **then** they go
   back behind it, without flicker and without taking the focus.
3. **Given** the user pressed Ctrl+Alt+Space or is searching, **then** the fences stay up as before.

### US2. Show desktop keeps all my fences, not some (P2)

1. **Given** one fence is on top already, **when** the desktop is shown, **then** all the others come up too.

### US3. A failure leaves a trace (P3)

1. **Given** Windows doesn't let a fence move, **then** the others still move and the error log says how many are stuck.

## Functional requirements

- **FR-001** With an app in front, no fence is above it unless asked for (DESK-107).
- **FR-002** Lifting for Show desktop is all or none, and is put right when it isn't (DESK-101, DESK-108).
- **FR-003** Moving a fence behind the desktop or next to a neighbor never makes it always on top (DESK-115).
- **FR-004** Failures are logged once, without fence names (DESK-109).
- **FR-005** With the fences down nothing runs until a window comes to the front or a fence is shown or clicked
  (DESK-108).

## Living Spec Changes

| Requirement | Area file | Change | Text in docs/specs |
|-------------|-----------|--------|--------------------|
| DESK-101 | docs/specs/desktop.md | changed | Fences are lifted only when a desktop window (Progman or WorkerW) sits above every fence that isn't on top already, not after a plain click on the desktop. |
| DESK-107 | docs/specs/desktop.md | new | While a window that isn't a fence or the desktop is in front, no shown fence is above app windows, unless the user asked for it (search, fences in front, finding a fence), whatever happened before. Pickets checks this each time another window comes to the front; a fence that is still up is put back then, and Pickets looks up to 8 more times, 125 ms apart, to see that it stayed down. One that can't be moved doesn't keep the others up. |
| DESK-108 | docs/specs/desktop.md | new | Show desktop lifts every shown fence or none: one that is left behind, or was up already, is put with the others at the next look. While fences are lifted Pickets looks every 2 seconds; when they are down it doesn't look until another window comes to the front or a fence is shown or clicked. |
| DESK-109 | docs/specs/desktop.md | new | When Windows refuses to move a fence, or some fences are still in the wrong place after 8 looks, that is added to the error log (DIAG-020) with how many fences it concerns but not their names: one entry until all fences are in place again. |
| DESK-115 | docs/specs/desktop.md | new | A fence that goes back to the desktop layer while the shown desktop is still on top, or that is clicked while a neighbor is, doesn't end up on top of app windows because of it. |

## Edge cases and scope

- Between two windows Windows reports none in front: nothing changes until there is one.
- A fence hidden while the search is open doesn't come back raised.
- What ends fences in front (FIND-042) stays the same.

## Success criteria

- **SC-001** 0 fences stay above an app that is in front, one second after it came forward.
