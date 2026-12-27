# Plan for the Desktop fence label

## Design

Use the existing .NET catalogs and the ordinary fence test. Resolve the label against all names
in the current layout, including closed fences. Refresh it when names or membership change.
Use it in the WPF windows and formatted messages. Keep the canonical name for lookups, repair,
storage and sorting. In the editor, keep the selected target separate from the displayed text.
Never infer a stored target by reverse-translating user input.

## Constitution check

- I–III. Record the exact living requirements, test them against the previous behavior, then implement.
- IV–V. No file operations, migrations or new network access. Use temporary desktop and settings folders.
- VI. Keep US English as the fallback and use the same labels for visible and accessible text.
- VII. Reuse DesktopTakeover, FenceWindow and RulesDialog. No new package, project or service.

## Validation

Check collision handling and fallback with xUnit. Exercise real WPF names, renaming, rule selection,
typed input and file assignment in isolation. Run both Release suites and the strict spec check.
