# Polish chip typography and ECG-style smooth graph

## Goal

Two follow-ups on the floating chip from live review:

1. Numbers mode typography is a touch large — shrink it slightly and give the
   content more breathing room inside the capsule.
2. Graph mode swings too dramatically because the plot is scaled to the raw
   window peak and jumps with every sample. Make it calmer and heartbeat-monitor
   (ECG) like: fast-rise / slow-decay smoothed trace, with a slowly decaying
   vertical scale so the whole history never rescales in one frame.

## Requirements

- **R1 — Numbers typography.** Reduce the island rate value from 21 to 18 px,
  the arrow from 15 to 13 px, the unit from 11.5 to 10.5 px; increase the rate
  row padding/spacing (margin ~24,14 / spacing 3) so there is visibly more
  margin around the data. The content-hugging measurement (widest rate form)
  continues to size the capsule automatically; nothing else uses the default
  `islandValue`/`islandArrow`/`islandUnit` sizes without an explicit override
  (widget and preview override their sizes).
- **R2 — Calmer graph (ECG-like).**
  - Smooth each sample with an asymmetric EMA: fast attack (~0.55) so a rise
    shows promptly, slow decay (~0.16) so it tapers like an ECG trace instead of
    cliff-dropping to zero.
  - Replace per-render max-of-window scaling with a slowly decaying peak
    tracker (`peak = max(peak * 0.95, max plotted value, 1)` per sample) so one
    spike does not rescale the whole visible history and the shape does not
    jump.
  - Keep the smooth Catmull-Rom curves, download solid + fill, upload dashed,
    60-sample window, one shared scale, top readability fade and labels.
  - Add a small top inset (6 px) so peaks stay out of the readout band.
- **R3 — Unchanged:** chip sizing/spring/hover behavior from the previous
  fixes; desktop widget picks up the same calmer graph automatically.

## Acceptance criteria

- [x] Numbers rest capsule noticeably smaller/tighter with even margins; hover
      card still fits its content.
- [x] After 60 s of live data the graph shows gentle ECG-like pulses (fast rise,
      slow decay) and the vertical scale changes gradually rather than jumping
      with each sample.
- [x] Build, selftest, Core tests pass; live screenshot captured.
