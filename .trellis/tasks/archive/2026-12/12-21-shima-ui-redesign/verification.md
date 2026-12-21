# Verification — Shima-inspired UI redesign

## Automated gates

- `dotnet build -c Release` — succeeded, 0 errors. One pre-existing warning
  (`AVLN3001` for `ServerEditorWindow`, whose constructor takes the optional
  existing server).
- `dotnet run --project src/PTMonitor.Cli -c Release -- --selftest` — OK (700 checks).
- `dotnet test tests/PTMonitor.Core.Tests -c Release` — 156/156 passed.
- Startup gate: `dotnet run --project src/PTMonitor.App -c Release --no-build`,
  process alive after 30 s, clean `ptmonitor.log` with the startup timeline
  (`windows=698.6 total=698.6 ms`, same order of magnitude as the baseline).

## Visual checks on Windows (3840×2160 @ 150% scaling, live app)

Real screenshots were captured from the running app (temporary local-only
debug hook to open each window; the hook was removed before commit; nothing was
written to settings):

- **Main panel** (`shot-panel.png`) — paper card, header with mark/serif name and
  freshness pill, overview card with hero rates + tiles, sliding filter, torrent
  cards with state dots / progress / percent / `↗`, footer pills. 2 servers,
  ~4100 torrents (100-row cap + scroll) live data rendered correctly.
- **Floating chip** (`shot-chip-rest.png`, `shot-chip-hover.png`, `shot-zh.png`)
  — Numbers capsule 304×~89 logical with pill corners; real pointer hover
  expanded it to the per-server breakdown (QB / TR lines + gesture hint) and the
  Win32 region followed (456×269 physical); collapsed on leave. Graph mode
  rendered in the full-screen shot with top-corner readouts, fade and
  `60s ago` / `now`.
- **Desktop widget** (`shot-widget-pw.png`, `shot-zh.png`) — island card render
  verified with `PrintWindow` and visible on the desktop in the full-screen
  capture at bottom-right (rates, sparkline, status pill `N active`); hover
  header and lock logic unchanged (code path untouched).
- **Preferences** (`shot-prefs2.png`, `shot-displays.png`, `shot-servers.png`,
  `shot-zh.png`) — borderless paper window centered on screen
  (852×672 logical at 150% scaling), rail navigation with active sunset bar,
  General page (language segmented, poll spinner, tray tooltip switch),
  Displays page (live preview stage with real aggregate rates, chip/widget/panel
  cards), Servers page (switch + endpoint + edit/delete), Chinese localization
  applied live via `L10n.SetLanguage(Chinese)` debug run.
- **Server editor** (`shot-editor.png`) — borderless paper dialog, segmented
  qBittorrent/Transmission, pill inputs, hint rows, switches, footer pills
  (500 logical wide × ~819 tall, fits the work area).

## Not verified / limitations

- Keyboard-only walkthrough (Tab order, focus rings, Enter/Space row expansion,
  Esc in dialogs) was implemented but not exercised with a real keyboard.
- 100% and 200% scaling were not exercised; 150% was. Layout sizing is logical
  px and unchanged in approach from the previous windows.
- Desktop widget visibility specifically after **Win+D** was not observed in a
  live capture (the widget's on-desktop render is confirmed; the pin/Win+D code
  paths were not modified).
- Right-click menus remain the native Avalonia `ContextMenu` styled by the
  light Fluent theme, not a custom paper card (documented deviation from the
  proposal mockup).
- Segmented controls render as a checked white pill per cell rather than an
  animated sliding indicator (visual result matches; motion is a future polish).
- TextBox focus/hover styling relies on Fluent template part overrides; static
  appearance verified, focus state not captured.
