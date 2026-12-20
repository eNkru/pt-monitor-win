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

## Style classes, not inline styling

Reusable looks are class selectors in `App.axaml`; XAML applies them with
`Classes`:

```xml
<Style Selector="Border.card">…</Style>
<Style Selector="TextBlock.statLabel">…</Style>
<Style Selector="Button.footerRow">…</Style>
```

Existing classes: `card`, `floatingChip`, `statLabel`, `statValue`, `floatingRate`,
`floatingArrow`, `sectionHeader`, `sectionSpeed`, `segment`, `prefSegment`,
`torrentBar`, `link`, `footerRow`, `accent`, `danger`, `graphRate`,
`graphArrow`.

- One-off values (a margin, a font size one notch smaller) stay inline.
- A new look used twice becomes a class.
- Hover states use `/template/ ContentPresenter` where a control has one:

```xml
<Style Selector="Button.footerRow:pointerover /template/ ContentPresenter">
    <Setter Property="Background" Value="#0F000000" />
</Style>
```

- Colours are hex literals (`#E5484D` error, `#2D7D46` success, `#5A8FD8`
  progress). There is no resource dictionary.

---

## Window conventions

- Panel: `SystemDecorations="None"`, `ShowInTaskbar="False"`,
  `TransparencyLevelHint="Transparent"`, `Background="Transparent"`,
  `SizeToContent="Height"`, `WindowStartupLocation="Manual"`.
- Floating chip: `Topmost="True"`, `ShowActivated="False"`, `CanResize="False"`,
  `SizeToContent="WidthAndHeight"`, and a **rounded, opaque body on a
  transparent window** — a little TV screen: a `Border` with a generous
  `CornerRadius` (not a circle) and a darker inner `Border` as the screen
  inside the bezel, both with `ClipToBounds="True"`. `Background="Transparent"`
  + `TransparencyLevelHint="Transparent"` so the corners outside the rounded
  shape are see-through, and `TransparencyBackgroundFallback` set to the bezel
  colour (a platform without per-pixel alpha then degrades to the old opaque
  look, not a white square). The body itself is opaque — do not make it
  translucent. The window is a few pixels larger than the body and is clipped
  to the rounded shape by a Win32 window region (`Services/WindowShape`), so
  the transparent corners do not swallow clicks; without the region the chip is
  a rectangle again, never broken. The region is drawn one pixel **larger**
  than the body: a region's edge is aliased and must not cut the body's
  antialiased edge.
- Dialogs: resizable with a `MinWidth` and a sensible `MaxHeight`; content
  wraps in a `ScrollViewer` so long notices never push the action row off a
  small work area. Sections are separated with `TextBlock` headers (`Classes="prefSection"`) and
  optional hint text (`Classes="prefHint"`). Buttons use `Classes="actionButton"`
  (primary action also `accent`).
- Root content is a `StackPanel`/`Grid` with `Margin="16"` in dialogs; the panel
  uses the `card` border with `CornerRadius="14"` and `Padding="14"`.
- Lists are `ItemsControl` (panel) or `ListBox` (preferences). Capped heights:
  `ScrollViewer MaxHeight="420"`, `ListBox MaxHeight="220"`.
- Separators are `Rectangle Height="1" Opacity="0.1" Fill="White"` or
  `<Separator />`.

---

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
- Text sizes stay ≥ 9.5 px and `TextWrapping` is used on detail/error text. Floating chip and graph readouts may use compact labels but should meet the same floor where their layout permits.
- DPI awareness is declared in `app.manifest`; do not remove it or hard-code
  pixel sizes that assume 100 %.

---

## Text on top of a busy background

A label drawn over the rolling speed graph must stay readable *without*
covering the graph behind it. `Views/OutlinedText` draws a text run with a
hard outline around the glyphs (offset copies of the text, then the fill on
top) — no opaque plate, so the background shows through everywhere else.

```xml
<views:OutlinedText x:Name="GraphDownText" Classes="graphRate" />
```

Use it instead of a `TextBlock` plus a backing `Border` whenever the label
sits on top of live data.

---

## Anti-patterns

- A binding with no `x:DataType`.
- A `<Styles>` block inside a window.
- A resource dictionary or theme file.
- Binary *tray icon* assets — tray icons are drawn at runtime from vector
  geometry and packaged into an in-memory `.ico` (see `TrayIconFactory` and
  `IcoEncoder`). The single committed binary asset is the exe icon
  `src/PTMonitor.App/app.ico`, embedded via `<ApplicationIcon>` and drawn by
  `scripts/make-app-icon.py`; do not add image assets for anything else.
- Hard-coded user-facing text in XAML without an `x:Name` (see
  [localization](./localization.md)).
