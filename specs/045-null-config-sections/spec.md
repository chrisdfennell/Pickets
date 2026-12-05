# Feature Specification: A settings file with empty sections, or a failed start, never leaves Pickets stuck

**Feature Branch**: `045-null-config-sections`

**Created**: 2026-12-04

**Status**: Implemented

**Input**: User description: "A config.json that is valid JSON but holds `\"Options\": null` (or null Fences, Profiles, Rules) is read as good, the main window then fails while it is built, and Pickets keeps running with no window and no tray icon, holding the single-copy lock: every later start quits silently and only Task Manager helps"

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Empty sections in the settings file take their defaults (Priority: P1)

A hand-edited or half-repaired `config.json` holds `"Options": null`, `"Fences": null`, `"Profiles": null` or
`"Rules": null`, or a `null` inside one of those lists. Today the file counts as readable, the Pickets window fails
while it is being built and Pickets never shows up. After this change such an entry is read as if it were missing:
it takes its default and everything else in the file is kept.

**Why this priority**: Pickets doesn't start at all, and the user can't tell why.

**Independent Test**: read a config.json with null sections and null list entries.

**Acceptance Scenarios**:

1. **Given** a config.json with `"Options": null`, `"Fences": null`, `"Profiles": null` and `"Rules": null`,
   **When** Pickets reads it, **Then** it gets the default settings, no fences, no profiles and the two default rules,
   and the file isn't set aside as damaged.
2. **Given** a fence list `[null, { "Name": "Kept", "ItemPaths": null, "Tabs": [null, { "Name": null }] }]`,
   **When** it is read, **Then** there is one fence "Kept" with no items and one tab named "Tab".
3. **Given** profile and rule lists holding `null` entries, a profile with `"Fences": null` and a rule with
   `"TargetFence": null`, **When** they are read, **Then** the null entries are dropped, the profile has no fences and
   the rule goes to "Documents".

---

### User Story 2 - A start that fails says so and quits (Priority: P1)

Something else unexpected goes wrong while the Pickets window is being built. Today the error is shown, marked as
handled, and Pickets runs on without a window or tray icon, holding the single-copy lock, so every later start
quits silently and `--restore-icons` says Pickets is running. After this change Pickets logs the error, says it
couldn't start (with the reason and where the log is), brings the desktop icons back if it hid them, and quits with
exit code 1, so the next start works.

**Why this priority**: the only way out today is Task Manager.

**Independent Test**: run the start-up step with a window that fails to build and see what it does.

**Acceptance Scenarios**:

1. **Given** the window fails to build with an error "boom", **When** Pickets starts, **Then** the error log gets a
   "Startup" entry, Pickets says "Pickets couldn't start: boom" followed by "The details are in the error log:" and
   the log's path, the desktop icons are brought back, and Pickets quits with exit code 1.
2. **Given** the window builds, **When** Pickets starts, **Then** nothing of that happens and the window is used.
3. **Given** the window failed before it read config.json, **When** Pickets quits, **Then** config.json is left as
   it was (never overwritten with a fresh layout).

### Edge Cases

- A config.json that isn't valid JSON is still damaged (CFG-011, unchanged).
- The same filling applies to config.json.bak when it is read instead.
- Bringing the icons back only acts when Pickets hid them (DESK, unchanged).

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: A null section or a null list entry in config.json MUST be read as missing: defaults filled in, the
  rest kept, the file not treated as damaged (→ CFG-015).
- **FR-002**: When the window fails to build at start, Pickets MUST log it, say so, bring the desktop icons back and
  quit with exit code 1 (→ APP-112).
- **FR-003**: A window that never read config.json MUST NOT save over it when it closes (→ APP-112).

## Living Spec Changes *(mandatory)*

| Requirement | Area file | Change | Text in docs/specs |
|-------------|-----------|--------|--------------------|
| CFG-015 | docs/specs/config.md | added | A config.json (or config.json.bak) that holds `null` for `Options`, `Fences`, `Profiles` or `Rules` is read as if that entry were missing (CFG-005) and isn't treated as damaged; `null` entries in those lists are dropped, and a fence, tab, profile or rule whose list or name is `null` gets an empty list or its default name ("Fence", "Tab", "Profile"; a rule's fence "Documents"). |
| APP-112 | docs/specs/app.md | added | When the Pickets window can't be built at start, Pickets logs the error ("Startup"), brings the desktop icons back (if it hid them), says "Pickets couldn't start: <reason>" with "The details are in the error log:" and the log's path, and quits with exit code 1 instead of running on without a window; a window that never read config.json doesn't save over it. |

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: A config.json with any of its four lists set to null starts Pickets 100% of the time, with the rest of
  its settings kept.
- **SC-002**: A failed start leaves 0 Pickets processes running.

## Assumptions

- Decided (reversible, recorded here): null sections are filled with defaults rather than treated as damaged. That
  keeps the most of the user's data: everything else in the file is newer than the backup, which may be a day old or
  missing.
- Decided: the failure message uses Windows' own message box, since Pickets' theme may be what failed.
