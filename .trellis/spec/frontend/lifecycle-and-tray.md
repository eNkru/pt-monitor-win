# Lifecycle & Tray

> The tray icon is the app. Windows are disposable overlays.

---

## Startup

```csharp
// App.OnFrameworkInitializationCompleted
desktop.ShutdownMode = ShutdownMode.OnExplicitShutdown;
desktop.MainWindow = null;
AppServices.Initialize();
```

- There is no main window and closing the last window must not exit.
- `AppServices`'s constructor is ordered so the tray icon exists before
  anything that can block or paint: `Instance` → `Settings` → `L10n.SetLanguage`
  → the floating ticker → the tray icon and its glyph → `TrayIcon.SetIcons` →
  the secret store (DPAPI) → `MonitorStore` → the `StatusesChanged` hook
  and `Settings.Changed` → `UpdateTray()`/`Monitor.Start()` → the `Clicked`
  handler.
- The two optional windows are **posted**, not created inline: one
  `Dispatcher.UIThread.Post(…, DispatcherPriority.Background)` runs
  `SyncFloatingWindow()` and, when `Settings.Servers.Count == 0`, the first-run
  Preferences. `Background` priority lets the icon's first frame and the message
  loop win the queue, so neither window can delay the icon.
- The order carries invariants — re-read them before "tidying" it:
  `_trayIcon` must exist before `Settings.Changed += OnSettingsChanged`
  (`OnSettingsChanged` assigns `_trayIcon.Menu`), `Secrets` must exist before
  `new MonitorStore(...)`, `Monitor` before `UpdateTray()`/`StatusesChanged`/
  `Start()`, and `_floatingTicker` before anything that can call
  `SyncFloatingWindow()`.
- The launch path writes a **timeline** (`Core/Diagnostics/StartupTrace`):
  `Begin()` in `Program.Main` before `Log.Initialize`, one `Mark` per phase
  (`log-ready`, `avalonia`, `glyph`, `tray-set`, `stores`, `windows`), and one
  `Flush()` in the posted callback. One `startup: timeline …` line per launch,
  with cumulative, non-decreasing offsets and a `total`. No lock — every mark
  runs on the UI thread. The phase order mirrors the constructor order; keep the
  two in step or the offsets stop being monotonic.
- The measured baseline (Windows 10, build 1.0.0, 2026-11-05): `log-ready` at
  12 ms, `avalonia` at 345 ms, `tray-set` at 418 ms, `total` at 575 ms — the
  tray icon is visible well inside the 1500 ms target, and the dominant cost is
  the framework's own start-up, not the app's work. A regression hunt starts at
  the phase that grew against this baseline, not at the total.
- `Initialize()` is idempotent; `Instance` is assigned before anything that can
  re-enter.

---

## Show / hide

