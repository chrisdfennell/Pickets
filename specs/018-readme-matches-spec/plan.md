# Implementation Plan: README agrees with the living spec

**Branch**: `018-readme-matches-spec` | **Date**: 2026-12-03 | **Spec**: [spec.md](spec.md)

**Input**: Feature specification from `/specs/018-readme-matches-spec/spec.md`

## Summary

Rewrite four README.md sentences ("Light on your PC", "Global shortcuts", "Updates itself", the CI sentence in
"Build and run") to say what MON-153/157, KEY-001, UPD-002 and REL-001/040 say. No code or requirement changes.

## Technical Context

**Language/Version**: Markdown

**Primary Dependencies**: none

**Storage**: N/A

**Testing**: none new: no behavior or requirement changes (constitution III applies to new or changed requirements);
the spec check's American English scan covers README.md

**Target Platform**: GitHub README

**Project Type**: desktop app (documentation)

**Performance Goals**: N/A

**Constraints**: American English

**Scale/Scope**: four sentences

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

- **I. Living spec**: README follows the requirements as they are. Pass.
- **II. Spec Kit flow**: this folder. Pass.
- **III. Test-first**: no new or changed requirement, so no new test. Pass.
- **IV–VII**: no effect. Pass.

## Project Structure

### Documentation (this feature)

```text
specs/018-readme-matches-spec/
├── spec.md
├── checklists/requirements.md
├── plan.md              # This file
└── tasks.md
```

### Source Code (repository root)

```text
README.md
```

**Structure Decision**: README only.

## Complexity Tracking

None.
