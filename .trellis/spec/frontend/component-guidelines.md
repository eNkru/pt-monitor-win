# Component Guidelines

> XAML structure, compiled bindings, and the style-class system.

---

## Compiled bindings are mandatory

`PTMonitor.App.csproj` sets:

```xml
<AvaloniaUseCompiledBindingsByDefault>true</AvaloniaUseCompiledBindingsByDefault>
```

So every scope that contains a `{Binding}` needs a reachable `x:DataType`. In
practice: `MainPanelWindow` declares it on the `Window` root and on all three
`DataTemplate`s; `PreferencesWindow` and `ServerEditorWindow` omit it on the
root because they contain **no bindings** (they wire via `x:Name` + `Click`
handlers). A binding without a reachable `x:DataType` is a build error — do
not fall back to reflection bindings; add the type or move the wiring to
code-behind like the dialogs do.

Bindings used in this codebase: plain `{Binding X}`, negation `{Binding
!IsEmptyState}`, and `{Binding X, Converter={x:Static StringConverters.IsNotNullOrEmpty}}`
for visibility.

---

## Visual system: paper + island

The app has **two fixed materials**; do not follow the OS theme. `App.axaml`
sets `RequestedThemeVariant="Light"` so native popups (context menus, tooltips)
render light, and defines every token once in `Application.Resources`:

| Token family | Values | Used by |
|---|---|---|
| `PaperBg` / `PaperCard` / `PaperSoft` / `PaperInset` | `#F6F4EC` / `#FAF9F5` / `#EFECE2` / `#F3F0E6` | panel, Preferences, server editor |
| `PaperLine` / `PaperLineSoft` | `#DFDCD0` / `#EAE7DC` | borders and inner dividers |
| `Ink` / `Ink2` / `InkSecondary` / `InkMuted` / `InkFaint` | `#141413` → `#B8B4A6` | text hierarchy (solid colours, never opacity-only) |
| `Ok` / `Warn` / `Danger` | `#1F9D4D` / `#B86B09` / `#C4362F` | status and errors |
| `SunsetBrush` | `#F7AB56 → #F05B78 → #479B92` | brand mark bar and active nav bar only |
| `IslandBg` / `IslandLine` | `#0A0A0B` / `#1AFFFFFF` | floating chip and desktop widget |
| `OnIsland` / `OnIsland2` / `OnIsland3` / `IslandPill` | white alpha `.93/.65/.45` / `#14FFFFFF` | island text tiers and pills |
| `DownAccent` / `UpAccent` / `IslandDanger` | `#5AD98C` / `#F0A85E` / `#FF6B61` | data arrows, graph series, offline status |

Fonts are resources too: `SerifFont` (Georgia / Songti) for product and page
titles, `UiFont` (Inter / Segoe UI) for labels and body, `MonoFont` (Cascadia
Mono / Consolas) for rates, percentages and micro-labels.

## Style classes and self-drawn controls

Reusable looks are class selectors in `App.axaml`; XAML applies them with
`Classes`:

```xml
<Style Selector="Border.paperCard">…</Style>
<Style Selector="TextBlock.microLabel">…</Style>
<Style Selector="Button.pill">…</Style>
```

Classes in use: surfaces `paperWindow`, `paperCard`, `paperInset`, `segTrack`,
`brandMark`, `brandBar`, `statusPill`, `amberNotice`, `torrentCard`
(with `expanded`), `failureCard`; text `serifTitle`, `microLabel`, `cardLabel`,
`cardHint`, `rateMono`; buttons `pill` (+ `primary`, `ghost`, `danger`, `sm`),
`iconButton`, `navItem` (+ `active`); controls `switch` (CheckBox),
`segment` (RadioButton); island `islandChip`, `islandCard`, `islandValue`,
`islandUnit`, `islandArrow` (+ `dl`/`ul`), `islandLabel`, `islandHint`,
`islandName`, `islandServerRate`, `islandPill`, `islandGhostButton`;
`torrentBar` (ProgressBar).

