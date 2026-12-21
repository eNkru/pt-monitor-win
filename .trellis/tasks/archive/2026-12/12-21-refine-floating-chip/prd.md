# Refine floating chip: hug content, spring expand, smooth dashed graph

## Goal

Follow-up polish on the island chip after the paper + island redesign, based on
the user's review of the live build:

1. Numbers mode reserves a fixed 300 px width and leaves empty space on the
   right. At rest the capsule must be only as large as its data needs.
2. Window size changes (rest ↔ hover breakdown, numbers ↔ graph, rate text
   changes) should animate like Shima's island morph instead of snapping.
3. Graph mode must match the design: smooth curves (not jagged polylines) and
   the upload series drawn as a dashed/dotted line (download stays solid with
   a soft area fill).

## Requirements

### R1 — Content-hugging rest size

- Numbers rest width is derived from the measured rate rows plus horizontal
  padding; no fixed 300 px width, no dead space on the right.
- Height hugs the two rate rows (slightly tighter vertical padding than the
  first pass), staying a full pill (radius = height / 2).
- Hover breakdown and server-line updates re-measure; width is clamped (e.g.
  360 px max) so long server names cannot explode the hover card.
- Graph mode keeps its designed fixed footprint (340×138, rounded card).

### R2 — Spring morph animation

- Window size + corner radius animate with a damped spring: expand overshoots
  slightly (≈8 %), collapse/shrink returns without bounce and faster.
- Width leads, height follows (slightly lower stiffness for height) so the
  morph feels liquid, matching the Shima notes.
- Horizontal center stays fixed while the capsule grows/shrinks (it expands
  from / collapses to its center); the top edge stays put.
- Dragging updates the anchor; interrupts (hover in → out quickly, mode
  switch mid-animation) carry velocity and damp on reversal.
- The Win32 window region is re-applied from live bounds each frame; corners
  remain click-through throughout. Window open snaps to target (no startup
  animation).
- Hover breakdown content fades in (≈160 ms) on expand.

### R3 — Graph rendering

- Download: smooth curve through the samples (Catmull-Rom → cubic Bezier,
  clamped inside the plot), solid `#5AD98C` 1.8 px line with round caps and a
  soft area fill.
- Upload: same smoothing, dashed `#F0A85E` line (≈4/3 dash), no fill (or
  negligible) — matches the proposal mockup.
- Keep one shared vertical peak for both series, newest sample at the right,
  `60s ago` / `now` labels, top readability fade, no axes/legend.

## Acceptance criteria

- [x] Numbers rest capsule hugs `↓ rate` / `↑ rate` with even padding; no large
      empty right side; pill radius follows height.
- [x] Hover expands the chip with a spring (width overshoot visible, height
      lags, centered), collapse is quicker and non-bouncy; region follows.
- [x] Mode switch morphed, not snapped.
- [x] Graph lines are smooth curves; upload is dashed, download solid + fill.
- [x] Build, selftest, Core tests pass; live screenshots confirm rest, hover
      (mid-animation if possible) and graph states.

## Out of scope

- Other windows (panel, preferences, editor, desktop widget) visual changes.
- New settings or Core changes.
- Custom context menu styling.
