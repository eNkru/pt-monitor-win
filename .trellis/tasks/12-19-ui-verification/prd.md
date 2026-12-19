# Verify UI accessibility and consistency

## Goal
Perform the final cross-window validation after the visual-system and surface tasks are complete.

## Scope
- Verify all windows in light/dark themes, English/Chinese, 100/150/200% scaling and a smaller work area.
- Check keyboard navigation, focus visibility, control states, tooltips and accessible names.
- Check floating surfaces over varied wallpapers and all gestures.
- Run build, tests, CLI selftest and manual lifecycle checks.
- Record screenshots and any remaining defects or deferred design choices.

## Acceptance criteria
- [ ] All five UI surfaces have been checked in the agreed matrix.
- [ ] No critical clipping, contrast, focus or localization defect remains.
- [ ] Existing tray/polling/persistence behavior passes regression checks.
- [ ] Verification notes and screenshots are recorded in the task.
- [ ] Any deferred issue has a follow-up task or explicit rationale.

## Dependency
Run last, after all other child tasks.