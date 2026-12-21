# Design — chip typography + ECG-style graph

## Typography (`App.axaml`, `FloatingSpeedWindow.axaml`)

- `TextBlock.islandValue` FontSize 21 → 18.
- `TextBlock.islandArrow` FontSize 15 → 13.
- `TextBlock.islandUnit` FontSize 11.5 → 10.5.
- `RateRows` margin `20,12` → `24,14`, `Spacing` 2 → 3.
- Hover card shares the same rate row styles, so it shrinks consistently; its
  width is still measured from the hint/server lines on enter.
- Widget (`FontSize="19"` / `"11"` overrides) and Preferences preview
  (`FontSize="12.5"` override) keep their explicit sizes.

## SpeedGraph smoothing (`Views/SpeedGraph.cs`)

State: `double[] _down`, `double[] _up` (plotted values), `_downEma`,
`_upEma`, `_peak`.

`Push(rawDown, rawUp)`:
```
_downEma = Smooth(_downEma, down);   // alpha 0.55 rising, 0.16 falling
_upEma   = Smooth(_upEma, up);
append _downEma / _upEma to the ring;
var maxStored = max of stored plotted values (60 iterations);
_peak = Math.Max(_peak * 0.95, Math.Max(maxStored, 1));
```
`Render`: uses `_peak` directly (already ≥ max stored), top inset 6 px:
`bottom = height - 1; usable = height - 2 - 6; y = bottom - rate / peak * usable`.
Catmull-Rom clamp range becomes `[TopInset, bottom]`.

Why: the previous version plotted raw samples (0 ↔ 40 KB/s) and rescaled to the
raw window peak on every frame, so the whole line re-compressed whenever a new
spike entered/left the 60 s window → dramatic shape jumps. EMA gives the
heartbeat-monitor look (quick rise, exponential tail); the decaying peak makes
vertical scale changes gradual.

## Files

- `src/PTMonitor.App/App.axaml`
- `src/PTMonitor.App/Views/FloatingSpeedWindow.axaml`
- `src/PTMonitor.App/Views/SpeedGraph.cs`
- Docs: README chip paragraph, `component-guidelines.md` (graph smoothing),
  `lifecycle-and-tray.md` (graph rendering note).

## Risks

- Smoothed trace is a display transform only; the numeric rates shown in the
  readouts remain exact. The decay makes a one-second upload spike visible for
  a few seconds in the trace (intended ECG trail).
- `peak` decay 0.95/s halves in ~13.5 s; a huge spike stays dominant for a while
  but decays smoothly.
