# Implement — chip typography + ECG-style graph

- [x] `App.axaml`: `islandValue` 21→18, `islandArrow` 15→13, `islandUnit` 11.5→10.5.
- [x] `FloatingSpeedWindow.axaml`: `RateRows` Margin `24,14`, Spacing `3`.
- [x] `SpeedGraph.cs`: ring buffers to `double[]`, asymmetric EMA smoothing on
      push, decaying `_peak` tracker, top inset 6 px, Catmull-Rom clamp range,
      render uses stored plotted values + `_peak`.
- [x] Build + selftest + tests; live capture numbers rest/hover and graph after
      ~60 s of samples.
- [x] Update README + frontend specs; commit, archive, republish.
