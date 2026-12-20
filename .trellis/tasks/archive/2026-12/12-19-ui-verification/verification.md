# UI verification — source and automated checks

## Scope and environment

This pass was requested as **code-only verification**. No real-window or screenshot evidence is used to claim UI rendering, focus, clipping, theme contrast, localization appearance, or gesture success.

- OS: Windows 10.0.26300
- Primary display: 2560 × 1440; work area 2512 × 1440
- Registry `AppliedDPI`: 144 (150% scaling)
- Build: current `main` tree at the time of verification; latest merged UI changes include PRs #21–#24
- Theme and app language at runtime: not captured

## Static review results

### Main panel (`MainPanelWindow`)

- Compiled binding type exists on the Window and all templates.
- Torrent details and error messages use wrapping/ellipsis; list scrolling is capped.
- Escape and deactivation hide the panel; the freshness timer is stopped on hide/close.
- Web UI button has tooltip plus `AutomationProperties.Name`; row expansion remains pointer-wired and is **not shown by source alone to be keyboard-operable**. This is a follow-up accessibility risk, not asserted as a runtime failure.
- Filter radios and web link have focus-visible style definitions. Whether these selectors render as expected needs runtime keyboard testing.

### Floating speed window

- Chip body is 96 × 68, opaque, rounded, with transparent corners and a Win32 region for click-through hit testing.
- Number and graph labels have larger font sizes than before; tooltip explains drag, right-click and double-click.
- Position, display mode, save/restore and server menu paths remain in existing code. `ScalingChanged` reapplies the region.
- No evidence from this code-only pass verifies actual click-through, drag, hover tooltip, or rate clipping across DPI levels.

### Desktop widget

- 300 × 176 window uses transparent per-pixel alpha with a rounded translucent dark surface, border and shadow.
- Placement/clamping uses `RenderScaling`; desktop pin and non-activation code remain intact.
- Position lock, hidden hover header, context menu and double-click handlers remain present.
- Contrast over varied wallpaper and hover/gesture behavior require runtime testing.

### Preferences

- Resizable with minimum dimensions and scrollable content; settings have named sections.
- Server rows show ellipsized names/endpoints and expose the endpoint in a tooltip.
- Localization labels are assigned from `L10n` in `ApplyLocalization`.
- At a 480 px minimum width, the server row still allocates space for checkbox, text and two action buttons. Actual narrow-width fit is unverified; check with long Simplified Chinese and hostnames in the Windows matrix.

### Server editor

- Resizable with `MinWidth=420`, `MaxHeight=760`; scroll viewer keeps long notices from forcing the action row offscreen.
- Connection and Credentials have section labels; labels and host watermark remain present.
- Existing Test/Save/Cancel handlers and secret-store flow are unchanged.
- Keyboard focus order, long localized warning layout and button visibility at the minimum width are not runtime-verified.

### Localization and themes

- New section/tool-tip strings have Chinese entries in `Services/L10n.cs`.
- OS theme remains `RequestedThemeVariant="Default"`; the application also contains explicitly dark card/panel surfaces. Static inspection cannot establish the final contrast or consistency in either actual OS theme.
- A repository string table can be checked for entries, but that does not prove rendered text fits in the UI.

## Automated checks

Commands run from the repo root:

```text
dotnet build -c Release
  Passed: 0 errors. 4 existing warnings:
  - CS8602 in Core/Store/MonitorStore.cs
  - CA1416 in Core/Store/SecretStore.cs (two diagnostics)
  - AVLN3001 for ServerEditorWindow.axaml

dotnet test tests/PTMonitor.Core.Tests -c Release --no-build
  Passed: 156 / 156

dotnet run --project src/PTMonitor.Cli -c Release --no-build -- --selftest
  Passed: 700 checks

git diff --check
  Passed (Git reports only the expected LF→CRLF working-copy notices on two XAML files).
```

## Matrix status

| Area | Source review | Automated | Windows runtime matrix |
|---|---:|---:|---:|
| Main panel | Done | Build | Not run |
| Floating speed window | Done | Build | Not run |
| Desktop widget | Done | Build | Not run |
| Preferences | Done | Build | Not run |
| Server editor | Done | Build | Not run |
| English / Simplified Chinese visual fit | Static keys checked | Build | Not run |
| Light / dark theme contrast | Static declarations checked | Build | Not run |
| 100 / 150 / 200% scaling | Static scaling paths inspected | Build | Only current machine reports 150%; visual matrix not run |
| Keyboard/focus/accessible names | Static handlers and style declarations inspected | Build | Not run |
| Wallpapers / click-through / gestures | Static code paths inspected | Build | Not run |
| Tray, persistence, polling and clean quit | Static code paths inspected | Core suite and selftest | Manual lifecycle not run |

## Deferred items and severity

No critical issue was confirmed by source review or the automated checks. Because the manual matrix was not run, this does **not** mean there is no runtime UI defect.

The full matrix is explicitly retained in the parent task's final verification child scope and should be completed when the Windows desktop can be inspected without obscuring or disrupting the user's current foreground work. If this dedicated task is being closed now under the code-only scope, the unsatisfied manual acceptance criteria must remain marked as deferred rather than reported as passed.

Potential accessibility follow-up: main panel torrent rows expand only from `PointerPressed`; current source does not define a keyboard-focusable row control. If keyboard-only users need to expand rows, create a focused follow-up to expose an accessible action while preserving nested Web UI button behavior.
