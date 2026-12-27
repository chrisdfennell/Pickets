# Auto-Import fence labels

## Design

Keep name-based routing. Set a nullable string on the new model inside EnsureRealFence only for
Auto-Import. Omit it when absent. The existing JSON copies used for layouts and profiles carry it
without a migration. Validate the three supported IDs against the original name and kind before
displaying a catalog label. Reuse the current Desktop handling for conflict resolution and
refreshes, including closed fences in the active layout. Use visible names for selection and
accessibility and saved names for rule targets. Clear the ID after a valid change of name.

## Constitution check

- I–III. Record exact living specs, then failing tests, then implementation.
- IV–V. No new file operations or network requests. Use temporary test folders and sandbox settings.
- VI. Reuse the US English fallback, all bundled catalogs and the same labels for keyboard and screen-reader users.
- VII. Keep .NET 8, WPF, System.Text.Json and xUnit. No new project, dependency or service.

## Verification

Check IDs and copies with xUnit. Exercise Auto-Import, renaming, conflicting names and rule targets
in real WPF windows. Run both Release suites and the strict spec check. Check translations,
saved names and item paths across a language change.
