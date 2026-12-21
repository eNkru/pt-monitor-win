# Implement — floating chip refinement

- [x] `FloatingSpeedWindow.axaml`: name the rate rows panel (`RateRows`), tighten
      margins (20,12), hover panel margin (20,0,20,12), add 160 ms opacity
      transition on `HoverPanel`, keep graph fixed content box.
- [x] `FloatingSpeedWindow.axaml.cs`:
  - [x] `UpdateTargets(animate)` computes rest/hover/graph target size + radius
        by measuring `NumbersView` (rest/hover) or using graph constants.
  - [x] Spring animator (timer, per-dimension k/c, reversal damping, settle snap)
        updates `Chip.Width/Height/CornerRadius`, keeps horizontal center fixed,
        calls `ApplyShape`.
  - [x] `ApplyShape` uses live bounds + animator radius.
  - [x] Hover enter/leave, `ShowRates`, `ShowServers`, `SetDisplayMode`,
        `OnOpened`, drag end all wire into the new sizing; remove fixed
        `NumbersWidth`/`GraphWidth`/`CardCornerRadius` geometry constants
        (keep graph constants and hover radius).
  - [x] Hover panel opacity fade on expand.
- [x] `SpeedGraph.cs`: Catmull-Rom smooth path helper, download fill + solid
      line, upload dashed line, single-sample dot, clamp Y inside plot area.
- [x] Build + selftest + tests; live capture rest / hover / graph on Windows.
- [x] Update README chip paragraph + frontend specs (component-guidelines,
      lifecycle-and-tray).
- [x] Commit and archive task.
