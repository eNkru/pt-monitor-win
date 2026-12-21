# Design — fixed-window chip morph

## Window / layout

- `FloatingSpeedWindow`: remove `SizeToContent`; set `Width`/`Height` in code to
  `_envWidth + 4`, `_envHeight + 4` (logical). Root `Grid` (no margin); island
  `Border x:Name="Chip"` gets `HorizontalAlignment="Center"`,
  `VerticalAlignment="Top"`, `Margin="0,2,0,0"`.
- Envelope (`RecomputeEnvelope`) measures unconstrained Numbers content without
  and with the hover panel (`MeasureNumbers`) plus island border 2:
  - `_restWidth/_restHeight`, `_hoverWidth = min(hover+2, 360)`, `_hoverHeight`
  - `_envWidth = max(GraphWidth, _restWidth, _hoverWidth)`,
    `_envHeight = max(GraphHeight, _restHeight, _hoverHeight)`
  - `Width/Height` updated only when the envelope changes.
- Animation (`ApplyGeometry`) sets only `Chip.Width/Height/CornerRadius`; no
  window `Position` writes per frame.

## Anchor + placement

- Saved anchor = rest capsule screen top-left in physical px (`_anchorX/_anchorY`).
- Window position = anchor − `((_envWidth + 4 − _restWidth) / 2) * scaling` in X,
  anchor − `2 * scaling` in Y. `Place()` restores/docks/clamps the window rect
  inside the primary work area; `CaptureAnchorFromWindow()` recomputes the
  anchor after `BeginMoveDrag`; `SavePosition()` writes the anchor.

## Win32 region (`Services/WindowShape`)

- `ApplyRoundedRect(hwnd, left, top, width, height, radius)` now takes explicit
  device-pixel origin inside the client area (one pixel slack kept).
- `ClearRegion(hwnd)` calls `SetWindowRgn(hwnd, IntPtr.Zero, true)`.
- Exact shape applied when settled (`OnOpened`, snap targets, animation end,
  envelope change). `ClearRegion` at animation start (region = full envelope
  window) so spring overshoot is never clipped; re-applied exactly at settle.

## Startup sizing

- `OnOpened`: `ApplyLocalization`, `BuildServerLines`, `RecomputeEnvelope`,
  `UpdateTargets(animate:false)`, `Place`, then post a
  `DispatcherPriority.Loaded` callback: recompute envelope (reposition if
  changed), `UpdateTargets(false)`, `ApplyShape()`, and set `_ready = true`.
  `UpdateTargets(animate)` only animates when `_ready`, so the SetDisplayMode /
  rates calls during `Show()` snap.

## Hover

- Lines are rebuilt in `ShowServers` (cheap, few text blocks) so the envelope's
  hover height is always measurable before the first hover; hover targets use
  the cached `_hoverWidth/_hoverHeight` (stable while server rates tick).
- `IsCursorOverChip()` checks the OS cursor against the animated island rect
  (window + island offset), not the window rect.

## Risks

- Transparent envelope area receives clicks during the ~350 ms animation while
  the region is cleared; accepted transiently.
- Window-larger-than-rest changes default docking inward by half the envelope
  surplus; saved anchor semantics kept and dragging unchanged.
