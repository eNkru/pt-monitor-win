# Design — Shima-inspired UI redesign (paper + island)

## Visual system

Two fixed materials, defined once in `App.axaml` (`Application.Resources` brushes +
style classes). No new files for tokens; the single style file grows the semantic
brushes and the self-drawn control templates.

### Paper (management surfaces)

| Token | Value | Use |
|---|---|---|
| PaperBg | `#F6F4EC` | window background |
| PaperCard | `#FAF9F5` | cards, row cards, inputs |
| PaperSoft | `#EFECE2` | rail, tracks, pills, hover fill |
| PaperInset | `#F3F0E6` | inset detail cells |
| PaperLine | `#DFDCD0` | 1px borders |
| PaperLineSoft | `#EAE7DC` | inner dividers |
| Ink | `#141413` | primary text, primary button |
| Ink2 | `#3E3D39` | body |
| InkSecondary | `#5E5D59` | hints, secondary |
| InkMuted | `#8B8981` | micro labels |
| InkFaint | `#B8B4A6` | placeholders |
| Ok / Warn / Danger | `#1F9D4D` / `#B86B09` / `#C4362F` | status, errors |
| Sunset | `#F7AB56 → #F05B78 → #479B92` | brand bar only (mark, active nav) |

### Island (glanceable surfaces)

| Token | Value | Use |
|---|---|---|
| IslandBg | `#0A0A0B` | chip and widget body |
| IslandLine | `rgba(255,255,255,.10)` | 1px hairline |
| OnIsland | `rgba(255,255,255,.93)` | values |
| OnIsland2 | `rgba(255,255,255,.65)` | units, secondary |
| OnIsland3 | `rgba(255,255,255,.45)` | hints, axis labels |
| DownAccent / UpAccent | `#5AD98C` / `#F0A85E` | arrows + graph series |

Fonts: `--serif` Georgia/"Songti SC"/"Microsoft YaHei UI" for product and page titles;
UI sans Inter/"Segoe UI"/"Microsoft YaHei UI"; mono "Cascadia Mono"/Consolas/"Microsoft
YaHei UI" for rates, percents and micro-labels.

## Control templates (App.axaml)

- `CheckBox.switch`: ContentPresenter (hidden/empty in rows) + 40×22 track + 16 px knob.
  Checked track = Ink, knob = PaperCard, knob shifts right with a 140 ms transition
  (slight ease; off returns faster). Focus-visible draws ink ring on the track.
  Rows supply the visible label; `AutomationProperties.Name` set in code for a11y.
- `RadioButton.segment`: pill border, checked = white pill + soft shadow, unchecked
  transparent; inside a `Border.segTrack` (PaperSoft pill, 3 px padding).
- `Button.pill` (+ `.primary`, `.ghost`, `.danger`, `.sm`): custom template with a
  named Border for hover/pressed/focus states; radius 999; height 36 (30 sm).
- `TextBox`, `ComboBox`, `NumericUpDown`: radius 11, PaperCard fill, PaperLine border,
  Ink text, min height 36.
- `ScrollBar`: thin thumb, no arrows.
- Cards: `Border.paperCard` (PaperCard, PaperLine 1px, radius 16), `Border.paperInset`.
- Durations: 120–160 ms transitions on hover/press/checked; no layout thrash.

Old classes (`card`, `floatingChip`, `floatingScreen`, `floatingChipShadow`, `graphReadout`,
`OutlinedText` styles, `desktopWidgetSurface`, `desktopRateBand`, `desktopStatus`, `widget*`,
`footerRow`, `segment`, `prefSegment`, `statLabel`, `prefHint`, `prefSection` etc.) are
replaced by the new semantic classes; `Views/OutlinedText.cs` is deleted (no remaining use).

## Floating speed chip (`FloatingSpeedWindow`)