| Action | Result |
|---|---|
| Left-click tray icon | `TogglePanel()` |
| `Deactivated` on the panel | `HidePanel()` |
| `Escape` / `Cancel` | `HidePanel()` |
| Click on the floating chip | nothing — the chip is a drag handle, not a panel toggle |
| Double-click the floating chip | open the first enabled server's web console in the default browser (`OpenFirstServerWebConsole`) |
| Right-click the floating chip | paper context menu: one entry per enabled server (each opens that server's web console) / Preferences… / hide the chip / quit |
| X / `Close()` on a window | the window closes; the process stays in the tray (`OnExplicitShutdown`). `PreferencesWindow` clears its cached reference via its `Closed` handler. The panel has no close button (borderless) — it hides on deactivate/Esc. |
| Tray menu → Quit | `Quit()` |

`TogglePanel()` answers the tray click; `ShowPanel()` is the always-show variant
(it shows and activates an already-open panel instead of hiding it). Nothing in
the floating chip calls it any more — a single click on the chip does nothing.

Windows are cached in `AppServices` (`_panel`, `_preferences`, `_floating`) and reused. Only
`ServerEditorWindow` is created per open, because it is a modal dialog owned by
Preferences.

The panel's visibility is also the **poll scope**: `PanelViewModel.IsPanelVisible`
follows the window, and `MonitorStore.SetListDemand` tells the poll loops to
fetch the torrent list only while the panel is on screen. A hidden panel is not
rebuilt on every poll, and the servers are not asked for the whole torrent
list either (`frontend/viewmodel-guidelines.md`, `backend/concurrency-guidelines.md`).

What actually keeps the process alive is `ShutdownMode.OnExplicitShutdown` —
no window is ever `.Close()`d except the editor dialog; the panel and
preferences are `Hide()`n. Note: `AppServices.CanCloseWithoutQuitting` exists
but is currently **unreferenced** (dead code). Do not cite it as the reason
closing is safe, and do not build new behaviour on it without wiring it to a
`Closing` handler.

---

## Quit

```csharp
public void Quit()
{
    _quitRequested = true;
    Monitor.StopAsync();                       // fire and forget by design
    if (GetApp().ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        desktop.Shutdown();
}
```

`Quit` is the only path that ends the process. Do not call `desktop.Shutdown()`
from anywhere else.

---

## Panel positioning

`MainPanelWindow.PositionNearTray` docks to the bottom-right of the **primary**
screen's `WorkingArea`, divided by `RenderScaling`, using `EdgeGap = 12`. Height
comes from `DesiredSize` with a 360 fallback. Avalonia cannot ask the tray icon
for coordinates, so secondary taskbars are not detected (documented limitation).

When changing this, keep the `RenderScaling` division and the `double.IsNaN`
height guard.

---

## Freshness timer

`MainPanelWindow` owns one `DispatcherTimer` (1 s) calling
`ViewModel.RefreshFreshness()`. It starts in `OnOpened` and stops in `OnClosed`
**and in `HidePanel()`**, so a hidden panel does no work. Keep the stop — a
leaked timer keeps the panel alive and updates a header nobody sees.

---

## Floating speed chip

`FloatingSpeedWindow` is the optional always-on-top **island capsule**
(`Topmost`, `ShowActivated=False`, `SystemDecorations=None`,
`ShowInTaskbar=False`, fixed envelope size set from code), created and cached
by `AppServices`.
The body is **opaque** black (`IslandBg` `#0A0A0B`) — a translucent chip would
wash the rates out over a busy desktop — but the window paints nothing
(`Background="Transparent"` + `TransparencyLevelHint="Transparent"`), so the
corners outside the rounded shape are see-through instead of showing a square
window background. A per-pixel alpha window costs an alpha composition layer
every frame; that is accepted here because the capsule shape *is* the design.

- **Shape**: a `Border.islandChip` inside a fixed transparent **envelope
  window**; no bezel, no inner screen, no shadow, no decorative dots. The
  envelope is `max(Graph, rest, hover)` + 2 px margin, measured by
  `RecomputeEnvelope()` (`MeasureNumbers` unconstrained — rate rows measured with
  the widest rate form swapped in (`1023` + `B/s`) so live value updates never
  change the rest width; hover breakdown measured with `HoverPanel` shown for
  that synchronous measure only). The island Border is horizontally centred and
  top-anchored (`Margin="0,2,0,0"`) inside the envelope, and only its
  `Width`/`Height`/`CornerRadius` animate — the OS window never resizes or moves
  during the spring, which is what keeps the morph smooth. Numbers rest is a
  pill (`radius = height / 2`); Graph is a 340×138 body (content box 338×136)
  with radius 30; hover is 310-ish × content with radius 32. A 16 ms
  `DispatcherTimer` integrates a semi-implicit spring per dimension
  (`SpringWidth = 520`, `SpringHeight = 360` so height lags, `SpringRadius =
  520`; ζ = 0.62 expanding with ~8 % overshoot, ζ = 0.92 shrinking flat and
  faster); reversal interrupts damp the velocity to 35 %. The saved position
  (`FloatingPositionX/Y`) is the **rest capsule's screen top-left** in device
  px (`_anchorX/_anchorY`); the envelope window is placed at
  `anchor − ((envW + 4 − restW) / 2) * scaling` in X and `anchor − 2 * scaling`
  in Y, clamped inside the work area as a whole envelope. Drag recomputes the
  anchor from the window position (`CaptureAnchorFromWindow`). `OnOpened` snaps
  and then re-measures once in a `DispatcherPriority.Loaded` post (font metrics
  can be incomplete at `Opened`, which used to leave the startup size wrong
  until the first hover); animation is only enabled after that post (`_ready`).
- **Region**: the window is clipped to the island's rounded shape by a Win32
  **window region** (`Services/WindowShape.ApplyRoundedRect(hwnd, left, top,
  width, height, radius)`, device pixels with a 1 px slack): Avalonia 11 does no
  per-pixel hit testing on Win32, so without the region the transparent corners
  would swallow clicks meant for the window underneath. `ApplyShape()` places
  the region at the island's offset inside the envelope from the animator's
  live size/radius. When the spring starts, `WindowShape.ClearRegion` clears the
  region (whole envelope window takes hits and draws) so spring overshoot is
  never clipped; the exact region is restored when the spring settles, on snap
  targets, on envelope/language changes and on `ScalingChanged`. If shaping
  cannot be applied the chip is simply a rectangle — never broken.
  `TransparencyBackgroundFallback` is the body colour so a platform without
  per-pixel alpha degrades to an opaque card instead of a white square.
- **Foreground**: the Window sets `Foreground = OnIsland`; the styles carry
  explicit light colours (island text tiers `.93 / .65 / .45`, arrows
  `DownAccent #5AD98C` / `UpAccent #F0A85E`). The body is a fixed dark fill, so
  the text must not follow the OS theme — dark-on-dark would vanish.
- **Hover breakdown** (Numbers mode): `Chip.PointerEntered` shows the
  `HoverPanel` (one line per enabled server with compact rates plus the gesture
  hint, built in code from `AppServices.UpdateFloatingRates` →
  `ShowServers(ChipServerLine)`; `StackPanel.islandHover` fades Opacity 0→1 over
  160 ms) and re-targets the spring. `PointerExited` does **not** collapse
  directly: it starts a 150 ms `_collapseTimer` (unless pressing/dragging), and
  the tick checks `IsCursorOverChip()` — the OS cursor (`DesktopLayer.
  CursorPosition`) against the chip's current screen rect, falling back to
  `Chip.IsPointerOver` off Windows. Avalonia's pointer-over state goes stale
  while the window is resized/repositioned under a stationary cursor during the
  morph, so trusting it (or raw exit events / child exits) makes the chip
  flicker open and closed. `PointerEntered` stops the grace timer. Graph mode
  never expands. There is no tooltip — the hint line replaces it.

- `SyncFloatingWindow()` (called from the constructor and every
  `Settings.Changed`) shows/hides it to match `Settings.ShowFloatingSpeeds`,
  applies `Settings.FloatingDisplay`, and starts/stops the 1 s graph ticker.
- `UpdateTray()` refreshes the numeric rates on every poll. The ticker is only
  needed for graph mode, because `StatusesChanged` is suppressed when the rates
  are unchanged — without sampling the line would stop rolling.
- Display modes (`FloatingDisplayMode`): `Numbers` — two rate rows (`value`
  mono 21 + small `unit`, `ByteRateFormatter.Rate` split by
  `Services/RateParts.Split`) with `—` when `Aggregate.OnlineServers == 0`;
  `Graph` — `SpeedGraph`, a custom control that draws two overlaid smooth
  series (download `#5AD98C` solid with a gradient area fill, upload `#F0A85E`
  dashed) over the last 60 one-second samples. The plot sits between two
  height-relative bands (23 % top = readout row, 20 % bottom = `60s ago` /
  `now`) so the trace never draws through a label, which also holds for the
  34 px tall desktop widget. Each series is a cubic Hermite curve through the
  samples with its control points clamped inside the segment's own y range:
  C1 smooth with no overshoot, so there are no needle tips and no ripples. The
  plotted trace is a heartbeat-monitor style transform of the raw samples:
  asymmetric EMA on push (rise 0.34 / fall 0.13) so a burst rises promptly and
  tapers like a pulse, then two `[1 2 1]` averages over the stored samples so a
  one-second needle does not become a spike in the line. The scale follows the
  highest *filtered* sample — taken at once when it rises, relaxed 8 %/sample
  when it falls, ×1.08 headroom — so a smoothed wave still fills the plot and
  the vertical scale never snaps; the readouts still show the exact rates. The
  filtered trace and the scale are recomputed once per sample, not per repaint,
  so a resize or a morph frame cannot move the curve. The current rates sit in
  the top corners as plain text over a top readability gradient (no
  `OutlinedText`, no opaque plates), and `60s ago` / `now` labels sit along the
  bottom. No assets, no chart library.
- Gesture: a drag (crossing the 4 px threshold) calls `BeginMoveDrag` and
  saves the position; **a single click does nothing** — the chip no longer
  opens the panel. **A double left-click** (two clicks in the same spot within
  400 ms and 6 px) opens the web console of the first enabled server in the
  default browser, through `AppServices.OpenFirstServerWebConsole()`. The
  context menu lists every server; the double-click keeps the shortcut to the
  first one. The double click is detected by hand
  (timestamp + distance), **not** by the platform's double-click message: the
  chip captures the pointer while it is pressed, so the native message cannot
  be relied on. A drag resets the click pair. The chip `Border` sets a
  non-null `Background` (the `islandChip` fill) as its hit-test surface — a
  `Border`/`Grid` with a null background does not receive pointer events in
  its empty areas, so without it only the digits would be draggable.
- Cursor: the **system hand cursor** (`new Cursor(StandardCursorType.Hand)`).
  The app draws no cursor of its own — `Services/CursorFactory.cs` and the
  hand-drawn open hand were removed on purpose (the user asked for the system
  cursor). Do not reintroduce a drawn cursor asset.
- Right-click opens a paper-styled `ContextMenu` on the chip with one
  **top-level entry per enabled server** — the server's display name, opening
  that server's own `ServerConfig.WebUiUri()` through `Services/UrlLauncher` —
  then a divider (only when a server entry exists), **Preferences…**
  (`AppServices.ShowPreferences()`), **hide the floating speed window**
  (`Settings.SetShowFloatingSpeeds(false)` — persisted, so the chip stays
  hidden across restarts; the tray toggle brings it back), a divider and
  **quit** (`Quit()`).
  There is no *Open web UI* parent item: the entries are flat, built in
  code-behind by `Services/WebConsoleMenu.Build()` because they follow the
  configuration and the language. Do not nest them under a parent — `Click`
  bubbles, so a parent with its own handler would fire on every child click
  (`frontend/component-guidelines.md`). A right-click never reaches the click
  path — only the left button sets `_pressed`.
- `Place()` restores `FloatingPositionX/Y` when the point still lands on a
  screen's work area, otherwise docks to the primary work area's bottom-right
  (±12 px gap), then clamps. The position is written back once per drag.
- Enabling/disabling never closes the window — it is hidden, so the rates and
  the saved position survive a toggle. The ticker is stopped while hidden.

## Desktop widget

`DesktopWidgetWindow` is the optional readout that lives on the **desktop** —
the Windows desktop layer, not the app's z-order. It is the second surface next
to the chip (both may be on screen at the same time); the chip's behaviour is
untouched by it.

- **Content**: the aggregate `↓`/`↑` rates, the same `SpeedGraph` control, and
  a status line — one **dot plus one number** (`L10n.WidgetStatus`: `Not
  configured` / `%lld active` / `%lld/%lld online`, one templated key and never
  glued fragments). The dot colour is a decision made in code-behind
  (`#73FFFFFF` neutral, `#5AD98C` online, `#FF6B61` danger) set on the
  `StatusDot` `Ellipse`, so the style carries only the look. The server count is **enabled servers only**
  (`Settings.Servers.Count(s => IsEnabled)`): a disabled server is never
  contacted, so counting it would pin the line to `M/N online` forever.
  Aggregate only: the widget does not need the torrent list, so
  `MonitorStore.ListDemand` stays driven by the panel alone.
- **The header is hover-only.** Row 0 holds the product name and the lock
  control, keeps its **height at all times** (the window is 304 × 152 and the
  placement math assumes it), and only its `Opacity` moves: a `DoubleTransition`
  (160 ms, `CubicEaseOut`) fades it in on `Card.PointerEntered` and out 250 ms
  after `Card.PointerExited`. A `Transition` animates from the *current* value,
  so re-entering mid-fade reverses instead of snapping — do not "improve" this
  into per-direction `Transitions` swapping.
  - The hidden header sets `IsHitTestVisible = false`. `OnPointerPressed`
    deliberately ignores presses on the lock button, so an invisible-but-live
    button would swallow drags in the top-right corner; hidden, the press falls
    through to `Card` and drags.
  - `PointerExited` does **not** fire when the pointer moves onto a child
    (`IsPointerOver` stays true for ancestors), so moving between the digits,
    the graph and the lock never starts the exit timer.
  - `OnOpened` resets the header without animating (local `Transitions` cleared,
    then `ClearValue(Animatable.TransitionsProperty)`), so a re-shown card never
    opens with a visible header. `Avalonia.Animation` is what supplies
    `Animatable`.
- **Surface:** the same opaque black island material as the chip
  (`Border.islandCard`, radius 30, 1 px `IslandLine` hairline) at 300 × 148
  logical px inside a 2 px margin. No translucent mask, no per-glyph outline,
  no shadow. The window remains per-pixel alpha
  (`TransparencyLevelHint="Transparent"`); the content Grid keeps a transparent
  hit-test surface so blank areas still drag.
- **Desktop layer** (`Services/DesktopLayer.cs`): the card is **pinned in the
  z-order directly above the desktop** — `SetWindowPos(hwnd, host, …)` with
  the shell's `Progman` (or the `WorkerW` that owns the icons) as the window to
  sit above. It is therefore behind every application window.
  **Do not re-parent the card into the desktop host** (`SetParent` to
  `Progman`/`WorkerW`): Avalonia renders a transparent window without a
  redirection bitmap (DirectComposition) or with DWM blur-behind, and neither
  survives being made a child of the shell's desktop — the card would simply
  not be drawn. Pinning the z-order needs no re-parenting, so the per-pixel
  transparency keeps working.
- **`WS_EX_NOACTIVATE`** is added to the card: clicking it never activates it
  and never raises it above the app the user is in.
- **Win+D** minimizes every top-level window, so the card restores itself when
  `WindowState` flips to `Minimized` (it belongs to the desktop, not to the
  taskbar).
- **The pin is re-asserted** on every sample (`EnsureDesktopPin`): cheap, and
  it puts the card back after a shell restart, a show or a new window. When
  the desktop window cannot be found, the card keeps its normal z-order and
  the log says why — the widget is never lost.
- **Drag**: the card is an ordinary top-level window again, so the drag is the
  chip's: `BeginMoveDrag` past a 4 px threshold. The position is stored in
  physical screen pixels and clamped to the work area.
- **Lock**: the header control (hover-only, see above) and the *Lock position*
  menu item toggle `Settings.DesktopWidgetLocked`. It freezes the **position
  only** — the rates, the graph, the double-click and the menu keep working, so
  hiding the header never hides the capability. The lock is checked before the
  drag starts, so a locked card cannot be moved.
- **Gestures**: double-click (hand-rolled, like the chip) opens the first
  enabled server's web console; right-click opens a paper-styled menu built in
  code with one flat entry per enabled server, divider (if any server entry),
  Preferences…, lock or unlock, hide, divider, quit.
- The 1 s sample ticker is **shared** with the chip (`SyncTicker`): it runs
  while the chip is in graph mode **or** the widget is visible, and each sink
  decides whether it needs a sample.
- `Topmost="False"`, `ShowActivated="False"`, `ShowInTaskbar="False"`,
  `SystemDecorations="None"`, the translucent mask `Background` and a fixed size.
- **DPI**: because the card is a normal top-level window (see *Desktop layer*
  above), it takes its own monitor's scale instead of the desktop host's. Do
  not reintroduce `SetParent` to "fix" placement — that trades this for a card
  that is not drawn at all. Position restore is per work area: a saved position
  that no longer lands on any screen falls back to the bottom-right dock.

## Tray presentation

`AppServices.UpdateTray` maps `Monitor.MenuBarState` → `TrayIconFactory` icon and
sets `ToolTipText` (`PT Monitor — N servers · M online`, plus speeds when the
toggle is on and something is online). The menu is rebuilt on any settings
change so its headers follow the language.

**Assign `TrayIcon.Icon` only when the state changes.**
`TrayIconFactory` caches one `WindowIcon` per state, and `UpdateTray` skips
the assignment while the state is unchanged. Reassigning the icon on every
status change builds a new bitmap plus a new native icon per poll; at the
default 2 s interval that exhausted the native icon path after a few hours and
crashed the process with an unhandled `Win32Exception`
(`AppServices.UpdateTray`, event log 1026) — see
`.trellis/tasks/11-01-tray-icon-crash`. The assignment is also wrapped in a
scoped `catch`: a cosmetic icon failure must never take the agent down.

Do not create a `WindowIcon` (or call `Render`) outside the factory. `Render` is
public for tests/artwork but the tray must use the cached accessors.

### The artwork

The tray icon is **one flat mark** — a bold down arrow over a short bar, in
the spirit of the exe icon's sub-32 px variant but drawn separately — knocked
out of a bright rounded tile. No frame, no outline, no second arrow and no
progress meter: the floating chip already shows the live rates, so the tray
icon is an identity mark, not a display.

The glyph is drawn at its nominal fractions and then scaled about the icon
centre (`GlyphScale` = 1.25), so the whole mark fills the tile. Without a
frame there is nothing to frame it, and the unscaled glyph would sit small in
the middle of the 16 px slot the taskbar asks for.

**The artwork is the same in the light and the dark theme.** The palette is
fixed and does not follow the taskbar: a white tile (`#FFFFFF`, one pixel
inside the edge, radius 22 % of the side) with the arrow knocked out of it in
the dark ink (`#1F1F1F`), and the error arrow in the dark red (`#C42B1C`).

| State | Tile | Arrow |
|---|---|---|
| idle | `#FFFFFF` @ 55 % | `#1F1F1F` @ 55 % |
| active | `#FFFFFF` @ 100 % | `#1F1F1F` @ 100 % |
| error | `#FFFFFF` @ 100 % | `#C42B1C` @ 100 % |

Idle is the same artwork at a lower opacity, so one geometry covers all three
states. Tray icons are always drawn, never loaded from files. (The one
committed binary asset is the exe icon `app.ico` — a different concern, see
[component guidelines](./component-guidelines.md).)

Do not add a per-theme variant of the tray artwork back: the icon no longer
carries a theme dimension, so `TrayIconFactory` has no theme parameter, the
cache is keyed by state alone, and `UpdateTray` assigns on a state change
only.

### Theme

The app requests the default theme variant, so the **windows** follow the OS
light/dark setting. The **tray icon does not**: its palette is fixed (see
[the artwork](#the-artwork)), so there is nothing to redraw on an OS theme
switch and no `ActualThemeVariantChanged` hook any more. If a theme-dependent
tray icon comes back, the hook has to come back with it — Avalonia's Win32
backend reports an OS theme switch as `WM_SETTINGCHANGE`/"ImmersiveColorSet".
There is no timer and no registry polling.

### Packaging

`TrayIconFactory` renders the glyph at 16/20/24/32/48 px and packs the results
into a real `.ico` container in memory (`Services/IcoEncoder.cs`, 32-bit BGRA
entries with straight alpha), then hands it to `WindowIcon` as a stream.

Do **not** hand Avalonia a `RenderTargetBitmap` instead. `WindowIcon(Bitmap)`
goes through `CreateIconIndirect` with `fIcon = FALSE` on Win32: the alpha
channel is thrown away and only a 1-bit AND mask survives, so the glyph gets
hard edges and Windows downscales one bitmap to the taskbar size. A real
`.ico` keeps the alpha, and Avalonia picks the entry whose size matches the
taskbar (`LoadSmallIcon` asks for 16 × the taskbar scale). The shell still
receives a single-resolution `HICON` and scales it when the taskbar DPI is not
an exact match.

### Tray vs exe icon

The tray glyph and the exe icon are **different drawings**: the exe icon
(`scripts/make-app-icon.py`, `app.ico`) keeps the coloured tile with the accent
glyph, the tray uses a white tile with the arrow knocked out of it. They no
longer share constants — do not assume a change to one has to be repeated in
the other.

---

## Anti-patterns

- `ShutdownMode.OnLastWindowClose` or a real `MainWindow`.
- `Dispose`/shutdown work inside a `Closed` handler.
- Opening a second panel instance, or re-creating Preferences per open.
- A timer that is not stopped on close, or `Task.Delay` in the UI thread.
- Blocking `.Result`/`.Wait()` in a click handler.
- Adding an icon file instead of drawing it.
- Drawing a cursor of your own — the system cursor is used.
- Handing the tray a `RenderTargetBitmap` instead of a `.ico` stream (that
  path drops the alpha channel).
