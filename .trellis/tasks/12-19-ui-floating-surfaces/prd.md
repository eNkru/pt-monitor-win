# Modernize floating surfaces

## Goal
Make the floating speed window and desktop widget readable, intentional and discoverable while preserving their desktop-specific behavior.

## Scope
- Reassess size, typography, contrast and information density.
- Improve discoverability of drag, right-click and double-click actions.
- Evaluate the chip number/graph modes and desktop widget overlay over varied wallpapers.
- Preserve rounded-corner hit testing, desktop pinning, position persistence and non-activation.

## Acceptance criteria
- [ ] Rates are readable at normal viewing distance and 100/150/200% scaling.
- [ ] The surfaces have clear but unobtrusive interaction affordances.
- [ ] Contrast remains reliable over light, dark and detailed wallpapers.
- [ ] Drag, context menu, double-click, lock and hide behavior remain correct.
- [ ] No click-through, DPI or transparent-corner regression is introduced.

## Dependency
Start after `12-19-ui-visual-system`.