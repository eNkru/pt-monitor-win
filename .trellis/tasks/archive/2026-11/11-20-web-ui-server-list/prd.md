# Widgets: open any configured server's web UI from the menu

## Goal

With more than one server configured (e.g. qBittorrent + Transmission), the
right-click menu on the desktop widget and the floating chip only offered the
**first** server's web UI. Replace that single item with an **Open web UI**
submenu listing every enabled server, so each server's web UI is one click
away.

## Requirements

1. The right-click menu on both the desktop widget and the floating speed chip
   shows a single **Open web UI** entry whose submenu has one item per enabled
   server, in the order the servers appear in Preferences.
2. Each submenu item opens **that server's** web UI in the default browser,
   using the URL the model owns (`ServerConfig.WebUiUri`): `http://host:port/`
   for qBittorrent, `http://host:port/transmission/web/` for Transmission.
3. Labels use the server's display name (falling back to the kind name), so a
   user-named server reads exactly as it does in Preferences.
4. With no enabled server the parent item is disabled; it never opens an empty
   submenu.
5. Disabled servers are not listed, matching the panel, which only shows
   enabled servers.
6. The submenu follows configuration changes and language changes without a
   restart: adding/removing/renaming a server is visible the next time the
   menu opens.
7. The submenu title and behaviour are identical on both surfaces; a shared
   helper owns the construction so the two windows cannot drift.
8. Double-click on either surface keeps opening the first enabled server's web
   UI (unchanged).

## Constraints

- No new binding, XAML structure change, or per-window menu code: the menus are
  already built in code-behind, which is the documented exception for dynamic
  context menus.
- New user-facing text goes through `L10n` with an English key and a zh-Hans
  value; per-server names stay untranslated configuration data.
- No `Core` change and no new persisted state.

## Acceptance Criteria

- [x] Desktop widget right-click → **Open web UI** lists both configured
      servers; each item opens the matching server's web UI.
- [x] Floating chip right-click shows the same submenu.
- [x] With one server the submenu has one item; with none the parent is
      disabled.
- [x] Renaming or enabling/disabling a server in Preferences changes the menu
      without restarting the agent.
- [x] Chinese UI reads `打开网页界面` with untouched server names.
- [x] `dotnet build` succeeds and the 156 Core tests pass.
- [x] README's widget and chip sections describe the submenu.
