# Implement — fixed-window chip morph

- [x] `App.axaml` window/root changes in `FloatingSpeedWindow.axaml`
      (no SizeToContent, centered top-anchored island).
- [x] `Services/WindowShape.cs`: explicit left/top overload + `ClearRegion`.
- [x] `FloatingSpeedWindow.axaml.cs`: envelope/anchor/region-on-demand,
      `ApplyGeometry` border-only, startup Loaded remeasure, drag anchor capture,
      `IsCursorOverChip` island rect.
- [x] Build + selftest + Core tests; quick live startup/animation rect check.
- [x] Specs/README update; commit, archive, publish, push.
