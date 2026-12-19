# Modernize floating surfaces

## Goal
Make the floating speed window and desktop widget readable, intentional and discoverable while preserving their desktop-specific behavior.

## Scope
- Reassess size, typography, contrast and information density.
- Improve discoverability of drag, right-click and double-click actions.
- Evaluate the chip number/graph modes and desktop widget overlay over varied wallpapers.
- Preserve rounded-corner hit testing, desktop pinning, position persistence and non-activation.

## Acceptance criteria
- [x] Rates use larger chip/widget typography and the chip body is enlarged for glanceability; 100/150/200% visual matrix remains for the final verification task.
- [x] Floating surfaces explain drag, right-click and double-click through localized tooltips.
- [x] Desktop widget now uses a rounded translucent dark surface for more predictable wallpaper contrast; varied-wallpaper visual check remains for the final verification task.
- [x] Existing drag, context menu, double-click, lock and hide code paths were preserved.
- [x] Rounded-corner shaping, DPI placement, desktop pinning and non-activation code paths were preserved.

## Dependency
Start after `12-19-ui-visual-system`.