# Verification — chip typography + ECG-style graph

## Automated gates

- `dotnet build -c Release` — succeeded.
- `dotnet run --project src/PTMonitor.Cli -c Release -- --selftest` — OK (700 checks).
- `dotnet test tests/PTMonitor.Core.Tests -c Release` — 156/156 passed.
- 30 s startup check — process alive, clean log.

## Live checks (Windows 3840×2160 @ 150 %)

- Numbers mode (viewport capture, temporary debug hook to force Numbers; removed
  before commit): rest window 192×120 physical (~128×80 logical) — value 18 px,
  arrow 13 px, unit 10.5 px, padding 24/14, visible breathing room; hover card
  471×235 physical, rates shrink consistently and the hint fits one line.
  Screenshots: `artifacts/ui-redesign/shot-rest3.png`, `shot-hover3.png`.
- Graph mode after ~60 s of live samples (`shot-graph-ecg.png`): trace shows
  calm rolling baseline with soft ECG-like pulses; previous behaviour showed
  full-height jagged swings and rescaling on each spike. Window stays 516×213
  physical (344×142 logical = 340×138 body + margins).

## Notes

- Smoothed trace is display-only; numeric readouts remain exact.
- Desktop widget shares `SpeedGraph`, so it picks up the calmer curve too
  (not captured separately this round).
