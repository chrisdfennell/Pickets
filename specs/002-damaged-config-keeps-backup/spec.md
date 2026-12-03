# Feature Specification: A damaged settings file never costs the last good backup

**Feature Branch**: `fix/spec-bugs` (feature folder `specs/002-damaged-config-keeps-backup/`)

**Created**: 2026-12-03

**Status**: Implemented (recorded after the fact; see commit 9d1a5dc)

**Input**: User description: "A damaged config.json never takes the place of the last good backup" (commit 9d1a5dc)

## User Scenarios & Testing *(mandatory)*

### User Story 1 - The backup survives a damaged file that can't be set aside (Priority: P1)

Pickets finds config.json damaged and restores the fences from config.json.bak, but can't rename the damaged file
(it is locked or read-only, for example). The damaged file stayed in place, so the next save made it the new
config.json.bak and the last good settings were gone. After the fix that save replaces config.json without touching
the backup, and later saves make backups as usual.

**Why this priority**: Losing the only good copy of someone's fences is the worst outcome a settings bug can have.

**Independent Test**: Put a damaged config.json and a good config.json.bak in a settings folder, mark the rename as
failed, save: config.json.bak still holds the good settings and config.json holds the restored ones.

**Acceptance Scenarios**:

1. **Given** a damaged config.json that couldn't be renamed and a good config.json.bak, **When** Pickets saves,
   **Then** config.json.bak is left as it was and config.json holds the restored settings.
2. **Given** that first save is done, **When** Pickets saves again, **Then** config.json.bak holds the previous
   config.json, as on every normal save.

---

### User Story 2 - Every damaged copy gets its own name (Priority: P2)

config.json is found damaged twice within the same second (two quick restarts, for example). The second damaged
copy wanted the same name as the first, so the rename failed and the damaged file stayed in place (story 1's bug).
After the fix the second copy is called `config.damaged-yyyyMMdd-HHmmss-2.json`, a third `-3`, and so on.

**Why this priority**: Rarer than story 1, but it is one way story 1's situation happened, and it loses evidence of
what went wrong.

**Independent Test**: Ask for a damaged-copy name three times for the same moment, creating each file: the names
end in `.json`, `-2.json` and `-3.json`.

**Acceptance Scenarios**:

1. **Given** no damaged copy yet, **When** config.json is set aside at 2026-12-03 14:05:09, **Then** it is named
   `config.damaged-20261203-140509.json`.
2. **Given** that file exists, **When** another damaged config.json is set aside in the same second, **Then** it is
   named `config.damaged-20261203-140509-2.json`, and the next one `-3`.

### Edge Cases

- The rename fails and there is no readable backup: Pickets starts with a fresh layout (CFG-012) and the first save
  still doesn't turn the damaged file into a backup.
- A save that fails leaves the "skip the backup" state in place, so the next save that succeeds still skips it.
- Only the first successful save after a failed rename skips the backup.
- When the damaged file can't be renamed, its content isn't kept: the next save replaces it.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: A damaged config.json MUST be set aside as `config.damaged-yyyyMMdd-HHmmss.json` in the same folder,
  with `-2`, `-3`… added before `.json` when that name is taken, never overwriting an earlier copy (→ CFG-011).
- **FR-002**: The fences and settings MUST then come from config.json.bak with the message CFG-011 states, as before
  (→ CFG-011).
- **FR-003**: When a damaged config.json can't be renamed, the next save MUST replace it without making it the
  backup (→ CFG-014).
- **FR-004**: Saves after that MUST make a backup again (→ CFG-014).

### Key Entities

- **config.json**: the fences and settings, saved continuously.
- **config.json.bak**: the previous good config.json, replaced on each save.
- **Damaged copy**: a config.json that couldn't be read, kept as `config.damaged-yyyyMMdd-HHmmss[-N].json` next to it.

## Living Spec Changes *(mandatory)*

| Requirement | Area file | Change | Text in docs/specs |
|-------------|-----------|--------|--------------------|
| CFG-011 | docs/specs/config.md | changed | When config.json can't be read, it is renamed to `config.damaged-yyyyMMdd-HHmmss.json` in the same folder (never overwritten: when that name is taken, `-2`, `-3`… is added before `.json`), the fences and settings come from config.json.bak, and Pickets says "Your Pickets settings file was damaged, so your fences were restored from the last backup." followed by "The damaged file was kept as:" and its path. |
| CFG-014 | docs/specs/config.md | new | When a damaged config.json can't be renamed, the next save replaces it without making it the backup: config.json.bak keeps the last good config. |

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: After a damaged config.json that couldn't be set aside, config.json.bak still holds the last good
  settings after the next save, every time.
- **SC-002**: Any number of damaged files set aside within one second each keep their own file; none is lost.
- **SC-003**: From the second save on, every save leaves a backup, as before the fix.

## Assumptions

- A rename can fail because the file is locked or read-only, or (before this fix) because a damaged copy from the
  same second already had the name.
- Pickets doesn't retry the rename later; keeping the good backup matters more than keeping the damaged content.
- The messages and the restore from config.json.bak (CFG-010 to CFG-013) are unchanged.
