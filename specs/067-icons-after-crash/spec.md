# Feature Specification: The desktop icons always come back

**Feature Branch**: `fix/icons-after-crash`

**Created**: 2026-12-31

**Status**: Implemented

**Input**: GitHub issue #48: "Hang after configuring fences: process cannot be killed, desktop icons stay hidden after reboot"
(Pickets 1.19.1 portable, Windows 10 22H2, about 115 items on the user's and the Public Desktop, six fences).

## What was wrong

**The icons.** Up to 1.19.1 Pickets hid the icons with Explorer's own "Show desktop icons" command. Explorer saves that
for good: `HideIcons` = 1 in the registry, and a flag with its view of the desktop. Only Pickets' own way out turned it
back. What each ending did:

| Ending | Up to 1.19.1 | Now |
|--------|--------------|-----|
| Quit, sign-out, unhandled error | icons back, if Explorer answered within 1 second | icons back; a slow Explorer does it when it can |
| Killed, or frozen and restarted | hidden for good, also after a restart | back at the next sign-in, the next quit, or `--restore-icons` |
| Power gone, blue screen | hidden for good | back at the next sign-in |
| Portable folder deleted after a kill | hidden for good, and nothing left to repair it with | back at the next sign-in |
| Uninstalled while hidden | hidden for good | back at the next sign-in |
| Frozen, still running | hidden | back after 30 seconds |
| Explorer restarted | stayed hidden | hidden again by a Pickets that responds |
| Another user | not affected: setting and windows are each user's own | the same |

**The freeze.** Other programs put plug-ins into Explorer: cloud drives, archive tools, virus scanners. Windows runs them
inside any program that asks the shell for the same things, so inside Pickets. In a Windows Sandbox 1.19.1 froze in
two ways with a test plug-in that asks its own service over a pipe and gets no answer:

1. *Icons.* `SHGetFileInfo` for a web link (`.url`) or a shortcut loads every icon-overlay plug-in on the PC. One that waits
   while it is being loaded holds Windows' loader lock, and the UI thread stops at the next library it needs
   (`LdrpDrainWorkQueue`). No fences, no icons, until Pickets is killed.
2. *The right-click menu.* `IContextMenu.QueryContextMenu` ran every menu plug-in on the UI thread.

Issue #14 had the same symptoms with no monitor fence, a cloud drive's plug-in loaded into Pickets, and a kernel dump in
the pipe driver. Which plug-in it was on the reporter's PC can't be told from the report. Not causes: 115 items by themselves
(20 rounds), Explorer suspended or restarting.

Besides, moving items out of a fence redrew that fence, saved config.json and started a new thread loading all its icons,
once for every item: over a hundred threads for 115 items. It made Pickets slow, not frozen.

## User Scenarios & Testing *(mandatory)*

### User Story 1 - The icons survive anything that happens to Pickets (Priority: P1)

**Acceptance Scenarios**:

1. **Given** Pickets hides the icons, **When** it is killed or the power goes, **Then** the icons show at the next sign-in, with no Pickets needed.
2. **Given** a version up to 1.19.1 left the icons hidden, **When** this version starts and quits, **Then** they show, also after the next sign-in.
3. **Given** somebody keeps the icons off in Explorer, **When** Pickets starts, takes over and quits, **Then** they stay off.

### User Story 2 - Somebody stuck now gets them back (Priority: P1)

1. **Given** hidden icons, **When** `Pickets.exe --show-icons` runs, **Then** they show for good, and running it again changes nothing.

### User Story 3 - Many items, or an Explorer that doesn't answer, don't freeze the fences (Priority: P1)

1. **Given** 115 items, **When** they are sorted into six fences, **Then** at most three threads load icons and a click is handled at once.
2. **Given** Explorer doesn't answer, **When** Pickets needs it, **Then** the fences go on working, and it catches up once Explorer is back.
3. **Given** one item whose icon never comes, **Then** the others still get theirs.
4. **Given** another program's Explorer plug-in that never answers, **When** the fences load or an item is right-clicked,
   **Then** the fences go on working.

### Edge Cases

- Explorer isn't there yet when Pickets starts at sign-in, or restarts while it runs.
- "Show desktop icons" is clicked in Explorer's menu while Pickets hides the icons.
- `HideIcons` was set to 0 by hand but Explorer's own view still has no icons (issue #48).
- After a kill without the note, an old leftover and an owner who hid the icons after quitting 1.19.1 look the same. Pickets then
  puts the icons back once, as every version up to 1.19.1 did when quitting.
- A process that can't even be killed (a call stuck in a driver) couldn't be produced in the sandbox: silent pipes, a silent
  WebDAV server and plug-ins stuck while loading all ended at once when killed. It takes a driver that doesn't let go.
  Only running plug-ins in a separate process would rule that out; that is not part of this change.
- A right-click plug-in that gets stuck while it is being *loaded* still holds the loader lock, as do plug-ins for the icons
  of one file type. The same separate process would be the only cure.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: Nothing Pickets does to hide the icons outlives Explorer's icon window (→ DESK-010, DESK-012, DESK-016).
- **FR-002**: Pickets shows the icons it hid, and only those (→ DESK-006, DESK-011, DESK-014, DESK-015).
- **FR-003**: A frozen Pickets gives the icons back (→ DESK-017).
- **FR-004**: Explorer is asked off the UI thread, with a time limit (→ DESK-018, ITEM-152).
- **FR-005**: One command gets the icons back for good (→ DESK-020, DESK-026, DESK-027).
- **FR-006**: Icons load on few threads, once, and one that is stuck holds up nothing (→ ITEM-136, ITEM-137, ITEM-138).
- **FR-007**: Other programs' plug-ins never run on the UI thread, and overlay plug-ins not at all (→ ITEM-074, ITEM-109,
  ITEM-139, ITEM-144, FIND-027).

