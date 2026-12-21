# Design — chip hover stability + fixed rest width

## 1. Hover exit debounce

Current: `Chip.PointerExited` collapses immediately when `e.Source == Chip` and
`!Chip.IsPointerOver`. During the morph the window is resized/repositioned every
frame and Avalonia may briefly report the pointer as not-over (or a child exit
report), so collapse starts, then the pointer is over again → expand → loop.

Fix:
- Add a `DispatcherTimer _collapseTimer` (150 ms, one-shot).
- `OnPointerEntered`: stop `_collapseTimer`; if not hovered, expand as today.
- `OnPointerExited`: forget source checks; always `RestartCollapseTimer()`
  unless pressing/dragging. Do not collapse here.
- Timer tick: stop timer; if `_pressed || _dragged` return; if `Chip.IsPointerOver`
  return; otherwise `CollapseHover()`. (Optional extra safety: check the chip's
  `IsPointerOver` via `TopLevel` pointer only — `Chip.IsPointerOver` is the
  Avalonia truth.)
- While dragging, pointer leaves are ignored; after the move loop ends the
  normal exit path applies if the pointer is no longer over.

This replaces the earlier child/`IsPointerOver` guard inside the exit handler;
the timer validates after the morph/layout settled.

## 2. Constant rest width

- `MeasureNumbers(hovered)`:
  - Temporarily set `DownText/UpText = "1023"`, `DownUnit/UpUnit = "B/s"` (the
    widest form of `ByteRateFormatter.Rate` after `RateParts.Split`), measure
    `RateRows` with `Size.Infinity`, restore the real texts.
  - Hover: measure `HoverPanel` directly with `Size.Infinity` (do **not** toggle
    `IsVisible`; measure children while hidden is fine), add its height to the
    rate-rows height and take `max` width.
- `ShowRates` no longer calls `UpdateTargets` (values never affect geometry).
- `ShowServers`: rebuild lines if hovered, but do not re-target geometry — the
  hover width measured on enter stays fixed while rates tick.
- `OnPointerEntered` measures hover with the current server lines once; collapse
  target returns to the constant rest width.
- `SetDisplayMode` / open still call `UpdateTargets`; rate updates do not.

## Notes / risks

- Placeholder swap happens within a single UI-thread turn before rendering; no
  visible flicker. `RateRows.Measure(Size.Infinity)` recomputes desired size
  from the swapped text.
- The 150 ms grace adds slight latency to collapse; acceptable (desktop widget
  uses 250 ms grace).
- `MeasureNumbers(hovered)` without toggling `HoverPanel.IsVisible` relies on
  `Layoutable.Measure` measuring the hidden panel's content; verified by the
  hover size staying ≥ the hint width in the live rect test.

## Files

- `src/PTMonitor.App/Views/FloatingSpeedWindow.axaml.cs`
- Specs: `.trellis/spec/frontend/lifecycle-and-tray.md` (hover grace + fixed
  rest width), `component-guidelines.md` (chip sizing note).
