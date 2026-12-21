# Design — floating chip refinement

## Sizing model (`FloatingSpeedWindow`)

- `Chip` (Border) gets explicit animated `Width` / `Height` each frame; the window
  keeps `SizeToContent="WidthAndHeight"` so it follows `Chip` (+ 2 px margin).
- Targets:
  - **Numbers rest**: measure `NumbersView` unconstrained (`Measure(Size.Infinity)`),
    target = desired + border thickness (2). `HoverPanel` hidden while measuring.
  - **Numbers hover**: same with `HoverPanel` visible; width clamped to 360.
  - **Graph**: measured/forced to design size 340×138 (+ border 2 → 342×140? keep
    content 340×138 inside border; target 340+2 x 138+2 = 342×140).
  - Radius: Numbers rest = `targetHeight / 2` (pill); Numbers hover = 30;
    Graph = 30.
- `NumbersView` layout: `RateRows` margin `20,12,20,12` spacing 2 (was 26,15);
  `HoverPanel` margin `20,0,20,12`.

## Spring animation

- `DispatcherTimer` ~16 ms only while animating; semi-implicit Euler with
  stiffness per dimension: width `k=520`, height `k=430` (height lags), radius
  `k=520`. Damping chosen at target change: expanding `ζ≈0.62` (≈8 % overshoot),
  shrinking `ζ≈0.92` (no bounce, faster). Stop when |x−target| < 0.25 and
  |v| < 1.5 for all three; snap to target.
- On target change: if velocity points away from the new target, damp it to
  35 % (Shima's reversal rule); same-direction keep momentum.
- `centerX` (device px) captured when starting from rest (or after drag);
  each frame `Position.X = round(centerX − newWindowWidth/2)`, `Y` unchanged.
  After `BeginMoveDrag` recompute `centerX` from the new `Position`.
- `ApplyShape()` reads live `Chip.Bounds` + `Chip.CornerRadius` (radius owned by
  the animator); still fired on `Chip.SizeChanged` and `ScalingChanged`.
- `OnOpened`: layout + snap to rest target; no animation.
- `ShowRates` / `ShowServers` / hover enter·leave / `SetDisplayMode` call
  `UpdateTargets(animate: true)`.
- `HoverPanel` opacity: `0 → 1` via a `DoubleTransition` (160 ms) when shown.

## Graph (`SpeedGraph`)

- Build points `P(i)` as today; draw both series with a Catmull-Rom → cubic
  Bezier smooth path (control points at P(i) ± (P(i+1) − P(i−1)) / 6, Y clamped
  to plot bounds).
- Download: area fill (alpha ~`0x3D` green) + solid pen 1.8, round caps/joins.
- Upload: dashed pen `DashStyle(4, 3)` 1.6, round caps, no fill.
- Single sample: draw a small dot instead of a path (both series) so a fresh
  graph is not blank.

## Files

- `Views/FloatingSpeedWindow.axaml` — layout names (`RateRows`), margins,
  hover opacity transition.
- `Views/FloatingSpeedWindow.axaml.cs` — sizing/spring/anchor/region logic.
- `Views/SpeedGraph.cs` — smoothing + dashed upload.
- Spec/doc touch-ups: `component-guidelines.md` (chip sizing/animation),
  `lifecycle-and-tray.md` (chip section), README chip paragraph.

## Risks

- Per-frame `SetWindowRgn` cost: acceptable at chip size; if it flickers, the
  region is only applied when rounded bounds change by ≥1 px.
- `Measure(Size.Infinity)` on the content panel while the Border has an explicit
  width: measure the child directly (`NumbersView.Measure(...)`), read
  `DesiredSize`, no layout invalidation side effects (caller state restored).
