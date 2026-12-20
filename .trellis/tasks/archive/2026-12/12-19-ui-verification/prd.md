# Verify UI accessibility and consistency

## Goal
Perform the final **source-code and automated** cross-window verification after the UI modernization tasks. This pass does not claim rendered Windows UI or manual accessibility validation.

## Scope
- Inspect all five surfaces' XAML/code-behind for layout constraints, wrapping, focus affordances, accessible names, localization wiring, scaling logic and lifecycle preservation.
- Run Release build, Core tests, CLI selftest and diff checks.
- Record findings and clearly identify runtime-only validation deferred for later.

## Acceptance criteria
- [x] All five UI surfaces have been source-reviewed against frontend specs and their task contracts.
- [x] No critical issue was confirmed by source review or automated checks; runtime layout/contrast/focus issues are explicitly not ruled out.
- [x] Existing tray/polling/persistence/quit code paths were reviewed; automated Core and CLI checks pass.
- [x] Verification notes record commands, outcomes, environment and limitations.
- [x] Deferred runtime validation and potential follow-up accessibility concern are stated with rationale.
- [ ] Real Windows theme, locale, DPI, wallpaper, keyboard/focus and lifecycle matrix — explicitly out of this code-only pass and still deferred.

## Dependency
Run last, after all other child tasks.