- Self-drawn control templates live in `App.axaml` and keep the original
  control types so keyboard, click and automation semantics survive:
  `CheckBox.switch` (40×22 pill, knob margin transition, no ContentPresenter),
  `RadioButton.segment` (white checked pill inside `Border.segTrack`),
  `Button.pill` / `Button.iconButton` / `Button.navItem` (named inner Border for
  hover/pressed/focus-visible states).
- Paper rows show the visible label as a separate `TextBlock`; for controls
  whose own Content is unused (switches, icon buttons), set
  `AutomationProperties.Name` / `ToolTip.Tip` in code or via a bound property so
  the accessible name is not lost.
- One-off values (a margin, a font size one notch smaller) stay inline.
  A new look used twice becomes a class; new colours become resources, never
  new literals in views.
- Hover states use `/template/` selectors on the named part:

```xml
<Style Selector="Button.pill:pointerover /template/ Border#pillBg">
    <Setter Property="Background" Value="{StaticResource PaperSoft}" />
</Style>
```

## Window conventions

- Panel: `SystemDecorations="None"`, `ShowInTaskbar="False"`,
  `TransparencyLevelHint="Transparent"`, `Background="Transparent"`,
  `Width="420"` (392 px card + 14 px shadow margin), `SizeToContent="Height"`,
  `WindowStartupLocation="Manual"`. Root is a `Border.paperWindow`
  (`CornerRadius="22"`). Torrent cards are focusable (`Focusable="True"`,
  `KeyDown` handles Enter/Space) with `Border.torrentCard`.
- Floating chip: `Topmost="True"`, `ShowActivated="False"`, `CanResize="False"`,
  `Background="Transparent"` + `TransparencyLevelHint="Transparent"`,
  `TransparencyBackgroundFallback` `#FF0A0A0B`. The window is a **fixed
  transparent envelope** sized for the largest capsule state
  (`max(rest, hover, graph)` + 2 px margin), positioned by the rest-capsule
  anchor; it does not move or resize during animation. Inside it,
  `Border.islandChip` is horizontally centred and top-anchored (margin 2) and
  its `Width`/`Height`/`CornerRadius` are driven by the spring animator in
  code-behind: Numbers and hover sizes are measured from the content (rate rows
  measured with the widest rate form so value updates never resize; hover
  breakdown measured with `HoverPanel` briefly shown in the same synchronous
  measure, width clamped to 360), Graph is a fixed 340×138 rounded card. The
  Win32 region (`Services/WindowShape`) is set to the exact island shape when
  settled and **cleared while the spring runs** (so overshoot is never clipped),
  then re-applied on settle and on `ScalingChanged`. The body stays opaque;
  only the area outside the shape is transparent.
- Desktop widget: fixed 304×152 window (300×148 `Border.islandCard` radius 30
  inside a 2 px margin), same transparent-window rules.
- Dialogs (Preferences, Server editor): **borderless paper shells** —
  `SystemDecorations="None"`, `Background="Transparent"` +
  `TransparencyLevelHint="Transparent"`, `TransparencyBackgroundFallback`
  `#FFF6F4EC`, root `Border.paperWindow` with margin. Fingerprint chrome:
  title-bar drag (`BeginMoveDrag`), `Esc` closes, `✕` / `—` round
  `Button.iconButton`; Preferences adds a bottom-right resize grip
  (`BeginResizeDrag(WindowEdge.SouthEast, e)`) and clamps to `MinWidth` /
  `MinHeight`. Content scrolls in a `ScrollViewer` so long notices never push
  the action row off a small work area.
- Lists are `ItemsControl` (panel / server list). Capped heights:
  `ScrollViewer MaxHeight="430"`.
- Separators are `Border Height="1"` with `PaperLineSoft` (paper cards) inside
  cards; never the Fluent `<Separator />` or white-on-dark rectangles.

## Event wiring

Handlers are `private void OnX(object? sender, RoutedEventArgs e)` in
code-behind, referenced by name from XAML (`Click="OnX"`). `sender` is only used
to get `DataContext`:

```csharp
if ((sender as Control)?.DataContext is not TorrentRowViewModel row) return;
```

- Set `e.Handled = true` when a nested button must not also trigger the parent
  (`OnOpenWebUi`), and guard the parent handler (`OnRowPointerPressed`).
