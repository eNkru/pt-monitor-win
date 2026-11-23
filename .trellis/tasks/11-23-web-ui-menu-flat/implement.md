# Implementation plan — flatten the web-UI entries

## Shape of the change

Delete the container-mutating helper. The bug existed because
`WebConsoleMenu.Fill(MenuItem parent)` **mutated a parent that also had a
`Click` handler**; a bubbling `Click` therefore ran two actions. The fix makes
the broken shape unexpressible:

```csharp
// before — the caller hands over a container that can carry its own Click
WebConsoleMenu.Fill(_openWebConsoleItem);

// after — a pure builder; there is no parent to attach anything to
IReadOnlyList<MenuItem> entries = WebConsoleMenu.Build();
```

## Ordered checklist

1. **`Services/WebConsoleMenu.cs` — rewrite as a builder.**
   - `public static IReadOnlyList<MenuItem> Build()`.
   - One `MenuItem` per **enabled** server, Preferences order, header =
     `server.DisplayName`, `Click` → `AppServices.Instance.OpenServerWebConsole(server)`
     followed by `e.Handled = true` (defensive: keeps the entry inert if it is
     ever nested under a container with a handler again).
   - `IsEnabled` of each entry is left `true`; with no servers the result is an
     empty list (the caller shows no server entries at all).
   - Class comment records the reason the builder takes no container:
     `MenuItem.Click` bubbles, and a parent handler would fire on every child
     click — that is the bug this replaced.
2. **`Views/FloatingSpeedWindow.axaml.cs`.**
   - Delete `_openWebConsoleItem` and its `Click += OpenFirstServerWebConsole`.
   - `RefreshMenu()` rebuilds the whole `ContextMenu.ItemsSource`:
     `WebConsoleMenu.Build()` then `_hideItem`, a separator, `_quitItem`. The
     separator is added only when the build returned at least one entry — see
     PRD requirement 5.
   - Keep the tooltip and double-click path (`OpenFirstServerWebConsole`)
     untouched — `OnPointerPressed`/`IsDoubleClick` are not part of this change.
3. **`Views/DesktopWidgetWindow.axaml.cs`.**
   - Same deletion; `RefreshMenu()` rebuilds `Card.ContextMenu.ItemsSource` as
     `Build()` then `_lockItem`, `_hideItem`, a separator, `_quitItem`, the
     separator again conditional on a non-empty build.
   - `_lockItem`/`_hideItem`/`_quitItem` stay fields (they are reused across
     refreshes and re-localized); only the collection is replaced.
4. **`Services/L10n.cs`.** Drop the now-unused `"Open web UI"` key
   (`打开网页界面`). `"Open %@ web UI"` stays — the panel row tooltip uses it.
   Grep for other references before deleting.
5. **`Services/AppServices.cs`.** Keep `OpenFirstServerWebConsole()` (double
   click) but move/trim its doc comment: it is no longer a menu target. Do not
   keep a menu-only sibling.
6. **Regression guard.** `tests/PTMonitor.Core.Tests` is Core-only by spec
   (`PTMonitor.Core` stays UI-free), so the guard is structural, not a
   headless-Avalonia test:
   - the builder returns items and cannot receive a container;
   - neither window registers a `Click` handler on a server-holding parent —
     verified by review + a grep in the check step
     (`grep -n "OpenFirstServerWebConsole" src/PTMonitor.App/Views/*.cs` must
     only show the double-click paths).
7. **Docs.**
   - `README.md`: chip right-click and widget right-click bullets — flat list of
     servers instead of "a submenu with one entry per configured server";
     double-click still names the first enabled server without referring to
     "the first entry of the submenu".
   - `.trellis/spec/frontend/lifecycle-and-tray.md`: the show/hide table rows
     (59–60), the chip gesture paragraph (173), the widget gesture paragraph
     (271–272).
   - `.trellis/spec/frontend/component-guidelines.md` (~111): the shared-builder
     example now flat, plus the bubbling rule — "a `MenuItem` handler on a
     container fires for its children's clicks; never put an action on a
     parent".

## Validation

```bash
./scripts/build.sh --skip-zip           # restore → build → selftest → test
# or, on PATH:
dotnet build -c Release
dotnet run --project src/PTMonitor.Cli -- --selftest
dotnet test
grep -rn "OpenFirstServerWebConsole\|WebConsoleMenu" src/PTMonitor.App/
```

Manual check on Windows (the real proof — the failure was in a popup's visual
tree, which only a compositor reproduces):

1. Two servers enabled (QB `192.168.20.7:8085`, TR `192.168.20.7:9091`, zh UI).
2. Right-click the chip → `QB` and `TR` are top-level rows, no chevron, order
   matches Preferences.
3. Click `TR` → exactly one new tab, `.../9091/transmission/web/`.
4. Click `QB` → exactly one new tab (not two), `.../8085/`.
5. Same for the desktop widget.
6. Disable TR in Preferences → reopen the menu → only `QB`; re-enable → both
   return, no restart.
7. Double-click either surface → first enabled server still opens.

## Review gates

- After step 1–3: build + selftest green before touching docs.
- After docs: re-read README chip/widget sections against the shipped menu.
- Rollback point: the change is 3 source files + docs; `git checkout` those
  paths. No state, no migration, nothing persisted.
