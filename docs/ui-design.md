# PT Monitor UI design system — paper + island

The visual system implemented in `src/PTMonitor.App` since the Shima-inspired
redesign. Use this document as the reference when adding a new window, control
or tweak; the visual mockups that started it live in
[`docs/ui-design-proposal.html`](./ui-design-proposal.html) (self-contained
HTML, open in a browser).

## Two materials, one product

The app deliberately does **not** follow the OS light/dark theme. There are two
fixed materials, each with one job:

| Material | Role | Where |
|---|---|---|
| **Paper** (warm cream) | "Manage": reading and configuration | main panel, Preferences, server editor, context menus |
| **Island** (pure black capsule) | "Glance": always-on readouts | floating speed chip, desktop widget |

`App.axaml` sets `RequestedThemeVariant="Light"` so native popups render light,
and defines every token once in `Application.Resources`. **Do not add colour
literals in views** — add/use a token.

### Paper tokens

| Token | Value | Use |
|---|---|---|
| `PaperBg` | `#F6F4EC` | window background |
| `PaperCard` | `#FAF9F5` | cards, row cards, inputs, menu card |
| `PaperSoft` | `#EFECE2` | rail, tracks, pills, hover fill |
| `PaperInset` | `#F3F0E6` | inset detail cells |
| `PaperLine` | `#DFDCD0` | 1 px borders, menu dividers |
| `PaperLineSoft` | `#EAE7DC` | inner dividers |
| `Ink` | `#141413` | primary text, primary button |
| `Ink2` | `#3E3D39` | body |
| `InkSecondary` | `#5E5D59` | hints, secondary |
| `InkMuted` | `#8B8981` | micro labels, placeholders on paper |
| `InkFaint` | `#B8B4A6` | input placeholders |
| `Ok` / `Warn` / `Danger` | `#1F9D4D` / `#B86B09` / `#C4362F` | status, warnings, errors |
| `SunsetBrush` | `#F7AB56 → #F05B78 → #479B92` | brand mark bar and active nav bar only |

### Island tokens

| Token | Value | Use |
|---|---|---|
| `IslandBg` | `#0A0A0B` | chip and widget body |
| `IslandLine` | `#1AFFFFFF` | 1 px hairline edge |
| `OnIsland` / `OnIsland2` / `OnIsland3` | white α `.93` / `.65` / `.45` | value / unit / hint text tiers |
| `IslandPill` | `#14FFFFFF` | status pill background |
| `DownAccent` / `UpAccent` | `#5AD98C` / `#F0A85E` | download and upload arrows, graph series |
| `IslandDanger` | `#FF6B61` | offline status dot |

## Typography

| Family | Resource | Use |
|---|---|---|
| Georgia / Songti SC | `SerifFont` | product and page titles (`TextBlock.serifTitle`) |
| Inter / Segoe UI | `UiFont` | labels, body, buttons, hints |
| Cascadia Mono / Consolas | `MonoFont` | rates, percentages, micro labels (`TextBlock.microLabel`, `.rateMono`) |

Sizes: page title 30, product name 19–21, card label 13.5, body 12–13, hints
12, micro labels 10–10.5 mono with letter-spacing, island rate value 18,
island arrow 13, island unit 10.5. Never use opacity-only text hierarchy on
paper; use solid ink tokens. Minimum readable content size 11 px (9.5–10 px
only for mono micro labels).

## Shape and controls

One shape family: capsules. Window radius 20–22, card radius 16, inner inset
11–12, pills fully rounded (`999`).

Self-drawn templates in `App.axaml` (they keep the original Avalonia control
types so keyboard, click and automation semantics survive):

- **Switch** — `CheckBox.switch`: 40×22 pill track, 16 px knob sliding with a
  140 ms margin transition (white `PaperCard` knob). On = `Ink` track; hover
  darkens the off track; focus-visible draws an ink ring around the switch;
  off state does not bounce. Labels are separate `TextBlock`s in the row; set
  `AutomationProperties.Name` in code.
