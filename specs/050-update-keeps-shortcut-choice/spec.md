# Feature Specification: An update keeps the desktop shortcut choice

**Feature Branch**: `050-update-keeps-shortcut-choice`

**Created**: 2026-12-04

**Status**: Implemented

**Input**: User description: "Every in-app update puts the desktop shortcut back even after the user unticked it or deleted it; with the installer for everyone it lands on the Public desktop, for every user. winget upgrades do the same."

## User Scenarios & Testing *(mandatory)*

### User Story 1 - An update doesn't bring back a shortcut the user doesn't want (Priority: P1)

A user installed Pickets without the desktop shortcut (unticked on the Options page, or `DESKTOPSHORTCUT=0`), or
deleted the shortcut later. Pickets updates itself (the in-app "Install now", `winget upgrade`, or running a newer
installer). Today the newer installer runs without its wizard, so its default (make a shortcut) applies, and the
upgrade installs fresh: the shortcut comes back, on the Public desktop for every user with the installer for
everyone. After the fix an upgrade makes a shortcut only when one is on that desktop now.

**Why this priority**: an app that puts back what the user removed, on every update and for every user of the PC,
is the kind of thing that gets it uninstalled.

**Independent Test**: read the installer's rules from `Package.wxs` and work out, for a first install and for an
upgrade with and without the shortcut on the desktop, whether the shortcut is made.

**Acceptance Scenarios**:

1. **Given** Pickets installed without a desktop shortcut (unticked, `DESKTOPSHORTCUT=0` or deleted later), **When**
   a newer version is installed over it (in-app update, `winget upgrade`, or a newer installer), **Then** no desktop
   shortcut is made.
2. **Given** Pickets installed with its "Pickets" desktop shortcut still on the desktop, **When** a newer version is
   installed over it, **Then** the shortcut is there afterward.
3. **Given** an upgrade, **When** `DESKTOPSHORTCUT=1` is given, **Then** the shortcut is made even if it was gone;
   `DESKTOPSHORTCUT=0` makes none even if it was there.
4. **Given** no Pickets installed, **When** the installer runs without `DESKTOPSHORTCUT`, **Then** the shortcut is
   made (unchanged first install).
5. **Given** the wizard (a first install), **When** the user unticks "Create a desktop shortcut", **Then** no shortcut
   is made.

### Edge Cases

- The installer for everyone looks at the Public desktop (where it puts the shortcut), the just-for-me installer at
  the user's own desktop; each looks where it would put it.
- A shortcut the user renamed counts as gone: the upgrade doesn't add a second one, and the renamed one stays.
- Upgrading from 1.18.x (before this fix) is covered too: the decision is made by the new installer, not by the
  version being replaced.
- An interactive upgrade shows the Options page with the box ticked only when the shortcut is on the desktop now.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: A first install MUST keep making the shortcut unless unticked or `DESKTOPSHORTCUT=0` (→ UPD-044).
- **FR-002**: An upgrade over an installed Pickets MUST make the shortcut only when a "Pickets" shortcut is on the
  desktop the installer puts it on, unless `DESKTOPSHORTCUT` is given (→ UPD-048).

## Living Spec Changes *(mandatory)*

| Requirement | Area file | Change | Text in docs/specs |
|-------------|-----------|--------|--------------------|
| UPD-044 | docs/specs/updates.md | changed | A first install makes a "Pickets" desktop shortcut unless "Create a desktop shortcut" is unticked on the setup's Options page, or `DESKTOPSHORTCUT=0` is given to a silent install. |
| UPD-048 | docs/specs/updates.md | new | An upgrade over an installed Pickets (the in-app update, `winget upgrade` or a newer installer) makes the desktop shortcut only when a "Pickets" shortcut is on that desktop now (the Public desktop for the installer for everyone, the user's own for just me), so one that was unticked or deleted stays gone; `DESKTOPSHORTCUT=1` or `0` given to the upgrade decides instead. |

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: After any number of updates, a PC whose user removed the Pickets desktop shortcut has none.
- **SC-002**: A PC that kept the shortcut still has exactly one after an update.

## Assumptions

- Decision (recorded): the desktop itself is the record of the choice. The installer looks for `Pickets.lnk` on the
  desktop it would put the shortcut on, before the old version is removed. A value remembered in the registry was
  considered and dropped: it can't tell a deleted shortcut from a kept one, it doesn't exist for installs made before
  this fix, and the installer for everyone would need it in a machine-wide key. Because the fix is in the installer,
  winget and manual upgrades are covered too, and the in-app updater's command line is unchanged (UPD-023).
- The installer no longer has a default value for `DESKTOPSHORTCUT` in its property table; the default is set during
  the install instead. This also keeps an unticked box unticked on its way from the wizard to the install (a
  property-table default would otherwise come back there).
