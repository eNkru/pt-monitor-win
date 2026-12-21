# Implement — Shima-inspired UI redesign

Ordered checklist. Build after every phase: `dotnet build -c Release`.

## Phase 1 — Tokens + self-drawn controls (`App.axaml`)

- [x] Add `Application.Resources` semantic brushes: Paper*, Ink*, Ok/Warn/Danger, Island*,
      OnIsland*, DownAccent/UpAccent, Sunset gradient.
- [x] Replace old style block with the new semantic classes:
      `paperWindow`, `paperCard`, `paperInset`, `segTrack`, `iconButton`, `statusPill`,
      text classes (`serifTitle`, `pageTitle`, `microLabel`, `cardLabel`, `cardHint`,
      `valueMono`), island classes (`islandChip`, `islandCard`, `islandRate`, `islandUnit`,
      `islandArrow`, `islandHint`).
- [x] Custom templates: `CheckBox.switch`, `RadioButton.segment`, `Button.pill`
      (primary/ghost/danger/sm), `TextBox`/`NumericUpDown`/`ComboBox` repo styling,
      thin `ScrollBar`.
- [x] Delete `Views/OutlinedText.cs` + its styles once no view references it.
- [x] `dotnet build -c Release`.

## Phase 2 — Floating chip + desktop widget (island)

- [x] Add `RateParts` helper (App layer): split `ByteRateFormatter.Rate` into value/unit.
- [x] Rewrite `FloatingSpeedWindow.axaml`: island capsule, numbers view, graph view with
      top fade + plain-text readouts + 60 s / now labels, hover panel (server lines + hint).
- [x] Rewrite `FloatingSpeedWindow.axaml.cs`: mode/width/radius, region from live Bounds on
      `SizeChanged`/`ScalingChanged`, hover expand/collapse, server line update API,
      remove tooltip, remove TV constants.
- [x] Extend `AppServices.UpdateFloatingRates` to push per-server lines to the chip.
- [x] Rewrite `DesktopWidgetWindow.axaml` + `.cs`: island material, hover header, rate row,
      sparkline, status pill; drop OutlinedText; update CardWidth/CardHeight and dot brushes.
- [x] Update `SpeedGraph` colors to island accents.
- [x] L10n: `Offline`, hover/tooltip-related keys as needed.
- [x] `dotnet build -c Release`.

## Phase 3 — Main panel (paper)

- [x] Rewrite `MainPanelWindow.axaml`: paper window, header, overview card, segmented
      filter, server headers, torrent cards, expanded inset grid, failure card, overflow,
      footer pills.
- [x] Update `MainPanelWindow.axaml.cs`: new label element names, keyboard row expansion
      (`Focusable`, `KeyDown` Enter/Space), keep drag/dismiss/refresh/preferences/quit.
- [x] Align `PanelViewModel.StateBrush` colors to the palette (download ok, seeding blue,
      error danger, else muted).
- [x] `dotnet build -c Release`.

## Phase 4 — Preferences + server editor (paper)

- [x] Rewrite `PreferencesWindow.axaml`: borderless paper shell, rail nav + 4 pages,
      preview stage, grouped cards, reset page + live line, resize grip, title-bar buttons.
- [x] Rewrite `PreferencesWindow.axaml.cs`: nav switching, page reset, segmented language &
      mode handlers, preview update from aggregate, title drag/min/close/Esc, localization of
      all new strings, keep Reload/settings writes/server actions/editor dialog.
- [x] Rewrite `ServerEditorWindow.axaml` + `.cs`: borderless paper shell, segmented type,
      switch rows, notices, footer pills, Esc/drag/close; keep validation/test/save logic.
- [x] L10n additions for both languages (all new keys).
- [x] `dotnet build -c Release`.

## Phase 5 — Verification + docs

- [x] `dotnet run --project src/PTMonitor.Cli -c Release -- --selftest`
- [x] `dotnet test tests/PTMonitor.Core.Tests -c Release`
- [x] Launch `dotnet run --project src/PTMonitor.App -c Release` briefly; confirm process
      survives and `ptmonitor.log` shows the startup timeline (no crash).
- [x] Grep for stale references (`OutlinedText`, `floatingChipShadow`, `desktopWidgetSurface`,
      `prefHint`, old keys) and remove leftovers.
- [x] Update `README.md` UI sections (panel, chip, desktop widget, preferences, editor).
- [x] Update `.trellis/spec/frontend/component-guidelines.md` and `lifecycle-and-tray.md` to
      describe the paper/island system, custom controls, borderless dialogs, chip hover-expand
      and region re-application.
- [x] Record verification evidence in task notes; commit.

## Validation commands

```bash
dotnet build -c Release
dotnet run --project src/PTMonitor.Cli -c Release -- --selftest
dotnet test tests/PTMonitor.Core.Tests -c Release
```

## Rollback points

- After Phase 1 (styles only), Phase 2 (island surfaces), Phase 3 (panel), Phase 4 (settings),
  each in its own commit so any phase can be reverted independently.
