# Pickets Constitution

Pickets organizes the Windows desktop into fences without ever owning the user's files. This constitution is the
set of rules every change to Pickets is checked against: by the `/speckit-plan` Constitution Check, by review, and
by CI. It follows the GitHub Spec Kit lifecycle (constitution, specify, clarify, plan, tasks, implement, validate).

## Core Principles

### I. The living spec is the source of truth

What Pickets does is written down in `docs/specs/` as numbered requirements (`PREFIX-NNN`, one area file per part
of the app, indexed in `docs/specs/README.md`). Code, README and release notes follow the living spec, never the
other way around.

- A behavior the living spec doesn't state doesn't ship.
- Numbers are never reused and requirements are never deleted: a dropped one is struck through with the version
  and what replaced it (`~~**FENCE-012**~~ Retired in 1.18.0, replaced by FENCE-031.`).
- A requirement says what the user sees or what `config.json` stores: values, defaults, limits, edge cases. Never
  "works correctly".
- When README.md states a number or promises a feature, a requirement states the same thing.

### II. Every change goes through Spec Kit (NON-NEGOTIABLE)

Every change, whether a feature, a bug fix, a GitHub issue or a small tweak, gets its own feature folder
`specs/NNN-short-name/` and goes through the whole flow:

1. `/speckit-specify` writes `spec.md`: user stories with acceptance scenarios, functional requirements, and the
   mandatory **Living spec changes** table that names every `docs/specs` requirement the change adds, changes or
   retires.
2. `/speckit-clarify` when anything is unclear: no `[NEEDS CLARIFICATION]` marker survives into the plan.
3. `/speckit-plan` writes `plan.md` and passes the Constitution Check below.
4. `/speckit-tasks` writes `tasks.md` in the order of principle III.
5. `/speckit-analyze` before implementing, to catch gaps between spec, plan and tasks.
6. `/speckit-implement` works through `tasks.md`.
7. Validate: `/speckit-converge` until it reports "Converged", and the quality gates below pass.

### III. Test-first, and tests name what they check (NON-NEGOTIABLE)

The order inside every change is fixed: living spec first, then a test that fails, then code.

- Every new or changed requirement is named by a test at an assertion that fails without the change:
  `Assert.True(ok, "FENCE-031 ...")`, or `// FENCE-031 <what>` directly above an `Assert.Equal`.
- Citations are honest: never cite an ID without an assertion that checks it.
- The test is seen failing before the fix is written (or the fix is reverted once to watch it fail).
- `[manual]` only for what needs the app on a real desktop (look and feel, Win32 z-order, real shell menus, real
  gestures); the logic around it is split out and tested. `[todo]` only for agreed work not built yet.
- Unit tests (`tests/Pickets.Tests`) first; UI tests (`tests/Pickets.UiTests`) only when a real window is needed.

### IV. The user's files and desktop come first

- Fences only decide where desktop items appear. Pickets never copies, moves or deletes a file except on an
  explicit user action (drop, rename, Delete to the Recycle Bin), and those can be undone.
- Until the user puts items in a fence, Pickets leaves the desktop alone; quitting brings back the icons it hid.
- Settings are saved continuously with a backup that a damaged file can never overwrite.
- Tests never touch the real desktop, `%AppData%\Pickets`, the network or a running Pickets: temp folders and
  `PICKETS_SANDBOX` only.

### V. Private and quiet

No telemetry and no personal data leaves the PC. The only network calls are the GitHub update check (can be turned
off) and the public IP lookup, which is off until the user turns it on. Nothing runs that the user didn't start.

### VI. Accessible and clear

Every fence and tile has a screen-reader name, everything works from the keyboard, and high-contrast themes are
honored. UI text and screen-reader labels may ship in other languages. American English is the source
and fallback for both. Keep the README, specs, release notes and commit messages in American English
(color, gray, center, canceled, dialog).

### VII. Simple

.NET 8 and WPF with a little WinForms; no third-party packages in the app; xUnit for tests. A change that adds a
project, a dependency or an abstraction justifies it in its plan's Complexity Tracking table.

## Quality Gates

A change is done when all of these pass, locally and in CI (`.github/workflows/build.yml`, x64 and arm64):

- `pwsh tools/spec-check.ps1`: every requirement in `docs/specs` is named by a test or tagged `[manual]`/`[todo]`,
  the specs parse, and the English text uses American spelling (CI runs the same check with `--strict`).
- `dotnet test tests/Pickets.Tests -c Release`.
- `dotnet test tests/Pickets.UiTests -c Release` when windows, start-up or the desktop changed.
- `/speckit-converge` reports "Converged" for the feature folder.

## Development Workflow

- Feature branch, pull request (the PR checklist mirrors these rules), CI green, squash-merge, then bump `<Version>`
  in `Pickets/Pickets.csproj` and tag `vX.Y.Z`.
- The feature folder `specs/NNN-short-name/` is merged with the change and kept as its record.
- No AI attribution anywhere: commits, PRs, release notes.

## Governance

This constitution overrides every other practice in the repo. `CLAUDE.md` holds day-to-day guidance for AI agents
and must agree with it. An amendment is a pull request that states why, updates the dependent templates
(`.specify/templates/overrides/`) and `CLAUDE.md`, and bumps the version: MAJOR for a removed or redefined
principle, MINOR for a new principle or section, PATCH for wording.

**Version**: 2.0.0 | **Ratified**: 2026-12-03 | **Last Amended**: 2026-12-26
