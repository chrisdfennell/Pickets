# Feature Specification: Add System Shortcuts never recreates a missing portal folder

**Feature Branch**: `039-shortcuts-unavailable-portal`

**Created**: 2026-12-04

**Status**: Implemented

**Input**: User description: "Add System Shortcuts on an unavailable portal recreates its missing folder: an empty stand-in folder with 5 shortcuts appears and the reconnect check then 'finds' it, against PORTAL-020 (the folder is never created). With the drive or share gone it ends in an 'Unexpected error' box. In a subfolder the shortcuts go to the portal's own folder, so the message says 5 were added but nothing new shows."

## User Scenarios & Testing *(mandatory)*

### User Story 1 - An unavailable portal stays unavailable (Priority: P1)

A user's portal shows "(unavailable)" because its USB drive is unplugged or the folder was renamed. In the fence
menu, Add System Shortcuts is grayed out. If the folder goes away while the menu is open and the user clicks it
anyway, Pickets says "This folder can't be reached, so no shortcuts were added." and creates nothing: no stand-in
folder, no shortcuts, no error box.

**Why this priority**: a stand-in folder hides the real problem (the portal looks fine but shows the wrong folder)
and an "Unexpected error" box looks like a crash.

**Independent Test**: open a portal on a folder that doesn't exist, open its menu, and try Add System Shortcuts.

**Acceptance Scenarios**:

1. **Given** an unavailable portal, **When** its fence menu opens, **Then** Add System Shortcuts is grayed out.
2. **Given** a portal folder that doesn't exist, **When** Add System Shortcuts runs, **Then** the folder is still
   missing afterwards and the user is told no shortcuts were added.
3. **Given** a portal folder that can't be written to, **When** Add System Shortcuts runs, **Then** it says "The system
   shortcuts couldn't be added." with the reason instead of an "Unexpected error" box.

---

### User Story 2 - Shortcuts land where the user is looking (Priority: P2)

A user browsing a subfolder of a portal chooses Add System Shortcuts: the shortcuts appear in the folder the portal
shows, so the "Added 5 system shortcut(s)." message matches what appears.

**Why this priority**: the message says something was added while nothing new shows.

**Independent Test**: open a subfolder in a portal and add the system shortcuts.

**Acceptance Scenarios**:

1. **Given** a portal showing its subfolder "Sub", **When** Add System Shortcuts runs, **Then** "This PC.lnk" and the
   others are created in "Sub" and not in the portal's own folder.

### Edge Cases

- A shortcut that already exists is still skipped (ITEM-141, unchanged).
- Ordinary fences are unchanged (ITEM-140).

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: Add System Shortcuts MUST create the shortcuts in the folder the portal is showing and MUST never create
  that folder (→ ITEM-141, PORTAL-024).
- **FR-002**: On an unavailable portal the menu item MUST be grayed out, and running it anyway MUST create nothing and
  say why (→ PORTAL-024).
- **FR-003**: When the shortcuts can't be written, Pickets MUST say so with the reason (→ PORTAL-024).

## Living Spec Changes *(mandatory)*

| Requirement | Area file | Change | Text in docs/specs |
|-------------|-----------|--------|--------------------|
| ITEM-141 | docs/specs/items.md | changed | In a folder portal, Add System Shortcuts creates "This PC.lnk", "Control Panel.lnk", "Network.lnk", "Recycle Bin.lnk" and a shortcut to the user's home folder named after it in the folder the portal is showing (a subfolder while browsing, PORTAL-030), skipping any that already exist, and says how many it added; a folder that doesn't exist is never created (PORTAL-024). |
| PORTAL-024 | docs/specs/portals.md | added | On an unavailable portal, Add System Shortcuts in the fence menu is grayed out; run anyway (the folder went away while the menu was open) it creates nothing, the folder included, and says "This folder can't be reached, so no shortcuts were added." When the shortcuts can't be written (no access, a read-only drive) it says "The system shortcuts couldn't be added." and the reason. |

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: 0 folders are created by Add System Shortcuts.
- **SC-002**: 0 "Unexpected error" boxes come from Add System Shortcuts.

## Assumptions

- Graying the item out (rather than hiding it) keeps the menu the same shape whether the folder is there or not.
