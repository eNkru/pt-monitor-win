# Establish shared UI visual system

## Goal
Create the shared visual foundation used by every PT Monitor window before surface-specific redesigns begin.

## Scope
- Decide light/dark theme behavior and semantic colors.
- Define reusable typography, spacing, corner radius, border, surface and control-state styles in the existing Avalonia style approach.
- Apply the foundation without changing monitoring behavior or window lifecycle.
- Preserve localization and compiled-binding conventions.

## Acceptance criteria
- [ ] Main panel, floating surfaces, Preferences and editor have a documented common visual direction.
- [ ] Shared styles cover primary/secondary text, surfaces, borders, accent, danger, hover, pressed, disabled, selected and focus states.
- [ ] No important text relies on opacity alone for legibility.
- [ ] English/Chinese strings and existing behavior remain unchanged.
- [ ] Build and relevant manual UI checks pass at 100/150/200% scaling.

## Dependency
This task must be completed before the other redesign tasks.