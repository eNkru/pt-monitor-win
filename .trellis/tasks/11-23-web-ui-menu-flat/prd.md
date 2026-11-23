# Widget menus: flatten the web-UI entries and drop the parent Click handler

## Problem

`MenuItem.Click` in Avalonia 11.3.2 is a **bubbling** routed event
(`MenuConfig.ClickEvent.RoutingStrategies = Bubble`, verified against the
shipped package). The per-server entries of the *Open web UI* submenu are
logical children of the parent `MenuItem`, so the parent's own `Click` handler
ran on every child click — after the child's handler:

| clicked | handlers that ran | result |
|---|---|---|
| `TR` | `TR` entry → `PARENT` handler | opens **TR** *and* the first enabled server (**QB**) |
| `QB` | `QB` entry → `PARENT` handler | opens **QB twice** |

Observed by the developer as "whatever I click it opens an additional qB".
Reproduced headlessly with Avalonia 11.3.2 using the real menu shape:

```
click TR entry:
   TR entry -> opens TR
   PARENT handler -> opens first server (QB)
```

The URL layer is **not** at fault: `ServerConfig.WebUiUri()` is correct and
covered by `--selftest` (`http://host:8085/` for qBittorrent,
`http://host:9091/transmission/web/` for Transmission).

## Requirements

1. Each configured server gets its **own top-level menu item** in the
   right-click menu of both the desktop widget and the floating chip. No
   *Open web UI* parent item, no submenu.
2. Items appear in Preferences order, **enabled servers only**, labelled with
   the server's display name. No section header or separator precedes them.
3. Clicking an entry opens **exactly one** URL: that server's `WebUiUri()`.
   No other server's web UI may be opened by the same click.
4. The parent `Click` handlers that called `OpenFirstServerWebConsole()`
   (`FloatingSpeedWindow.BuildMenu`, `DesktopWidgetWindow.BuildMenu`) are
   **deleted**, not left inert. The first enabled server is not a menu entry
   target any more — the documented double-click paths keep that behaviour.
5. The remaining items keep their order and meaning: `<server entries…>` /
   lock or unlock position (widget only) / hide / quit, with a separator
   between the server entries and the fixed items. The separator only exists
   when there is at least one server entry: with none, a divider at the top of
   the menu would separate nothing (the old disabled *Open web UI* parent
   always sat above it, which is why this case did not arise before).
6. Double-click on either surface still opens the first enabled server's web
   UI (`OpenFirstServerWebConsole`), unchanged.
7. The list follows configuration and language changes without a restart:
   adding, removing, renaming, enabling or disabling a server is reflected the
   next time the menu opens, and Chinese replaces the labels.
8. The shared builder keeps owning the construction so the two surfaces cannot
   drift (`Services/WebConsoleMenu.cs`, used by both windows).
9. A guard prevents the class of bug, not only this instance. `PTMonitor.Core.Tests`
   is UI-free by spec, so the guard is **structural**: the builder returns the
   entries and never receives a container (so no parent can carry a handler),
   and the entries stop their own click. A grep in the check step proves no
   window re-attaches a `Click` action to a server-holding container.

## Constraints

- No new `Core` API and no persistent state.
- No XAML structure change: the menus stay built in code-behind
  (`component-guidelines.md` — the documented exception for dynamic menus).
- Server names are configuration data and stay untranslated; only the fixed
  labels go through `L10n`.
- Removing the *Open web UI* parent drops its zh-Hans key (`打开网页界面`) if
  nothing else uses it — the key must not be left orphaned in `L10n`.
- README and `frontend/component-guidelines.md` must describe what ships.

## Acceptance Criteria

Verified in this session (`[x]`), or still needing a Windows run (`[ ]`).

- [x] Both menus list `QB`, `TR` as top-level items — no *Open web UI* parent
      and no chevron. `Build()` returns flat entries and both windows assign
      them to `ContextMenu.ItemsSource` directly; confirmed headlessly that the
      popup presenter shows them in order.
- [x] Clicking an entry runs **only** that entry's action: the old shape fired
      `TR` + `PARENT` (opening QB too), the new shape fires `TR` once. Verified
      headlessly with the real popup tree; the actual browser tabs need a
      Windows run.
- [x] `QB` opens once, not twice (same mechanism — the parent handler is the
      only thing that ever duplicated it, and it is deleted).
- [x] Both surfaces behave identically: one shared builder, both call sites
      traced.
- [x] One enabled server → one entry; none → no server entry, no leading
      separator, and lock/hide/quit still work.
- [x] Double-click on both surfaces still opens the first enabled server
      (`OpenFirstServerWebConsole` untouched, reached only from the two
      double-click paths).
- [x] Rename / enable / disable / language change reaches `RefreshMenu()` on the
      next open without a restart (traced through `OnSettingsChanged` →
      `RefreshLocalization`).
- [x] The structural guard holds: no `Click` action on a menu parent, `Build()`
      takes no container, entries set `e.Handled`. No committed test by design
      (`PTMonitor.Core.Tests` is UI-free).
- [x] `dotnet build -c Release` (0 warnings, 0 errors), `--selftest`
      (700 checks), `dotnet test` (156 passed).
- [x] README's chip and widget sections and both frontend spec files describe
      the flat menu.
- [ ] Windows smoke test: open each menu with two servers, click both entries,
      confirm one tab each and the right URL; check the Chinese labels.
