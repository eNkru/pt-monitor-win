# Execution plan

## Preconditions

- [ ] Confirm visual-system, main-panel, floating-surface, and preferences-editor child work is complete.
- [x] Record available environment details: Windows 10.0.26300, 2560×1440 primary display, 150% `AppliedDPI=144`, work area 2512×1440. Current theme and app language were not captured.
- [ ] Read the frontend spec index and quality checklist before testing.

## Static verification

- [ ] Enumerate all five windows and inspect XAML/code-behind for compiled binding coverage, visible labels/tooltips, localization wiring, wrapping, minimum text sizes, and retained window/lifecycle conventions.
- [x] Inspect light/dark theme resource wiring and contrast-sensitive controls statically; runtime theme matrix not performed.
- [x] Inspect keyboard event wiring, visible focus style definitions, Escape/cancel behavior and enabled/disabled code paths statically; actual traversal/focus visuals not exercised.

## Automated verification

Run from repository root:

```bash
dotnet build -c Release
dotnet test tests/PTMonitor.Core.Tests -c Release
dotnet run --project src/PTMonitor.Cli -c Release -- --selftest
```

Record command output and failures in `verification.md`. If an app startup change is involved, launch the app and verify the process remains alive for at least 30 seconds with a clean log.

## Manual matrix

- [ ] Main panel matrix — not runtime-verified in this code-only pass.
- [ ] Desktop widget matrix and tray interaction — not runtime-verified in this code-only pass.
- [ ] Floating speed window matrix and varied wallpapers — not runtime-verified in this code-only pass.
- [ ] Preferences matrix, keyboard use and save round-trip — not runtime-verified in this code-only pass.
- [ ] Server editor matrix, keyboard use and form round-trip — not runtime-verified in this code-only pass.
- [ ] Tray/polling/persistence/quit manual regressions — not runtime-verified in this code-only pass.

## Evidence and completion

- [ ] Screenshots — omitted because this is a source-only review and the attempts to bring app windows forward yielded obstructed/blank captures.
- [x] Write `verification.md` with source and automated results, explicit unverified matrix items, and deferred rationale.
- [x] No failed automated check remains.
- [x] Confirm source-review and automation acceptance criteria; rendered UI acceptance remains deferred and is not claimed complete.
