# Fix chip hover flicker and rest width jitter

## Goal

Stabilize the floating chip: debounce hover exit so morphing under the pointer cannot flicker, and size the rest capsule for the widest rate form so value updates never resize the window.

## Requirements

- **R1 — Hover must not shake / flicker.** While the pointer moves inside the chip or rests anywhere on it, the expanded state stays stable. Leaving the chip collapses only after a short grace period (~150 ms) that is cancelled if the pointer is still/again over the chip. Transient pointer exits caused by the window resizing/repositioning under the cursor during the spring morph must never collapse the chip.
- **R2 — Rest width independent of live values.** Numbers rest capsule size is computed from the widest possible rate form (value `1023` + unit `B/s`), not the current text. Rate updates from polling never change the window width or trigger geometry animation. Height is fixed by the two rows.
- **R3 — Hover geometry stable.** Server-rate updates while hovered update only the text inside the hover panel; they must not re-target width every poll. Hover width is measured once on enter (with the hint line + current server lines, clamped ≤ 360).
- **R4 — Keep** the spring morph (width leads, height lags, overshoot on expand, flat collapse), centered horizontal anchor, region per frame, drag/double-click/right-click gestures, graph mode (340×138, smooth curves, dashed upload).

## Acceptance criteria

- [x] Moving the pointer repeatedly across the chip (text, padding, arrows) and holding it steady keeps the hover card expanded without oscillation.
- [x] Leaving the chip collapses it after the grace period with the existing flat spring.
- [x] With Numbers mode active, the window rectangle stays constant while rates update over several poll cycles (e.g. `0 B/s` ↔ `40.0 KB/s`).
- [x] Hover card width does not change when server rates tick; it still fits the hint and server lines (clamped).
- [x] Build, selftest, Core tests pass; live rect sampling on Windows confirms both invariants.
