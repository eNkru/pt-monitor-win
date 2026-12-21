# Smooth chip morph inside fixed window and stable startup size

## Goal

Fix two floating-chip issues seen in the live build:

1. The hover-expand animation is not smooth — every spring frame resizes and
   repositions the OS window and re-applies the Win32 window region, which
   stutters (window size takes effect a layout pass after the position update).
2. On app start the capsule shows a wrong ("weird") minimum size until the
   first hover + leave re-measures it.

## Requirements

- **R1 — Fixed envelope window.** The chip window keeps a constant envelope
  size (`max(rest, hover, graph)` + 2 px margin) and position; only the island
  `Border` inside animates its `Width`/`Height`/`CornerRadius` (centred
  horizontally, top-anchored in the window). No per-frame `Position` changes or
  OS window resizes during the spring.
- **R2 — Region updates only at rest and around animations.** The Win32 region
  is set to the exact island shape when the chip settles; while an animation is
  running it is cleared (full envelope window) so overshoot frames are never
  clipped, and re-applied exactly when the spring settles. Stopped/idle
  behaviour is unchanged (corners click-through).
- **R3 — Same motion feel.** Spring constants stay (width leads height, ~8 %
  overshoot on expand, flat faster collapse, centred horizontally, top fixed).
  Envelope/position recompute only when the envelope changes (server list /
  language / hover content height) or on open, preserving the rest-capsule
  anchor.
- **R4 — Correct startup size.** After `OnOpened`, re-measure targets once after
  the first layout (`DispatcherPriority.Loaded` posted callback) and snap; the
  first hover is no longer needed to fix the size. Until that post runs,
  geometry changes snap instead of animating.
- **R5 — Keep** drag/position persistence (saved anchor = rest capsule top-left
  in physical px), hover grace + OS-cursor check, double-click/right-click
  gestures and menus, graph mode 340×138, rate-width stability.

## Acceptance criteria

- [x] Hover expand/collapse animates the island inside a stationary window.
- [x] Corner click-through holds at rest (region exact) and overshoot frames are
      not clipped during animation.
- [x] First launch shows the correct rest capsule size immediately.
- [x] Build, selftest, Core tests pass; quick rect/timing check on Windows.
