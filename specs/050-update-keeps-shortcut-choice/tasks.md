---

description: "Task list for an update that keeps the desktop shortcut choice"
---

# Tasks: An update keeps the desktop shortcut choice

**Input**: Design documents from `/specs/050-update-keeps-shortcut-choice/`

**Prerequisites**: plan.md, spec.md (Living Spec Changes: UPD-044 changed, UPD-048 new)

**Tests**: MANDATORY (constitution III).

## Format: `[ID] [P?] [Story] Description`

## Phase 1: Living spec

- [x] T001 Rewrite UPD-044 and add UPD-048 in docs/specs/updates.md exactly as the Living Spec Changes table says

## Phase 2: User Story 1 - An update doesn't bring back a shortcut the user doesn't want (Priority: P1) 🎯 MVP

- [x] T002 [US1] In tests/Pickets.Tests/Specs/UpdateSpecTests.cs: work out DESKTOPSHORTCUT from Package.wxs (Property
  table default, then the SetProperty rules after AppSearch, evaluated by a small MSI-condition evaluator) for a
  first install, an upgrade with and without `Pickets.lnk` on the desktop, and `DESKTOPSHORTCUT=0`/`1` given; the
  search looks for the shortcut's own name in `[DesktopFolder]` (UPD-044, UPD-048)
- [x] T003 [US1] Run: the UPD-048 upgrade-without-shortcut case fails (the Property table default 1 applies)
- [x] T004 [US1] Package.wxs: drop the default Value, add the `PICKETSDESKTOPLNK` search and the `SetProperty`
- [x] T005 [US1] Run the update tests: they pass

## Phase 3: Validate

- [x] T006 `pwsh tools/spec-check.ps1` passes (strict)
- [x] T007 `dotnet test tests/Pickets.Tests -c Release` passes
- [x] T008 `dotnet build Pickets.Installer -c Release -p:Platform=x64` (and `-p:PerUser=true`) builds, ICE checks included
- [x] T009 Mutation check: the failing run in T003
- [x] T010 Converge: spec, plan, tasks and code agree

## Converge

- Converged on 2026-12-04; the mutation check is the failing run in T003 (an upgrade without the shortcut got
  DESKTOPSHORTCUT 1 from the Property-table default). Both MSIs build locally with WiX 5.0.2 and its ICE checks;
  decompiled, each has the `PICKETSDESKTOPLNK` AppSearch on `[DesktopFolder]` and `SetDESKTOPSHORTCUT` after AppSearch
  (first sequence). The Windows Installer run itself (a real upgrade on a desktop) wasn't done here.
