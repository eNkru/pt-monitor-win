# Verification — chip hover stability + fixed rest width

## Automated gates

- `dotnet build -c Release` — succeeded.
- `dotnet run --project src/PTMonitor.Cli -c Release -- --selftest` — OK (700 checks).
- `dotnet test tests/PTMonitor.Core.Tests -c Release` — 156/156 passed.
- Startup 30 s: process alive, clean `ptmonitor.log`.

## Live Windows measurement (DPI-aware rect sampling @ 150 %)

Temporary local-only debug hook forced Numbers mode for the test (removed before
commit; nothing persisted to settings).

**Rest width constant while rates update** — sampled chip rect every 100 ms for
12 s (~6 poll cycles, rates changed between `0 B/s`, `16.0`, `40.0 KB/s`):

```
192x124 @ 3185,227  ×120 samples   (single size, no geometry animation)
```

**Hover stable while moving the pointer inside** — moved to chip centre, waited
for settle, then 45 pointer moves across text/arrow/padding/divider positions:

```
hover settled 471x239 @ left 3046
during 45 inside moves: 471x239 ×45   (no collapse, no re-expansion, no jitter)
```

**Leave collapses after grace, flat spring:**

```
1 ms   471x239
75 ms  471x239
137 ms 471x239     <- 150 ms grace timer
198 ms 431x228     <- collapse started
259 ms 270x167
321 ms 227x146
383 ms 202x132
445 ms 197x128     <- approaches 192x124 rest, no overshoot
```

History: before the fix the same sampling showed hover settling at `269x167`
(mid-collapse) and sizes bouncing between `414x206` and `478x243`, and rest
width changed with the rate text. The first attempt (guard using
`Chip.IsPointerOver`) still flickered because Avalonia's pointer-over goes stale
when the window morphs under a stationary cursor; the OS-cursor rect check plus
the grace timer fixed it.

## Not verified

- Off-Windows fallback uses `Chip.IsPointerOver` (not exercised here).
- Graph-mode hover is disabled by design; Numbers→Graph morph not re-sampled.
