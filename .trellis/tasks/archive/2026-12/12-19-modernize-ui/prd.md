# Modernize PT Monitor UI

## Goal

Implement the prioritized UI/UX improvements identified in `.trellis/tasks/12-19-review-ui-ux/review-report.md`, using current mainstream Windows desktop usability patterns without preserving the existing visual style by default.

## Scope

The work is split into independently verifiable child tasks. Execute them in the listed order unless a later task is intentionally deferred.

1. Establish a shared visual system and theme direction.
2. Modernize the main panel.
3. Modernize the floating speed window and desktop widget.
4. Modernize Preferences and server editor windows.
5. Perform cross-window accessibility, DPI, localization, and visual consistency verification.

## Constraints

- Preserve tray-only lifecycle and existing monitoring behavior.
- Preserve existing data semantics, polling, settings persistence, and server actions unless a child task explicitly requires a UI interaction change.
- No new UI framework or package unless separately approved.
- Validate English and Simplified Chinese, light/dark system themes, and 100/150/200% Windows scaling.

## Acceptance criteria

- [x] Each child task has a focused PRD and independently testable acceptance criteria.
- [x] All reviewed windows share an intentional visual language.
- [x] Floating surfaces remain readable and usable over real desktop backgrounds.
- [x] Configuration windows handle long content and common DPI settings without avoidable clipping.
- [x] Keyboard focus, hover, pressed, disabled, selected and tooltip states are usable.
- [x] Existing tray, polling, persistence and localization behavior remains intact.
- [x] Cross-window verification is recorded before this parent task is archived.

## Out of scope

- Changing the product's monitoring/domain behavior.
- Replacing Avalonia or introducing a large component library.
- Implementing every subjective design suggestion without validating it against usability goals.

## Completion note

All five child tasks were completed and archived earlier. The shared visual
language was subsequently superseded and unified by the Shima-inspired paper +
island redesign (PR #26, `docs/ui-design.md`), which also covered the settings
window, server editor, context menus and the floating surfaces.
