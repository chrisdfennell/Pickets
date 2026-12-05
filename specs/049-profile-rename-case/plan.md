# Implementation Plan: A profile can be renamed to its own name in another letter case

**Branch**: `049-profile-rename-case` | **Date**: 2026-12-04 | **Spec**: [spec.md](spec.md)

**Input**: Feature specification from `/specs/049-profile-rename-case/spec.md`

## Summary

`AskProfileName` in `Pickets/MainWindow.Profiles.cs` compared the new name with every profile, the one being renamed
included. Move the comparison into a pure `MainWindow.ProfileNameTaken(profiles, name, renaming)` that leaves
`renaming` out, give `AskProfileName` an optional `renaming` parameter, and pass the profile from `RenameProfile`.

## Technical Context

**Language/Version**: C# 12 on .NET 8

**Primary Dependencies**: WPF

**Storage**: `Profiles[].Name`, `ActiveProfile` (unchanged)

**Testing**: unit test of `ProfileNameTaken` in `tests/Pickets.Tests/Specs/ProfileSpecTests.cs`

**Target Platform**: Windows 10/11, x64 and arm64

**Project Type**: desktop app

**Performance Goals**: N/A

**Constraints**: none

**Scale/Scope**: one pure function, two call sites

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

- **I. Living spec**: PROF-014 sharpened first. Pass.
- **II. Spec Kit flow**: this folder. Pass.
- **III. Test-first, cited**: the test fails first. Pass.
- **IV–VI**: no effect. Pass.
- **VII. Simple**: one pure function. Pass.

## Project Structure

### Documentation (this feature)

```text
specs/049-profile-rename-case/
├── spec.md
├── checklists/requirements.md
├── plan.md              # This file
└── tasks.md
```

### Source Code (repository root)

```text
Pickets/MainWindow.Profiles.cs                    # ProfileNameTaken, AskProfileName, RenameProfile
docs/specs/profiles.md                            # PROF-014
tests/Pickets.Tests/Specs/ProfileSpecTests.cs     # PROF-014
```

**Structure Decision**: existing files only.

## Complexity Tracking

None.
