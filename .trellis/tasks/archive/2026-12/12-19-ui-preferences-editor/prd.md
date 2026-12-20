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
- [x] Settings are grouped with clear section labels (Servers, Updates, Displays, Panel, General; editor Connection and Credentials).
- [x] Windows are resizable with minimum sizes; content scrolls, endpoint/name fields trim instead of taking unbounded width, and endpoint tooltip exposes the full value.
- [x] Primary actions remain text-labelled and existing tab order follows the updated visual order.
- [x] Test, validation, save and cancel handlers/semantics are unchanged.
- [ ] Actual layout, keyboard focus visibility and long-text behavior confirmed in English/Chinese at 100/150/200% scaling and on a smaller work area — deferred to `12-19-ui-verification`.

## Dependency
Start after `12-19-ui-visual-system`. Final rendered UI matrix is completed by `12-19-ui-verification`.