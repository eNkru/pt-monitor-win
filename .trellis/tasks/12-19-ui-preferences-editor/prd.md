# Modernize Preferences and server editor

## Goal
Make configuration windows easier to scan, resize, operate and understand for real-world server lists and long messages.

## Scope
- Group Preferences into clear sections.
- Improve server row layout and secondary actions for long names/endpoints and multiple servers.
- Reassess fixed dimensions and resizing behavior.
- Improve server editor form hierarchy, validation notices, security warnings and action placement.
- Preserve save/test/cancel semantics and DPAPI-backed credential handling.

## Acceptance criteria
- [ ] Settings are grouped with clear labels and explanations.
- [ ] Long localized text, long hostnames and multiple rows do not cause avoidable clipping.
- [ ] Keyboard tab order, focus states and primary/secondary actions are clear.
- [ ] Test, validation, save and cancel behavior is unchanged.
- [ ] Layout works at 100/150/200% scaling and on a smaller work area.

## Dependency
Start after `12-19-ui-visual-system`.