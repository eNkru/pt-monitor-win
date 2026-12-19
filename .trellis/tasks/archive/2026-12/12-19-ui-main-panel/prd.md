# Modernize main panel

## Goal
Improve the tray panel's hierarchy, readability and interaction clarity using the shared visual system.

## Scope
- Refine header, aggregate stats, filters, server sections, torrent rows and footer actions.
- Make row expansion and the web UI action discoverable and keyboard/focus friendly.
- Improve empty, loading, offline and error states.
- Keep the panel compact and tray-anchored.

## Acceptance criteria
- [ ] Information hierarchy is clear at a glance.
- [ ] Interactive rows, filters, buttons and focus states are visibly understandable.
- [ ] Long torrent names, errors and Chinese text wrap without avoidable clipping.
- [ ] Empty, single-server, offline and multi-server states remain usable.
- [ ] Existing panel actions and polling behavior are unchanged.

## Dependency
Start after `12-19-ui-visual-system`.