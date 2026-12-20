# Technical design

## Verification boundary

This task is a validation pass over the five existing Avalonia surfaces, not a UI redesign. It will inspect and exercise the already-implemented views and supporting lifecycle/localization code without adding new product behavior unless a blocking defect is found.

## Surfaces and matrix

The verification target is:

- Main panel
- Desktop widget
- Floating speed window
- Preferences window
- Server editor window

Each surface is checked in English and Simplified Chinese, light and dark themes, and at 100%, 150%, and 200% Windows display scaling. The dialog surfaces additionally use a smaller work area and long-text/server-list cases. Floating surfaces are checked against varied wallpapers and their documented click, drag, context-menu, and close gestures.

## Evidence and defect handling

Record each matrix run in `verification.md` with environment, surface, result, and notes. Capture screenshots for representative theme/language/DPI states and all failures. A defect is considered blocking when it causes critical clipping, unreadable contrast, inaccessible focus, broken localization, process loss, or regression of tray/polling/persistence behavior. Fixes that change product code must be scoped to the defect and re-run through the relevant matrix rows.

Deferred non-blocking findings must be recorded with an explicit rationale and either a follow-up task reference or a statement that no follow-up is warranted.

## Validation layers

1. Static review of XAML/code-behind against compiled bindings, labels, localization, focus, window sizing, and lifecycle conventions.
2. Automated checks: Release build, core tests, CLI selftest, and any repository-provided checks.
3. Manual Windows launch/lifecycle checks: tray, panel dismissal, floating surfaces, preferences save/restart, quit, and monitor survival.
4. Final report and screenshots persisted under this task directory.

No new abstraction, dependency, resource dictionary, or automated UI framework is introduced.