- **Segmented control** — `RadioButton.segment` inside `Border.segTrack`: soft
  track `#E7E4D8`, checked cell is a white pill with a 1 px shadow. (Selected
  state is a painted white pill, not an animated sliding indicator.)
- **Pill buttons** — `Button.pill` + modifiers `primary` (ink fill, paper
  text), `ghost` (transparent, hover `PaperSoft`), `danger` (danger text),
  `sm` (30 high / 12 px). Custom template with `Border#pillBg` for hover/
  pressed/focus-visible states.
- **Icon button** — `Button.iconButton` (28 px circle; modifiers `danger`),
  used for row `↗`, server edit/delete, window min/close.
- **Rail nav item** — `Button.navItem` (+ `.active`): 42 px pill row, active =
  `PaperCard` + inset hairline + `SunsetBrush` 3 px bar at the left.
- **Paper inputs** — `TextBox`, `ComboBox`, `NumericUpDown`: radius 11,
  `PaperCard` fill, `PaperLine` border, min-height 36; focus sets an ink border
  on `TextBox`'s `PART_BorderElement`.
- **Cards / surfaces** — `Border.paperWindow` (radius 22, line border, soft
  shadow), `Border.paperCard`, `Border.paperInset`, `Border.amberNotice`,
  `Border.statusPill`, `Border.brandMark` + `Border.brandBar`.
- **Torrent cards** — `Border.torrentCard` (+ `.expanded`), `Border.failureCard`,
  `ProgressBar.torrentBar` (4 px capsule, foreground bound to the row's state
  brush: download `#1F9D4D`, seeding `#2B7FBF`, stalled `#B86B09`, error
  `#C4362F`, neutral `#8B8981`).
- **Island** — `Border.islandChip`, `Border.islandCard`, `TextBlock.islandValue`
  / `islandUnit` / `islandArrow` (`dl`/`ul`) / `islandLabel` / `islandHint` /
  `islandName` / `islandServerRate`, `Border.islandPill`,
  `Button.islandGhostButton`, `StackPanel.islandHover` (160 ms opacity fade).
- **Context menus** — `ContextMenu`, `MenuItem`, `MenuItem.menuSeparator`:
  paper card (radius 16, 6 px padding, shadow), item rows radius 10 with
  `PaperSoft` hover pill, dividers are disabled inert `MenuItem`s.

## Surfaces

### Floating speed chip (`FloatingSpeedWindow`)

Always-on-top black capsule, 100 % opaque body, transparent corners.

- **Fixed envelope window.** The OS window is a constant transparent rect sized
  for the largest state (`max(rest, hover, graph)` + 2 px margin). The island
  `Border` is horizontally centred and top-anchored inside it; only its
  `Width`/`Height`/`CornerRadius` animate. The window never moves or resizes
  during the spring — that is what keeps the morph smooth.
- **Numbers mode (rest).** Two rate rows: coloured arrow + mono value 18 px +
  unit 10.5 px, row padding 24/14, spacing 3. Full pill (radius = height/2).
  Width is measured with the **widest rate form** (`1023` + `B/s`) swapped in,
  so live speed updates never change the width. Offline shows `—`.
- **Numbers mode (hover).** Capsule springs open (width leads, height lags,
  ζ 0.62 → ~8 % overshoot, ~54 fps measured; horizontal centre fixed, top
  fixed) to show one line per enabled server (compact rates `1.2M` / `340K`,
  or `Offline`) and the gesture hint
  `Drag to move · Right-click menu · Double-click web UI`. Hover width/height
  are cached from measurement (clamped ≤ 360) so ticking rates never resize the
  card. Collapse leaves only after a 150 ms grace verified against the OS
  cursor position (`DesktopLayer.CursorPosition`) — Avalonia's pointer-over
  state goes stale while content moves under a stationary cursor.