## Living Spec Changes *(mandatory)*

| Requirement | Area file | Change | Text in docs/specs |
|-------------|-----------|--------|--------------------|
| DESK-006 | docs/specs/desktop.md | changed | Settings → Start over → "Delete all fences…" (after OK) gives the desktop back: every fence and portal goes, `DesktopTakenOver` is saved false and the icons Pickets hid are shown again; nothing is taken over until items are put in a fence again. |
| DESK-010 | docs/specs/desktop.md | changed | While Pickets has taken over, Windows' own desktop icons are hidden, at start and at the takeover, and everything shows in fences instead. Pickets hides only the window the icons are in and never turns Explorer's own View → Show desktop icons (`HideIcons`) off, so Explorer shows the icons again by itself at the next sign-in or when it restarts, whatever became of Pickets: closed, killed, crashed, the power gone, its folder deleted. |
| DESK-011 | docs/specs/desktop.md | changed | Quitting Pickets shows the icons it hid again, also when Explorer's `HideIcons` was turned on while Pickets hid them. Icons that were already off in Explorer before Pickets hid any (DESK-015) stay off. |
| DESK-012 | docs/specs/desktop.md | changed | The icons also come back when Pickets ends through an unhandled error or `Environment.Exit`. After Pickets is killed they come back with the next quit of Pickets, with `--restore-icons`, or at the latest at the next sign-in (DESK-010). A copy that only hands over to the running one, or that runs `--restore-icons`, never restores them on its own exit. [manual] |
| DESK-020 | docs/specs/desktop.md | changed | `Pickets.exe --restore-icons` (or `/restore-icons`, or `--show-icons` or `/show-icons`, in any upper or lower case) only tries to bring the desktop icons back, says how it went in a box titled "Pickets" and quits: no fences, no welcome, no config.json written. When it couldn't, it says "Pickets couldn't bring your desktop icons back by itself." and "Right-click an empty spot on the desktop and choose View → Show desktop icons." as a warning. |
| DESK-014 | docs/specs/desktop.md | new | config.json notes who hid the icons in `Options.DesktopIconsHidden`: true is saved before Pickets hides them, false once quitting (or Delete all fences) has shown them again; false too when they were already off in Explorer. |
| DESK-015 | docs/specs/desktop.md | new | Icons that are off in Explorer (`HideIcons` = 1) when Pickets starts or takes over are left alone, and so is the setting, when the note is false or Pickets takes over only now. When the note is true, or there is none and the desktop was already taken over (a version up to 1.19.1 was killed), Explorer first gets its icons back (DESK-027); then Pickets hides them its own way. |
| DESK-016 | docs/specs/desktop.md | new | When Explorer makes a new icon window (it restarted, or Pickets started first at sign-in), Pickets hides that one too, within 2 seconds, and again if Explorer shows it within its first 10 seconds. Icons brought back later in the same window (with Explorer's own menu) stay. |
| DESK-017 | docs/specs/desktop.md | new | When Pickets' windows haven't responded for 30 seconds, the icons are shown, so a frozen Pickets never keeps the desktop empty; they are hidden again once it responds. Time the PC slept doesn't count. |
| DESK-018 | docs/specs/desktop.md | new | Everything Pickets asks Explorer (hiding and showing icons, whether a press is on an icon, whether a fullscreen app is in front) runs on one background thread. The fences never wait for the answer: without one after 5 seconds it counts as not done, nothing more is asked until Explorer is back, and then it works again. Starting waits at most 1.5 seconds for it and quitting at most 3. |
| DESK-026 | docs/specs/desktop.md | new | `--restore-icons` works without config.json and whatever is in it, and a second run changes nothing. |
| DESK-027 | docs/specs/desktop.md | new | To give Explorer its icons back, Pickets sends Explorer's own "Show desktop icons" command, only while the icons are really hidden and at most twice (when only their window was hidden, the first turns Explorer's setting off and the second on), and doesn't send it to an Explorer that isn't answering. At the end the icons show and `HideIcons` isn't 1; anything else counts as not brought back. |
| ITEM-136 | docs/specs/items.md | new | All fences together load icons, thumbnails and details on at most three background threads. A fence that asks again drops what was left of its earlier list, the fences take turns, and clicks and keys come before arriving icons. |
| ITEM-137 | docs/specs/items.md | new | An item whose icon takes longer than about 10 seconds is given up until Pickets restarts, and written to the error log; the other icons still load. After three such items no new threads are started for icons. |
| ITEM-138 | docs/specs/items.md | new | Items that leave a fence together (moved to another fence, or their files deleted) take it one redraw and one save, however many there are. |
| ITEM-152 | docs/specs/items.md | new | A worker that recovers (the one for Explorer, DESK-018) works again as soon as the stuck item comes back; work whose caller had given up by then never runs. |
| ITEM-074 | docs/specs/items.md | new | Windows' menu (ITEM-070) is built, shown and carried out on a thread and window of its own, so a menu entry of another program that never answers doesn't hold up the fences. Without a menu after 5 seconds Pickets' own (ITEM-071) shows instead, the late one never does, and until that entry is back Pickets' own menu shows at once. A newer right-click replaces an older one. When the menu closes, the fence has the keyboard again. |
| ITEM-109 | docs/specs/items.md | new | Opening an item never holds up the fences, also when its target is on a network drive that is away. [manual] |
| ITEM-139 | docs/specs/items.md | new | Getting an icon never loads other programs' icon-overlay plug-ins (the marks cloud drives put on files) into Pickets, for files, folders, shortcuts and web links alike. |
| ITEM-144 | docs/specs/items.md | new | Items whose icons load at the same moment each get their own: while Windows is still fetching one, Pickets asks again for up to 5 seconds rather than show a blank page or nothing. |
| FIND-027 | docs/specs/find.md | changed | Anything else, and missing files, show the biggest thumbnail or icon Windows has with "No preview for this kind of file. Press Enter to open it."; special items say "Press Enter to open it." Until it has arrived the tile's icon shows; it loads like the tiles' icons (ITEM-136). |

## Success Criteria *(mandatory)*

- **SC-001**: In every ending in the table above, the icons show at the latest after the next sign-in.
- **SC-002**: Sorting 115 items into six fences adds no more than three icon threads.
- **SC-003**: With a plug-in that never answers, the fences handle the next click.

## Assumptions

- Hiding the icon window is what Explorer's own command does to it too, so the desktop behaves the same. How a real
  Explorer treats the window over time is checked by hand: [vm-check.md](vm-check.md).
