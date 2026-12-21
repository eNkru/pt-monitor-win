# Verification — smooth chip morph + startup size

## Automated gates

- `dotnet build -c Release` — succeeded.
- `dotnet run --project src/PTMonitor.Cli -c Release -- --selftest` — OK (700 checks).
- `dotnet test tests/PTMonitor.Core.Tests -c Release` — 156/156 passed.

## Startup size (log probe, debug line removed before commit)

Temporary `PTMONITOR_DEBUG_CHIP` log from the running app at 150 % scaling:

```
startup-open   target=124x76 rest=124x76 hover=310x121.3 env=340x138   pos=2881,224
startup-loaded target=124x76 rest=124x76 hover=310x152.7 env=340x152.7 pos=2881,224 chip=124x76
```

- Rest body 124×76 logical (matches the 192×120 physical window measured before
  the envelope change, minus the 4 px margin), hover 310×152.7, envelope
  340×152.7; `Chip.Bounds` after the post-layout pass is 124×76 — the startup
  capsule size is right without a hover cycle.
- Anchor preserved: window pos 2881,224 + offset (344−124)/2×1.5 = 3046,
  224+3 = 227 → the saved rest capsule top-left is unchanged.
- Found and fixed during this probe: measuring the hover panel while
  `IsVisible=false` returned an empty size (hover target == rest). The measure
  now shows `HoverPanel` for the single synchronous measure and restores it.

## Animation timing probe (debug hook, removed before commit)

Simulated hover-enter on the loaded window; tick intervals logged for the whole
expand morph:

```
morph frames=27 avg=18.6ms max=30.0ms
```

~54 fps average, one 30 ms frame; the window no longer resizes/moves per frame
and the region is only cleared at start / applied at settle, so frames are one
layout + paint of the island Border.

## Not re-verified visually

- Screenshots/interactive cursor checks were stopped at the user's request
  (they were using the computer). The hover feel (expand/collapse, corners
  click-through at rest) should be eyeballed once; region logic is the same
  `ApplyRoundedRect` math with the island offset inside the envelope.