- **Graph mode.** Fixed 340×138 body, radius 30. `SpeedGraph`: download green
  `#5AD98C` solid smooth curve + vertical gradient area fill (`0x45 → 0x00`),
  upload orange `#F0A85E` dashed (5/4) smooth curve. The plot is inset by bands
  measured as a share of the control height (23 % top for the readouts, 20 %
  bottom for the time labels), so the trace never draws through either label
  and the same rule holds for the 34 px tall desktop widget. The trace is a
  heartbeat-monitor transform: asymmetric EMA on each sample (rise 0.34 / fall
  0.13), then two passes of a `[1 2 1]` average when a sample arrives, so
  one-second needles are gone. The curve is a cubic Hermite with the tangent
  from the neighbouring samples and both control points clamped inside the
  segment's own value range — C1 smooth with no overshoot, so no needle tips,
  no ripples and nothing drawn outside the capsule. The scale follows the
  highest **filtered** sample (taken at once when higher, relaxed 8 %/sample
  when falling, ×1.08 headroom) instead of a separately decaying peak, so a
  smoothed wave still fills the plot. Readouts (mono 12) sit in the top corners
  over a `#CC0A0A0B → transparent` fade; `60s ago` / `now` micro labels at the
  bottom. No axes, no legend.
- **Win32 region.** `WindowShape.ApplyRoundedRect(hwnd, left, top, width,
  height, radius)` clips the window to the island shape when settled so the
  transparent corners are click-through; the region is **cleared while the
  spring runs** (overshoot never clipped) and re-applied on settle / snap /
  DPI change. `WindowShape.ClearRegion(hwnd)` removes it.
- **Placement.** `FloatingPositionX/Y` store the rest capsule's screen
  top-left (device px). The envelope is placed around that anchor
  (`anchor − ((envW + 4 − restW) / 2)` in X, `anchor − 2` in Y) and clamped as
  a whole inside the work area; drag updates the anchor.
- **Startup.** `OnOpened` snaps, then re-measures once in a
  `DispatcherPriority.Loaded` post (font metrics can be incomplete at
  `Opened`) and snaps again; animation is enabled only after that.
- **Gestures.** Drag moves + saves position; single click does nothing;
  double-click opens the first enabled server's web UI; right-click opens the
  paper context menu: server entries — divider — `Preferences…`, `Hide floating
  speed window` — divider — `Quit PT Monitor`. There is no tooltip (the hover
  hint replaces it).

### Desktop widget (`DesktopWidgetWindow`)

Same island material as the chip, pinned above the desktop and below every
application window (`WS_EX_NOACTIVATE`, `Progman`/`WorkerW` z-order pin; do not
re-parent it).

- Fixed 300×148 island card (`Border.islandCard`, radius 30) in a 304×152
  window with a 2 px margin. No translucent mask, no glyph outlines, no shadow.
- Content: hover-only header (brand mark, serif "PT Monitor", lock button),
  rate row (two mono 19 px stacks), 42 px `SpeedGraph`, status pill (`dot +
  L10n.WidgetStatus`). Dot colours: neutral `#73FFFFFF`, online `#5AD98C`,
  offline `#FF6B61`.
- Header fades in on `PointerEntered` and out 250 ms after `PointerExited`
  (`DoubleTransition` 160 ms; `OnOpened` resets without animating); hidden
  header is `IsHitTestVisible=false`. Lock freezes position only. 1 s ticker is
  shared with the chip.
- Right-click menu mirrors the chip: server entries — divider —
  `Preferences…`, lock/unlock, hide — divider — quit.

### Main panel (`MainPanelWindow`)

Paper tray card, 420 px window (392 px card + 14 px shadow margin),
`SizeToContent="Height"`, transparent window.

- Header: brand mark (`PT` + sunset bar), serif "PT Monitor" 21, server count
  subtitle, freshness `statusPill` with green dot.