- Re-entrancy guards are explicit fields (`_isTesting`, `_loadingUi`).
- Never wire a handler in code that XAML could declare.

A **context menu** is the exception: when its items are dynamic (a header that
names a server, an enabled state that follows the configuration) XAML cannot
express it, so the menu is built in code-behind and assigned to
`Control.ContextMenu`. `FloatingSpeedWindow.BuildMenu` is the example.

When two surfaces show the same dynamic menu, the builder is shared instead of
copied: `Services/WebConsoleMenu.Build` returns the per-server entries for both
the desktop widget and the floating chip, so a new server reaches both menus
and their labels cannot drift.

**Menus are paper cards.** The Avalonia `ContextMenu` / `MenuItem` popup used by
the floating chip and desktop widget is restyled in `App.axaml` as a warm paper
card (`PaperCard`, `PaperLine` 1px, radius 16, shadow, 6 px padding) with
rounded hover-pill `MenuItem` rows (`PaperSoft` on hover, `#E4E0D3` pressed,
`InkMuted` disabled). Dividers are disabled, hit-test-inert `MenuItem`s with the
`menuSeparator` class (template = 1 px `PaperLine` border); a plain `Separator`
control reserves room but does not paint inside the custom template. Build them
with the local `NewDivider()` helper. The native tray menu (`NativeMenuItem`)
is not affected.

**A menu parent never carries an action.** `MenuItem.Click` is a *bubbling*
routed event: a handler on a menu item also runs for clicks on its children.
The menus used to nest one entry per server under an *Open web UI* parent that
itself had a `Click` action, so clicking one server opened that server *and*
the first enabled one. Give the action to the leaf item only and set
`e.Handled = true`; when several entries share a shape, have the builder
*return* them instead of accepting a container to fill — then no parent can
carry a handler at all.

---

## Accessibility

The project has no automated a11y gate. Keep these in force:

- Every input has a visible label (`TextBlock`) or `ToolTip.Tip`.
- `Watermark` shows host format (`nas.local or 192.168.1.2`).
- Escape/Cancel hides the panel; buttons have text, not icon-only `Content`
  (the `↗` row button is the exception and carries a `ToolTip.Tip`).
- Text sizes stay ≥ 9.5 px for micro labels (graph axis labels) and ≥ 11 px for readable content; `TextWrapping` is used on detail/error text. Hierarchy uses solid ink colours, not opacity-only text.
- DPI awareness is declared in `app.manifest`; do not remove it or hard-code
  pixel sizes that assume 100 %.

---

## Text over the rolling graph

Graph readouts in the island sit over live data on a **pure black** surface.
The top of the chip carries a `#CC0A0A0B → transparent` gradient overlay, so
plain `TextBlock`s stay readable without opaque plates and without any
per-glyph outline. `Views/OutlinedText` was removed together with the
translucent desktop-widget card; do not reintroduce it. `SpeedGraph` draws
the plot between two height-relative bands (top = readout row, bottom = time
labels) so the trace never crosses either label, and both series are cubic
Hermite curves whose control points are clamped inside each segment's own y
range — smooth, no overshoot, no needles. Download is solid with a gradient
area fill, upload is dashed. On top of the asymmetric EMA (fast rise, slow
decay) every sample is smoothed with two `[1 2 1]` passes, and the scale follows
the highest filtered sample (instant rise, 8 %/sample relaxation downward, ×1.08
headroom) rather than the raw window peak.

## Anti-patterns

- A binding with no `x:DataType`.
- A `<Styles>` block inside a window.
- Per-view `<Styles>` blocks, a separate theme file, or new colour literals in views — tokens live in `App.axaml` only.
- Binary *tray icon* assets — tray icons are drawn at runtime from vector
  geometry and packaged into an in-memory `.ico` (see `TrayIconFactory` and
  `IcoEncoder`). The single committed binary asset is the exe icon
  `src/PTMonitor.App/app.ico`, embedded via `<ApplicationIcon>` and drawn by
  `scripts/make-app-icon.py`; do not add image assets for anything else.
- Hard-coded user-facing text in XAML without an `x:Name` (see
  [localization](./localization.md)).
