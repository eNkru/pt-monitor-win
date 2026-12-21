# Implement — chip hover stability + fixed rest width

- [x] `FloatingSpeedWindow.axaml.cs`:
  - [x] Add `_collapseTimer` (150 ms) + `RestartCollapseTimer`; `OnPointerEntered`
        stops it; `OnPointerExited` only restarts it; tick checks
        `_pressed/_dragged` and `Chip.IsPointerOver` then `CollapseHover()`.
  - [x] `MeasureNumbers` measures with widest-rate placeholders ("1023" / "B/s")
        for the rate rows; measure `HoverPanel` directly without toggling
        visibility.
  - [x] Remove `UpdateTargets` from `ShowRates`; remove geometry re-target from
        `ShowServers` (rebuild lines only).
- [x] Build + selftest + tests.
- [x] Live Windows test: rect sampling while hovering + moving pointer inside
      (constant hover size, no collapse), rect sampling for ~10 s in Numbers mode
      while rates update (constant rest rect).
- [x] Update `lifecycle-and-tray.md` + `component-guidelines.md` notes; commit
      and archive task; republish `publish/win-x64/PTMonitor.exe`.