- Overview: micro label "Overview", `paperCard` with two hero rate stacks
  (arrow in `#1F9D4D`/`#C97B22`, mono value 21, unit 11) and two `paperInset`
  tiles (active torrents, free space).
- Filter: `segTrack` + four `segment` radio buttons; settings-backed list mode.
- Sections: server header (name, mono speeds, site pill), failure
  `failureCard`, note text, torrent `torrentCard`s (state dot, name with 2-line
  wrap, mono percent, `↗` icon button; 4 px progress bar; mono meta + site;
  expanded `paperInset` grid of detail cells), overflow `MoreText`.
- Rows are keyboard focusable (`Focusable="True"`, Enter/Space toggles
  expansion via `OnRowKeyDown`), hover/focus/expanded states in style.
- Footer: top hairline, primary smile pill `Refresh Now`, ghost `Preferences…`,
  danger-text `Quit PT Monitor`.
- Empty state: `No servers configured` + primary `Add Server…`.

### Preferences (`PreferencesWindow`)

Borderless paper settings centre: 852×672 window (820×640 card, min 752×592),
`SystemDecorations="None"`, transparent window, root `Border.paperWindow`
radius 22 + shadow.

- Chrome: title-bar drag (`OnTitleBarPressed` → `BeginMoveDrag`), round
  min/close `iconButton`s, bottom-right `ResizeGrip` (`BeginResizeDrag`
  SouthEast, cursor `BottomRightCorner`), `Esc` closes. No OK/Cancel — changes
  apply live.
- Left rail (`PaperSoft`, 208 px): brand mark + serif "PT Monitor" +
  "Preferences"; nav `navItem`s **General / Displays / Servers / About** with
  active sunset bar; footer **Reset page** pill (General and Displays only) and
  "● Changes apply live".
- Right pane: `ScrollViewer`, per page eyebrow (`01 · General`), serif title
  30, subtitle, hairline, then cards.
  - **General**: Language segmented (Follow System / English / 简体中文),
    poll interval `NumericUpDown` (label "Poll every N seconds"), tray tooltip
    switch.
  - **Displays**: live preview stage (dark gradient card with mini island chip
    + mini widget reflecting `Monitor.Aggregate` and dimmed at 35 % when that
    surface is off, "Live preview" micro tag); cards for Floating chip (show
    switch, mode segmented Numbers/Graph), Desktop widget (show switch), Panel
    (list mode segmented).
  - **Servers**: amber secrets warning banner, server list card (enable
    switch, name, mono endpoint, edit `✎` / delete `✕` icon buttons; bound tips
    for automation), empty help, primary `Add Server…`.
  - **About**: version row (assembly version), privacy note (`Read-only by
    design…`), `Open the project repository` pill (opens the GitHub repo).
- Reset page defaults: General → System language, 2 s poll, tray tooltip off;
  Displays → chip off, widget off, Numbers, list mode All.

### Server editor (`ServerEditorWindow`)

Same borderless paper shell, 500 px window (468 card), `SizeToContent="Height"`,
centred on owner.

- Title bar drag + close; header serif title ("Add Server"/"Edit Server") +
  subtitle.
- Connection card: Type segmented (`qBittorrent` / `Transmission`), Name, Host
  (watermark `nas.local or 192.168.1.2`), Port (120 wide), switch rows for Use
  HTTPS and Allow self-signed certificate with hints.
- Credentials card: User name, Password (`PasswordChar="•"`), Enabled switch
  row with hint.
- Amber notice card (normalization/security notices), footer: `Test Connection`
  pill, inline result text (green `#186A38` / danger `#C4362F`), `Cancel` ghost,
  `Save` primary. `Esc` cancels. Validation, test and DPAPI secret hand-off are
  unchanged.

## Motion

