# Feature Specification: A shortcut another app took while a shortcut box had focus is let go for good

**Feature Branch**: `codex-review-fixes`

**Created**: 2026-12-05

**Status**: Implemented

**Input**: User description: "Codex review of PR #26: if another app takes a shortcut while it is suspended, a failed Resume() removes its action but leaves its key in _keys. If that shortcut becomes available before a later resume, it is registered globally without an action; UnregisterAll() then cannot release it because it iterates _actions, leaving the shortcut reserved by Pickets until the process exits. Remove the key mapping when its action is removed, or retain the action for a later retry."

## User Scenarios & Testing *(mandatory)*

### User Story 1 - A shortcut Pickets couldn't take back isn't held by Pickets later (Priority: P1)

The user clicks a shortcut box in Settings, so Pickets lets go of its global shortcuts (KEY-025). Meanwhile another
app (a screen recorder starting up, say) registers Ctrl+Alt+F, which is Pickets' "Search fences" shortcut. When the
box loses focus, Pickets can't take Ctrl+Alt+F back, so that shortcut is off, as KEY-023 expects. The recorder
quits later. Today the next time any shortcut box gets and loses focus, Pickets grabs Ctrl+Alt+F again but does
nothing with it: the key is dead for every app. Changing any shortcut in Settings then can't fix it either (Pickets
blames "another app", itself) and only quitting Pickets frees the key.

**Why this priority**: it makes a key combination dead system-wide with no visible cause, and the KEY-023 message
points at the wrong app.

**Independent Test**: with a real but unused key combination, let go of Pickets' shortcuts, have a second window
take one, take them back (fails for that one), let the second window go, let go and take back again; check another
window can still register the combination, and can after Pickets' shortcuts are closed.

**Acceptance Scenarios**:

1. **Given** another app took one of Pickets' shortcuts while a shortcut box had focus, **When** the box loses
   focus, **Then** that shortcut stays off and Pickets doesn't hold it.
2. **Given** that app has since let the keys go, **When** a shortcut box gets and loses focus again, **Then**
   Pickets still doesn't take those keys: other apps can register them.
3. **Given** the same, **When** the shortcuts are registered again from Settings (KEY-022) or Pickets starts,
   **Then** the shortcut is registered as usual (it works again if the keys are free).

### Edge Cases

- Pickets' other shortcuts that it could take back keep working through later focus changes (KEY-025).
- Retrying the lost shortcut on every focus change was considered and not taken: a shortcut that comes and goes
  with focus changes, while Settings says nothing about it, is harder to understand than one that stays off until
  the shortcuts are registered again.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: A shortcut Pickets couldn't register again after a shortcut box lost focus MUST stay off, and Pickets
  MUST NOT hold its keys afterward through later focus changes or after its shortcuts are closed; it comes back on
  the next full registration (→ KEY-027).

## Living Spec Changes *(mandatory)*

| Requirement | Area file | Change | Text in docs/specs |
|-------------|-----------|--------|--------------------|
| KEY-027 | docs/specs/shortcuts.md | added | A shortcut another app took while Pickets had let go of its shortcuts (KEY-025) stays off when the box loses focus, and Pickets doesn't hold its keys again by itself: later focus changes don't take them back, even once that app has let them go, so other apps can use them. It comes back when the shortcuts are next registered (KEY-022) or Pickets starts. |

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: 0 key combinations stay reserved by Pickets without a Pickets action behind them.
- **SC-002**: After changing a shortcut in Settings, a shortcut whose keys are free registers without a KEY-023
  message.

## Assumptions

- "Stays off until registered again" matches what the code already intended ("one that another app took in the
  meantime stays off"); only the leftover key record was wrong.
