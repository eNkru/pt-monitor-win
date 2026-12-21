# Verification — floating chip refinement

## Automated gates

- `dotnet build -c Release` — succeeded (0 errors; same pre-existing AVLN3001 warning).
- `dotnet run --project src/PTMonitor.Cli -c Release -- --selftest` — OK (700 checks).
- `dotnet test tests/PTMonitor.Core.Tests -c Release` — 156/156 passed.
- Startup: app alive after 30 s, clean log (`windows=551.3 total=551.3 ms`).

## Live measurements (Windows 3840×2160 @ 150 %, DPI-aware rect sampling)

Numbers mode, real mouse hover (temporary debug hook to force Numbers; hook
removed before commit; nothing written to settings):

| Moment | Window (physical px) | Logical body |
|---|---|---|
| Rest | 203×124 @ left 3116 | ≈ 131×79 (pill radius = height/2) |
| Hover +48 ms | 251×136 @ left 3093 | width already growing |
| Hover +109 ms | 464×199 @ left 2986 | height catching up |
| Hover peak (+170 ms) | 546×239 | overshoot vs settled 534×239 |
| Settled hover | 534×239 @ left 2951 | ≈ 352×155 rounded card |
| Collapse | 487→311→265→231→…→203 wide, monotonic, no overshoot, ~450 ms | flat spring |

- Horizontal centre is preserved across rest/hover: rest centre
  `3116 + 203/2 = 3217.5`, settled hover `2951 + 534/2 = 3218`.
- Width leads height on expand (at +109 ms: width 79 % of travel, height 65 %).
- Hover panel content fades in (`islandHover` opacity transition).

Graph mode: window 516×213 physical = 344×142 logical → body 340×138 including
2 px border (design size). After ~60 s of samples the captured chart shows a
smooth dashed orange upload curve; download is the solid green line + soft fill
at the baseline (download was 0 during capture). Screenshots:
`artifacts/ui-redesign/shot-chip-rest2.png`, `shot-chip-hover2.png`,
`shot-chip-graph.png`.

## Bug found and fixed during verification

The first hover ran, expanded, then immediately collapsed: the morph moved the
content under the pointer and a child's `PointerExited` bubbled into the chip's
handler. `OnPointerExited` now ignores child sources and checks
`Chip.IsPointerOver` before collapsing. Re-test after the fix showed the full
expand → hold → collapse sequence above.

## Not verified

- 100 % and 200 % scaling; only 150 % exercised.
- Mode-switch morph (Numbers ↔ Graph) was not sampled frame-by-frame; it uses
  the same spring path already measured via hover.
- A mid-morph frame was captured (`shot-chip-mid.png`) but not reviewed closely;
  clipping during the first frames of expand is expected (shape grows first).
