# Design — paper context menus

## Styles (`App.axaml`)

- `ContextMenu` template: `Border` (`PaperCard`, `PaperLine` 1px, radius 16,
  padding 6, `MinWidth` 196, soft shadow `0 18 44 4 #3D141413`) wrapping a
  `ScrollViewer` + `ItemsPresenter` (`PART_ItemsPresenter`, `ItemsPanel` bound).
  `Foreground` = Ink.
- `MenuItem` template: named `Border#menuItemBg` (transparent, radius 10,
  padding 12,8, margin 0,1, MinWidth 180) containing a `ContentPresenter` bound
  to `Header`/`HeaderTemplate`. Pseudo-class styles: `:pointerover` →
  `PaperSoft`, `:pressed` → `#E4E0D3`, `:disabled` → `InkMuted` foreground.
  Menus are flat, so no submenu arrow/icon column is needed.
- A plain `Separator` control reserved its row height inside our custom
  `ContextMenu` template but never painted its line, so the divider is a
  disabled, hit-test-inert `MenuItem` with the `menuSeparator` class whose
  template is a 1px `PaperLine` border with 8,6 margin. Both windows build it
  through a private `NewDivider()` helper.

## Menu layout

- `FloatingSpeedWindow`: new `_preferencesItem` (`Preferences…` →
  `AppServices.Instance.ShowPreferences()`); items = entries, separator (only if
  entries exist), Preferences…, Hide floating speed window, separator, Quit.
- `DesktopWidgetWindow`: same `_preferencesItem`; items = entries, separator
  (only if entries exist), Preferences…, lock/unlock, Hide desktop widget,
  separator, Quit.

L10n reuses the existing `Preferences…`, `Hide floating speed window`,
`Hide desktop widget`, `Unlock/Lock position`, `Quit PT Monitor` keys.

## Risks

- Fluent `ControlTheme` for MenuItem/ContextMenu might win over our style if
  ordering is wrong; they are appended after `<FluentTheme />` in
  `Application.Styles`, which wins. Verified live.
- Popup positioning/size is owned by Avalonia's ContextMenu (placement at the
  cursor); only the template changes.