- Window: transparent, `SizeToContent`, 2 px margin hosting the island Border (kept for the
  Win32 region's aliased edge). No shadow Border, no bezel, no inner screen, no dots.
- Geometry from code-behind (`ApplyModeAndShape`): Numbers width 300, Graph width 340;
  height is content-driven (numbers 80; graph 138; hover adds the expand panel ~78).
  Corner radius: Numbers rest = height/2 (pill); Graph and hover = 30–32.
- Region: `ApplyShape` reads the island's current `Bounds` (logical) × `RenderScaling`
  and calls `WindowShape.ApplyRoundedRect`; re-applied on chip `SizeChanged` and
  `ScalingChanged` — hover expand and mode switch both update the click-through outline.
- Numbers view: StackPanel of two rate rows; row = coloured arrow (15 px) + value (mono 21
  SemiBold) + unit (11.5 px OnIsland2). Values come from `ByteRateFormatter.Rate`, split
  into value/unit in the App layer (`RateParts` helper) so the unit can be styled smaller.
- Graph view: `SpeedGraph` fills the island; top gradient scrim (black → transparent) is a
  Border overlay; readouts are plain TextBlocks (mono 12) at top-left / top-right.
  Bottom row: "60 秒前" / "现在" micro labels (OnIsland3).
- Hover expand: `Chip.PointerEntered` sets `_hovered`, shows `HoverPanel`, updates width /
  radius and re-shapes. Panel content:
  - one line per enabled server (`AppServices` pushes `(name, online, down, up)` on every
    rates update): name left, `↓ x ↑ y` mono right or "Offline" muted;
  - separator; hint line `L10n.S("Drag to move · Right-click for options · Double-click for web UI")`.
  `PointerExited` collapses (unless a drag is in progress). Tooltip removed (hint replaces it;
  automation name kept on the chip).
- Mode switch (`SetDisplayMode`) updates visibility + geometry; existing sample ticker
  and menu wiring unchanged.
- Right-click menu keeps the native `ContextMenu` (Avalonia renders it with the OS theme);
  it is acceptable for this iteration to keep the native popup surface. (The mockup's paper
  menu stays an aspiration — noted as a deviation.)

## Desktop widget (`DesktopWidgetWindow`)

- Fixed 300×148; island Border radius 30, margin 2 around (window 304×152). Colors/token
  classes replace the translucent card and `OutlinedText`.
- Content: hover header row (mark + serif "PT Monitor" + lock pill button), rate row (two
  island rate stacks side by side, 20 px mono), sparkline (44 px), footer status pill
  (`dot + L10n.WidgetStatus`) with alpha-white pill background.
- Header fade timers/behavior kept. Dot brushes: online `#5AD98C`, danger `#FF6B61`,
  neutral white .45. `SpeedGraph` colors updated to island accents.
- `CardWidth/CardHeight` constants updated; placement math unchanged.
- `OutlinedText` reference removed.

## Main panel (`MainPanelWindow`)

- Window 420 wide (`Width=420`), transparent; root `Border.paperWindow` (~392 wide,
  margin 14 for shadow, radius 22, PaperBg, 1px PaperLine, shadow).
- Layout per proposal: header (mark + serif name + sub + freshness pill), "Overview"
  micro label, overview `paperCard` (two hero rate stacks + two inset mini tiles), sliding
  segmented filter, section headers, torrent cards, failure card, overflow line,
  footer with primary Refresh pill + Preferences pill + danger Quit button.
- `StackPanel.torrentCard` focusable (`Focusable="True"`) with `KeyDown` handler for
  Enter/Space expansion; code-behind adds `:focus` visual via style `StackPanel.torrentCard:focus`
  (ink border). Existing pointer handler retained.
- Code-behind localization uses new named elements (`RefreshLabel`, `PreferencesLabel`,
  `QuitLabel`); all existing view-model bindings retained. `PanelViewModel` untouched
  except StateBrush colors may be aligned to the paper palette (optional; keep existing
  semantics: green/blue/red/neutral).

## Preferences (`PreferencesWindow`)

- Borderless paper window: `SystemDecorations=None`, transparent background, root
  `Border.paperWindow` margin 16, radius 22, `Width=820 Height=640`, `MinWidth=720
  MinHeight=560`. Title bar area: brand + drag (`BeginMoveDrag`), min / close pills.
  Bottom-right resize grip calls `BeginResizeDrag(WindowEdge.SouthEast, e)`. Esc closes.
- Left rail (PaperSoft, ~208 px): mark + serif "PT Monitor" + "Preferences"; nav buttons
  `General / Displays / Servers / About` (active = PaperCard pill with sunset bar);
  footer "Reset page" pill (hidden on Servers/About) + "● Changes apply live".
- Right content: eyebrow (`01 · GENERAL` etc.) + serif page title + subtitle + divider;
  four page panels toggled by visibility:
  - General: Language segmented (Follow System / English / 简体中文), Poll interval
    NumericUpDown, tray tooltip switch.
  - Displays: live preview stage (dark wallpaper gradient, mini chip + mini widget, "live
    preview" tag; values from `Monitor.Aggregate`), Floating chip card (show switch, mode
    segmented Numbers/Graph), Desktop widget card (show switch), Panel card (list mode
    segmented).
  - Servers: secrets warning banner, server card list (enable switch, name, endpoint,
    edit/delete round buttons), empty help, Add Server primary pill.
  - About: version (assembly informational version / 1.0.0), privacy line, repo button.
- State handling stays code-behind: `_loadingUi` guard, `Reload()` fills all controls from
  `SettingsStore`; `ApplyLocalization()` assigns every localized label; language change
  re-applies localization live. Reset page restores that page's defaults through the same
  setters (General: System language, 2 s, tooltip off; Displays: floating off, widget off,
  Numbers, list mode All).
- New elements replace the old `LanguagePicker` ComboBox with three segment RadioButtons.

## Server editor (`ServerEditorWindow`)

- Borderless paper modal (468 wide, SizeToContent height, margin 14), same title-bar drag
  pattern and close pill; Esc closes (same as Cancel).
- Type becomes a two-segment RadioButton pair; existing fields/names kept; switches for
  HTTPS / self-signed / enabled with hints; notice + message blocks styled (amber notice,
  ok/danger message); footer Test (ghost pill), inline result, Cancel (ghost) + Save
  (primary) right-aligned.
- No logic changes to validation/test/save.

## Localization additions (both tables)

`Preferences`, `About`, `General/Displays/Servers subtitle lines`, `Changes apply live`,
`Reset page`, switch/row hints listed in prd R6/R7, `Download`, `Upload`, `Overview`,
`Offline`, `Version`, privacy/about lines, `Project repository`, `Floating chip`,
`Desktop widget`, `Live preview`, `Edit`, `Delete` (exists), `Test Connection` (exists),
`Connected` (exists), `Not connected yet` etc. Any new XAML text gets `x:Name` +
`ApplyLocalization()`.

## Risks and mitigations

- **Custom templates break behavior**: keep CheckBox/RadioButton/Button control types so
  keyboard/automation/Click semantics survive; verify with build + launching the app.
- **Borderless window** loses system resize/close: implement drag, resize grip, Esc, close
  and document the manual checks. If resizing via grip proves unreliable, keep default
  size and fall back to `CanResize=False` with the same look.
- **Per-pixel transparent settings window** cost is negligible (settings is not always on).
- **Win32 region on hover-expand**: update region on chip SizeChanged; if region fails the
  chip degrades to a rectangle (as before).
- **Long zh/en strings**: rows wrap hints; segment labels sized to fit 720 px min width.
- **Scope**: no Core changes, no settings schema changes, no tray icon changes.

## Rollback

One revert commit per phase (tokens/controls, island surfaces, panel, settings/editor,
docs). No data migrations.
