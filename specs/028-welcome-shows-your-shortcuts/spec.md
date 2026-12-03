# Feature Specification: The Welcome shows your shortcuts

**Feature Branch**: `028-welcome-shows-your-shortcuts`

**Created**: 2026-12-03

**Status**: Implemented

**Input**: User description: "The Welcome tips always show Ctrl+Alt+F and Ctrl+Alt+H, even after the user changed those shortcuts or turned global shortcuts off"

## User Scenarios & Testing *(mandatory)*

### User Story 1 - The tour teaches the keys that work (Priority: P1)

A user who changed the search shortcut to Ctrl+Shift+Space opens About → Welcome tour. The tip says Ctrl+Shift+Space
searches every fence. A user who turned global shortcuts off is pointed to Home's Search fences and Hide all fences
buttons instead of keys that do nothing.

**Why this priority**: a tour that teaches keys that don't work is worse than none.

**Independent Test**: open the Welcome with changed shortcuts, and with shortcuts off, and read the tip.

**Acceptance Scenarios**:

1. **Given** default settings, **When** the Welcome opens, **Then** the tip names `Ctrl+Alt+F` and `Ctrl+Alt+H`.
2. **Given** the search shortcut `Ctrl+Shift+Space` and hide-or-show `Ctrl+Alt+Q`, **When** the Welcome opens,
   **Then** the tip names those.
3. **Given** global shortcuts off, **When** the Welcome opens, **Then** the tip names Home's `Search fences` and
   `Hide all fences` and no keys.

### Edge Cases

- The first-run Welcome uses the defaults (nothing was changed yet).

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: The Welcome's shortcut tip MUST name the user's shortcuts, or Home's buttons with shortcuts off (→ APP-081).

## Living Spec Changes *(mandatory)*

| Requirement | Area file | Change | Text in docs/specs |
|-------------|-----------|--------|--------------------|
| APP-081 | docs/specs/app.md | changed | It explains the basics in four tips (nothing changes until you say so; right-drag on empty desktop draws a fence and left-drag selects across fences; double-click a title to roll it up; the search shortcut searches every fence and the hide-or-show shortcut hides or shows all fences, naming the user's own shortcuts, `Ctrl+Alt+F` and `Ctrl+Alt+H` by default; with global shortcuts off that tip names Home's `Search fences` and `Hide all fences` instead) and offers two buttons: `Organize my desktop for me` (the default, Enter) and `I'll set it up myself` (Esc). |

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: The Welcome never names a shortcut that isn't the user's working one.

## Assumptions

- Home's buttons are named `Search fences` and `Hide all fences` (APP-021, APP-025).
