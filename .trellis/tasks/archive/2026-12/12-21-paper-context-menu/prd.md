# Paper-styled context menus with Preferences entry on floating surfaces

## Goal

The right-click menu on the floating chip (and desktop widget) is the native
Avalonia popup with default Fluent chrome, which looks out of place next to the
paper surfaces. Restyle it in the warm paper language and add a **Preferences…**
entry for quick access.

## Requirements

- **R1 — Preferences entry.** Both the floating chip and the desktop widget
  right-click menus include a localized `Preferences…` (`偏好设置…`) item that
  opens the settings window (`AppServices.ShowPreferences()`). Grouping:
  `[server web-UI entries] — divider — Preferences… + Hide … — divider — Quit`.
- **R2 — Paper menu styling.** Avalonia `ContextMenu` popup matches the paper
  design: warm cream card (`PaperCard`), 1px `PaperLine` hairline, 16px radius,
  soft shadow, 6px padding; `MenuItem` rows are rounded (10px) pills with Ink
  text, hover `PaperSoft`, pressed slightly darker, disabled `InkMuted`;
  `Separator` is a `PaperLineSoft` 1px line with vertical margin. Works in both
  languages (Chinese labels shorter, same layout).
- **R3 — Keep** flat per-server entries (single Click handler on leaf items),
  lock/hide/quit actions, menu rebuild on settings/language changes, and the
  native tray menu (NativeMenuItem — untouched).

## Acceptance criteria

- [x] Right-click on the chip shows a paper card menu with server entries,
      `Preferences…`, `Hide floating speed window`, `Quit PT Monitor`.
- [x] Same for the desktop widget (`Preferences…`, lock/unlock, hide, quit).
- [x] Clicking `Preferences…` opens the Preferences window.
- [x] Build, selftest, Core tests pass; live screenshot of the open menu on
      Windows confirms the styling (and Chinese labels fit).