- Hover/press colour changes 120–160 ms; no layout shifts on hover.
- Switch knob 140 ms margin transition; on overshoots slightly, off flat.
- Chip morph: per-dimension spring (`SpringWidth 520`, `SpringHeight 360`,
  `SpringRadius 520`; ζ 0.62 expand with ~8 % overshoot, ζ 0.92 shrink flat and
  faster); reversal interrupts damp velocity to 35 %; 16 ms ticker; settle
  snap at 0.25 px / 1.5 px/s. Horizontal centre and top fixed.
- Hover panel fades opacity 0→1 over 160 ms.
- Context menu hover/press instant colour changes.

## Accessibility and localization

- All new strings live in `Services/L10n.cs` (English key + zh value), XAML
  text elements get `x:Name` and are assigned in `ApplyLocalization()`.
- Controls keep their Avalonia types; switches/icon buttons receive
  `AutomationProperties.Name` / tooltips from localized strings.
- Focus-visible rings: ink border on pill buttons / segments / inputs; cards use
  ink border on `:focus`.
- Keyboard: Tab order through rows and buttons; Enter/Space expands torrent
  rows; Esc closes Preferences/editor; arrow keys move within segmented groups
  (RadioButton default).
- No opacity-only hierarchy on paper surfaces; text minimums described above.
- Layouts are logical px; verified at 150 % scaling, not yet exhaustively at
  100 %/200 % or keyboard-only walks.

## Where things live

| Piece | File |
|---|---|
| Tokens + every shared style/template | `src/PTMonitor.App/App.axaml` |
| Chip layout | `src/PTMonitor.App/Views/FloatingSpeedWindow.axaml` |
| Chip geometry, spring, envelope, hover grace, menus | `src/PTMonitor.App/Views/FloatingSpeedWindow.axaml.cs` |
| Graph rendering (smooth, dashed, EMA, decaying peak) | `src/PTMonitor.App/Views/SpeedGraph.cs` |
| Widget | `src/PTMonitor.App/Views/DesktopWidgetWindow.axaml(.cs)` |
| Main panel | `src/PTMonitor.App/Views/MainPanelWindow.axaml(.cs)`, `ViewModels/PanelViewModel.cs` |
| Preferences | `src/PTMonitor.App/Views/PreferencesWindow.axaml(.cs)` |
| Server editor | `src/PTMonitor.App/Views/ServerEditorWindow.axaml(.cs)` |
| Win32 window region | `src/PTMonitor.App/Services/WindowShape.cs` |
| `rate value + unit` split helper | `src/PTMonitor.App/Services/RateParts.cs` |
| Shared server menu entries | `src/PTMonitor.App/Services/WebConsoleMenu.cs` |
| Strings | `src/PTMonitor.App/Services/L10n.cs` |

Frontend coding rules that go with this system live in
`.trellis/spec/frontend/component-guidelines.md` and
`.trellis/spec/frontend/lifecycle-and-tray.md`.

## Design history and deviations

- The original proposal and mockups: [`docs/ui-design-proposal.html`](./ui-design-proposal.html).
- Task records (PRD, design, implementation, verification):
  `.trellis/tasks/archive/2026-12/12-21-shima-ui-redesign/`,
  `12-21-refine-floating-chip/`, `12-21-fix-chip-hover/`,
  `12-21-chip-typography-graph/`, `12-21-paper-context-menu/`,
  `12-21-smooth-chip-morph/`.
- Known deviations from the proposal:
  - Segmented controls show a checked white pill per cell rather than an
    animated sliding indicator.
  - Context menus are Avalonia popups styled as paper cards (not a fully custom
    popup window); tray menu stays native (Windows `NativeMenuItem`).
  - Chip rest size is fixed to the widest rate form (`1023 B/s`) rather than
    shrinking per value, so speed updates never resize the window.
  - Desktop widget keeps its own visible size (300×148) rather than morphing;
    only the chip animates.
  - The chip's graph is a display-smoothed trace (EMA + `[1 2 1]` passes), so
    the plotted line intentionally trails the exact sample by a couple of
    seconds; the numeric readouts remain exact.
