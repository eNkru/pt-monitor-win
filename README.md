# PTMonitor (Windows)

[![Build & Package](https://github.com/eNkru/pt-monitor-win/actions/workflows/build.yml/badge.svg)](https://github.com/eNkru/pt-monitor-win/actions/workflows/build.yml)

A Windows **system tray app** for watching private tracker (PT) torrent clients:
**qBittorrent** and **Transmission**. It lives in the notification area, polls
your servers on a fixed interval, and shows a dropdown panel with one section
per server: per-torrent name, progress, speeds, and ETA.

This is the Windows port of the macOS menu bar app `pt-monitor` — same
architecture, same behaviours, same built-in check suite, written in
C# / .NET 8 / Avalonia instead of Swift / SwiftUI / AppKit.

- **Read-only by design.** The app only ever polls. It never adds, removes,
  pauses, or edits anything on your server.
- **No telemetry, no accounts, no network calls except to your own servers.**

---

## Table of contents

- [Features](#features)
- [Requirements](#requirements)
- [Quick start (no build needed)](#quick-start-no-build-needed)
- [Using the app](#using-the-app)
- [UI design system](#ui-design-system)
- [Building from source](#building-from-source)
- [Command line (no GUI)](#command-line-no-gui)
- [Data, settings and secrets](#data-settings-and-secrets)
- [Architecture](#architecture)
- [Project layout](#project-layout)
- [Behaviour reference](#behaviour-reference)
- [Testing](#testing)
- [Continuous integration & releases](#continuous-integration--releases)
- [Troubleshooting](#troubleshooting)
- [Known limitations & roadmap](#known-limitations--roadmap)
- [Porting notes (macOS → Windows)](#porting-notes-macos--windows)
- [Contributing](#contributing)
- [License](#license)

---

## Features

- **Tray agent** — no window at launch. The tray icon is the only persistent UI:
  - one flat mark (a down arrow over a bar) knocked out of a bright rounded
    tile — the same in the light and the dark theme,
  - idle — the mark dimmed,
  - actively transferring — the mark at full brightness,
  - every enabled server failing — the arrow in red.
  - The tooltip carries live `↓ / ↑` speeds (toggleable).
- **Floating speed chip (opt-in)** — a compact always-on-top **island capsule**
  (pure black, hairline edge, no bezel), either numbers (`↓ / ↑`) or a rolling
  two-colour graph (green download, orange upload). Hovering expands the capsule
  to show each enabled server's rates and the gesture hint. It can be dragged
  anywhere and the position is remembered across restarts; double-click it to
  open the server's web console in the default browser. Off by default; enable
  it from the tray menu or Preferences.
- **Desktop widget (opt-in)** — a readout in the same black island material
  that lives on the Windows desktop, *behind* every application window: it
  survives **Win+D** and never steals the keyboard focus. It shows the aggregate
  `↓ / ↑` rates, the same rolling graph and a status pill (a dot plus
  `N active`, or `N/M online` when a server is unreachable). Drag it anywhere
  (the position is remembered), or **lock** it so it cannot be moved by
  accident. Off by default; enable it from the tray menu or Preferences.
- **Multiple servers** — any number of qBittorrent WebUI or Transmission RPC
  endpoints, mixed freely. Each gets its own section in the dropdown panel.
- **Per-torrent rows** — name, full-width progress bar, percentage, speeds + ETA,
  and the PT site label. Fixed sort order (downloading → seeding → rest, each by
  down speed, then name); there is deliberately no sort UI.
- **Expandable rows** — click a torrent to expand an inset detail block with
  size, share ratio, seeds/leechers, tracker status, category, and the client's
  own error text. Only fields the server actually reported are shown — never a
  fabricated zero or dash.
- **List filter** — All / ↓ Down / ↑ Up / Active, driven by *live traffic*
  rather than state names (a stalled torrent that still trickles counts as
  downloading). Display-only: switching never rebuilds a poller.
- **Open the web UI from a row** — the trailing `↗` opens *that row's server's*
  own web UI in the default browser, for the things the panel does not do
  (rename, files, peers, categories). No deep link exists in either client, and
  no request leaves the app — your browser brings its own session.
- **Resilient polling** — one independent loop per enabled server, so a slow or
  hanging server cannot delay the others.
  - transient failures (DNS, refused, timeout) retry at the normal interval;
  - **credential failures back off for 10 minutes**;
  - **bans back off for 15 minutes**.
  
  This matters: qBittorrent bans an IP after 5 failed logins and does not
  time-limit the counter, so a 2-second poll timer turns one typo into a
  one-hour ban. Backoff never shortens a longer user-configured interval.
- **Passwords never in the settings file** — they live in `secrets.dat`,
  encrypted per Windows user with **DPAPI** (`CurrentUser` scope).
- **HTTPS by default** — new servers start with TLS on, with a plaintext warning
  when it is turned off, and an opt-in "allow self-signed certificate" toggle that
  reports the certificate it accepted.
- **Bilingual** — English and Simplified Chinese, switchable in Preferences and
  applied immediately (no restart, unlike the macOS original).
- **Self-contained build** — a single `PTMonitor.exe`, published for both
  **x64 and ARM64** Windows; no .NET runtime install required on the target
  machine.

---

## Requirements

| | |
|---|---|
| **To run** | Windows 10 (1607+) or Windows 11, x64 or ARM64. Nothing else — the published build is self-contained. |
| **To build** | [.NET SDK 8.0](https://dotnet.microsoft.com/download/dotnet/8.0) (8.0.x is what CI uses). |
| **To build** (optional) | Node.js 18+ — only for the stub test server. |
| **To build the installer** (optional) | [Inno Setup 6.3+](https://jrsoftware.org/isdl.php) on Windows — only for the `setup.exe` step; `-SkipInstaller` builds without it, and CI's runner image already ships it. |
| **IDE** (optional) | Visual Studio 2022 (17.8+) or JetBrains Rider. |

The app targets `net8.0` and uses **Avalonia 11.3.2** for the UI. It builds and
runs on Windows, and also builds/runs on Linux and macOS for development
(Avalonia is cross-platform), though only Windows is a supported target.

---

## Quick start (no build needed)

Everything is on the [Releases](https://github.com/eNkru/pt-monitor-win/releases)
page. Take the `win-x64` build, or `win-arm64` on an ARM64 Windows machine (both
installers work there — `win-x64` runs under Windows' x64 emulation, `win-arm64`
is native; the installers declare `x64compatible` and `arm64` respectively). The
latest CI run exposes the same files as the `PTMonitor-win-x64`,
`PTMonitor-win-arm64` and `PTMonitor-release` workflow artifacts. Stable builds
are the entries **without** a Pre-release badge; anything named
`branch-build/…` is an unreviewed branch snapshot.

### Installer (recommended)

1. Download `PTMonitor-<version>-win-x64-setup.exe` (or
   `PTMonitor-<version>-win-arm64-setup.exe`).
2. Run it. Setup asks who the install is for — **Install for me only** (the
   default: no administrator prompt, files in
   `%LOCALAPPDATA%\Programs\PTMonitor`, a **PTMonitor** shortcut in your own
   Start Menu) or **Install for all users** (one UAC prompt, files in
   `%ProgramFiles%\PTMonitor`, a shortcut every user sees). Silent installs
   choose the same way: `/VERYSILENT /CURRENTUSER` or `/VERYSILENT /ALLUSERS`.
3. Launch **PTMonitor** from the Start Menu. **Preferences open automatically on
   first launch.**
4. Add a server, hit **Test Connection**, then **Save**.
5. Close Preferences — the app is now in your tray, polling.

**Upgrades** replace the previous version in place and keep the same install
mode: Setup detects the existing install, does not ask again, and leaves exactly
one entry in Settings → Apps. To switch between per-user and per-machine,
uninstall and then install again — Setup never offers the switch on an existing
install.

**Uninstall** from **Settings → Apps → Installed apps** (or *Apps & features*):
the program files and the Start Menu shortcut go, **`%APPDATA%\PTMonitor\` —
your server list and DPAPI secrets — stays**, so a reinstall brings your servers
back. Delete that folder yourself to remove everything. A per-machine install is
listed for every user; a per-user install only for the user who installed it.

**Settings stay per-user in both modes.** `%APPDATA%\PTMonitor\` is per Windows
account, so "install for all users" only changes where the exe lives: each user
gets their own server list on first launch.

### Portable zip

1. Download `PTMonitor-<version>-win-x64.zip` (or `…-win-arm64.zip`).
2. Unzip it anywhere you like — a conventional spot for a per-user single-file
   app is `%LOCALAPPDATA%\PTMonitor` (no admin rights needed), e.g.
   `C:\Tools\PTMonitor\`.
3. Run `PTMonitor.exe`. **Preferences open automatically on first launch.**
4. Add a server, hit **Test Connection**, then **Save**.
5. Close Preferences — the app is now in your tray, polling.

The app itself writes nothing outside `%APPDATA%\PTMonitor\`; the installer adds
only its files, the Start Menu shortcut and the Installed-apps entry. With the
zip, uninstall is: quit from the tray menu, delete the exe, and delete that
folder if you want the settings gone too.

> **Tip:** because it is a single-file app, it self-extracts to a temp folder on
> first run. Running it from a local disk (`C:\…`) is noticeably faster than
> from a network share or a `\\wsl$` path. The installed copy behaves the same
> way (it unpacks under `%TEMP%`); the uninstaller does not remove that folder.

> **SmartScreen:** neither the setup exe nor the app exe is code-signed, so
> Windows may warn when you run the setup exe or start the installed app —
> unchanged from the zip. "More info" → "Run anyway", or check the download
> first (below).

### Verifying a download

The binaries are not code-signed, so a release ships two independent proofs of
what it is instead: a `SHA256SUMS.txt` next to the four artifacts (two zips, two
installers), and a GitHub build-provenance attestation for all four.

```bash
# provenance: proves the file came out of this repo's workflow, from that commit
gh attestation verify PTMonitor-1.0.0-win-x64-setup.exe --repo eNkru/pt-monitor-win

# checksum: proves the bytes you hold are the bytes that were released
sha256sum -c SHA256SUMS.txt
```

`gh` runs on Windows too, so both commands work from PowerShell. Without `gh`,
`Get-FileHash` does the checksum half — compare the printed hash with the
matching line of `SHA256SUMS.txt`:

```powershell
(Get-FileHash .\PTMonitor-1.0.0-win-x64-setup.exe -Algorithm SHA256).Hash.ToLowerInvariant()
```

If you built the app yourself, `scripts\build.ps1` (or `scripts/build.sh`)
writes the same `artifacts\SHA256SUMS.txt` for your own binaries, so a
self-built artifact can be compared line by line with a released one.

---

## Using the app

### Tray icon

| Action | Result |
|---|---|
| **Left click** | Toggle the dropdown panel |
| **Right click** | Native menu: Refresh Now / Show floating speed window / Show desktop widget / Preferences… / Quit PT Monitor |
| **Hover** | Tooltip with server count and live speeds |

### The dropdown panel

A warm-cream **paper card** with a brand mark and serif name, an overview card
(two hero rates + active-torrent and free-space tiles), a sliding segmented
filter, one card per torrent, and a pill-button footer. Rows are keyboard
focusable (`Tab`, then `Enter` / `Space` to expand).

```
┌─────────────────────────────────────────────┐
│ [PT]  PT Monitor                 ● just now │
│       2 servers · 1 online                  │
│                                             │
│ OVERVIEW                                    │
│ ┌─────────────────────────────────────────┐ │
│ │ ↓ Download            ↑ Upload          │ │
│ │ 1.2 MB/s              340 KB/s          │ │
│ │ ┌─────────────────┐ ┌─────────────────┐ │ │
│ │ │ Active    3 / 7 │ │ Free     412 GB │ │ │
│ │ └─────────────────┘ └─────────────────┘ │ │
│ └─────────────────────────────────────────┘ │
│ ( All )(↓ Down)(↑ Up)(Active)               │
│                                             │
│ NAS                  ↓ 1.2M  ↑ 340K  [site] │
│ ┌─────────────────────────────────────────┐ │
│ │ ● Ubuntu 24.04 ISO              62%  ↗  │ │
│ │ ▓▓▓▓▓▓▓▓▓▓▓▓▓░░░░░░░░░░░░░░░░░░░░░░░░░  │ │
│ │ ↓ 1.2 MB/s · 30m              hdchina.org│ │
│ └─────────────────────────────────────────┘ │
│ ┌ ─ ─ ─ ─ ─ ─ ─ ─ ─ ─ ─ ─ ─ ─ ─ ─ ─ ─ ─ ─ ┐ │
│   (expanded inset: size / ratio / peers)    │
│ └ ─ ─ ─ ─ ─ ─ ─ ─ ─ ─ ─ ─ ─ ─ ─ ─ ─ ─ ─ ─ ┘ │
├─────────────────────────────────────────────┤
│ [⟳ Refresh Now]        [⚙ Preferences] [Quit]│
└─────────────────────────────────────────────┘
```

- **Header** — relative freshness ("just now", "42s ago") and
  `N servers · M online`.
- **Aggregate grid** — summed ↓/↑ speeds, active vs total torrents, and free
  space (the *most constrained* reporting server, since free space is not
  meaningful to sum).
- **Section header** — server name, its live speeds, and the PT site when every
  visible row in that section shares one (so a single-site box does not repeat
  `hdchina.org` a hundred times).
- **Rows** — capped at **100 visible rows per server**; the rest collapses into
  a "+ N more torrents" footnote. Clients already sorted the list, so the cap
  only ever drops the long idle tail of a very large library.
- **Dismissal** — `Esc`, or clicking anywhere outside the panel. Closing it does
  **not** quit the app.

### Floating speed chip

A **black island capsule** that hugs its data at rest (Numbers) and stays on
top of other windows. It shows the aggregate rates and `—` when no server is
online.

- **Two display modes**, chosen in Preferences:
  - **Numbers** — a full pill sized to the two rate rows (`↓ 1.2 MB/s` over
    `↑ 340 KB/s`), 18 px mono values with small units and coloured arrows
    (green download, orange upload) inside generous padding. The width is
    measured for the widest possible rate (`1023 B/s`), so updating speeds
    never resize the window.
  - **Graph** — a fixed 340×138 rounded card with a rolling one-minute plot:
    download as a smooth green solid curve with a soft area fill, upload as a
    smooth orange dashed curve. The trace is heartbeat-monitor styled: samples
    are smoothed with a fast rise and slow decay, and the vertical scale decays
    gradually instead of snapping to each new peak, so the line pulses calmly
    rather than swinging wildly. The current `↓` / `↑` rates sit in the top
    corners over a readability fade (no opaque plate), with `60s ago` / `now`
    beneath.
- **Hover** (Numbers mode) — the capsule morphs open with a Shima-style spring
  (width leads, height lags slightly, ~8 % overshoot; the horizontal centre
  stays fixed) to list every enabled server's rates (or `Offline`) and the
  gesture hint, then springs back flat and faster when the pointer leaves
  (after a 150 ms grace, verified against the OS cursor position so the morph
  moving under the pointer cannot make it flicker). The Win32 window region
  follows the shape on every frame of the animation.
- **Drag** — moves the chip; the position is saved and restored on the next
  launch, clamped back on-screen if the display layout changed. A single
  click does nothing: the chip is a drag handle, not a panel toggle.
- **Double-click** — opens the web console of the first enabled server in the
  default browser (`http://host:port/` for qBittorrent,
  `http://host:port/transmission/web/` for Transmission).
- **Right-click** — opens a small native menu:
  - **One entry per enabled server** (`QB`, `TR`, …), in the order they appear
    in Preferences; each opens that server's own web console in the default
    browser. With no enabled server there are no server entries.
  - **Hide floating speed window** — hides the chip and remembers the choice;
    the tray menu toggle brings it back.
  - **Quit PT Monitor** — quits the agent.
- **Toggle** — tray menu → *Show floating speed window*, or the matching
  Preferences checkbox. Off by default.

The body is deliberately **opaque** — a translucent chip would wash the rates
out over a busy desktop — with a 1 px hairline edge and no glow. Only the
corners *outside* the rounded shape are transparent: the window itself paints
nothing (per-pixel alpha), so the desktop shows through instead of a square
window background. The window is clipped to the rounded shape by a Win32 window
region, so the transparent corners do not swallow clicks meant for the window
underneath; if the region cannot be applied, the chip falls back to a rectangle.

### Desktop widget

A 300×148 **island card** in the same pure-black material as the floating chip
that lives on the **desktop**, not above your windows: every application window
covers it, **Win+D** does not hide it, and clicking it never takes the focus
away from the app you are working in.

The opaque black surface plus white-alpha text gives the rates predictable
contrast over any wallpaper — there is no translucent mask and no per-glyph
outline.

- **Content** — the aggregate `↓` and `↑` rates, the rolling one-minute graph
  (the same control as the chip), and a status pill: a dot plus one number
  (`Not configured`, `12 active`, or `2/3 online` in red when a server is not
  reachable).
- **Header** — the brand mark, the product name and the lock control fade in
  while the pointer is over the card and out again after it leaves. The row
  keeps its height, so nothing moves, and an invisible header does not get in
  the way of a drag.
- **Drag** — moves the card; the position is saved and restored on the next
  launch, clamped back on-screen if the display layout changed.
- **Lock** — the lock control in the header (shown on hover) or *Lock position*
  in the right-click menu freezes the **position only**. The rates, the graph,
  the double-click and the menu keep working; the card simply cannot be moved
  by accident. The state survives a restart.
- **Double-click** — opens the web console of the first enabled server in the
  default browser.
- **Right-click** — a small menu: one entry per enabled server (each opens that
  server's web console) / lock (unlock) position / hide the widget / quit.
- **Toggle** — tray menu → *Show desktop widget*, or the matching Preferences
  checkbox. Off by default.

On Windows the card is **pinned in the z-order directly above the desktop**
(`Progman` / the `WorkerW` that owns the icons) and below every application
window, and it is never activated by a click (`WS_EX_NOACTIVATE`). It is
deliberately **not** re-parented into the desktop host: Avalonia renders a
transparent window without a redirection bitmap (DirectComposition) or with DWM
blur-behind, and neither survives being made a child of the shell's desktop —
the card would simply not be drawn. Pinning the z-order needs no re-parenting,
so the per-pixel transparency keeps working.

If the desktop window cannot be found (a shell restart, or a non-Windows
build), the card keeps its normal z-order and the log says so; the widget is
never lost, and the pin is retried on the next sample.

### Preferences

A borderless warm-cream **settings centre**: drag the title area to move the
window (or use the bottom-right grip to resize), `Esc` closes it, and changes
apply immediately — there is no OK/Cancel. The left rail groups settings into
**General**, **Displays**, **Servers** and **About**; the content scrolls when
it does not fit. **Reset page** restores the current page's defaults (General:
language, poll interval, tray tooltip; Displays: chip, widget, display mode,
list mode).

The **Displays** page starts with a live preview stage: the current chip and
desktop-widget materials, the live aggregate rates, and dimmed previews when a
surface is switched off.

| Setting | Notes |
|---|---|
| **Language** (General) | Follow System / English / 简体中文 — applies immediately |
| **Poll every N seconds** (General) | 1–60 s, default 2 s. Global; one loop per server. |
| **Show speeds in the tray tooltip** (General) | Icon state is always shown regardless |
| **Show floating speed window** (Displays) | Always-on-top island capsule; drag to move, double-click to open the web console |
| **Floating display** (Displays) | Numbers (`↓ / ↑` rates) or Graph (green download / orange upload, rolling 60 s, with the current rates in the top corners) |
| **Show desktop widget** (Displays) | Island card on the desktop, behind every application window; drag to move, lock to freeze the position, double-click to open the web console |
| **Torrents shown in the panel** (Displays) | All / ↓ Down / ↑ Up / Active (also settable from the panel) |
| **Servers** (Servers) | Enable/disable, Edit, Delete per row; **Add Server…** opens the editor |
| **About** | Version, privacy note, and a link to the project repository |

### Server editor

The editor uses the same borderless paper shell as Preferences: drag the title
area to move it, `Esc` or `✕` cancels. It groups fields into **Connection** and
**Credentials** cards, shows the qBittorrent/Transmission type as a segmented
pill, turns HTTPS / self-signed / enabled into pill switches with one-line
hints, and keeps Test / Cancel / Save in a pill footer.

| Field | Notes |
|---|---|
| **Type** | qBittorrent or Transmission |
| **Name** | Display name; defaults to the type name |
| **Host** | Bare host, IP, IPv6, `host:port`, a pasted `http(s)://…` URL, or `user:pass@host` |
| **Port** | Defaults to 8080 (qBittorrent) / 9091 (Transmission) |
| **Use HTTPS** | **On** for a new server; also inferred from the host field's scheme |
| **Allow self-signed certificate** | Opt-in per server |
| **Enabled** | Disabled servers are never contacted |
| **User name / Password** | Password is written to DPAPI storage, never to `settings.json` |
| **Test Connection** | Validates end-to-end and reports the remote version, e.g. `Connected: qBittorrent v5.2.0 (WebAPI 2.15.1)` |

The host field is deliberately forgiving: `nas.local`, `192.168.1.2:8080`,
`[2001:db8::1]:9091`, `https://nas.local:8443/` all parse. Non-HTTP schemes
(`ws://`) are rejected with a readable message. If you type a port in the host
field *and* in the port field, the host field wins and the app tells you so.

---

## UI design system

The interface uses two fixed materials: warm **paper** for the main panel,
Preferences, server editor and context menus, and a pure-black **island
capsule** for the floating speed chip and desktop widget. Tokens, typography,
self-drawn controls, per-surface layouts, motion and known deviations are
documented in [`docs/ui-design.md`](docs/ui-design.md); the original visual
proposal/mockups are preserved in
[`docs/ui-design-proposal.html`](docs/ui-design-proposal.html).

## Building from source

### Option 1 — the build script (Windows, recommended)

```powershell
git clone https://github.com/eNkru/pt-monitor-win.git
cd pt-monitor-win
.\scripts\build.ps1
```

`scripts\build.ps1` runs the whole pipeline and fails loudly at the first
problem:

1. `dotnet restore`
2. `dotnet build -c Release`
3. `dotnet run --project src/PTMonitor.Cli -c Release -- --selftest` (642 checks)
4. `dotnet test tests/PTMonitor.Core.Tests` (121 tests)
5. `dotnet publish src/PTMonitor.App -r win-x64 --self-contained -p:PublishSingleFile=true`
6. Re-runs `--selftest` **on the packaged CLI exe**, not just the build output
7. Zips everything into `artifacts\PTMonitor-<version>-win-x64.zip`
8. Compiles the Inno Setup installer
   `artifacts\PTMonitor-<version>-win-x64-setup.exe` from the same publish output
9. Writes `artifacts\SHA256SUMS.txt` — `sha256sum`-format sums of **every**
   published artifact in `artifacts\` (zips and installers), rewritten rather
   than appended, so running the script once per `-Rid` leaves one file listing
   both architectures

Outputs:

```
publish\win-x64\PTMonitor.exe          ~90 MB, self-contained, single file
publish\win-x64\cli\PTMonitor.Cli.exe  headless selftest / probe
artifacts\PTMonitor-1.0.0-win-x64.zip
artifacts\PTMonitor-1.0.0-win-x64-setup.exe
artifacts\SHA256SUMS.txt
```

Options:

```powershell
.\scripts\build.ps1 -Version 1.2.3        # stamp a version
.\scripts\build.ps1 -Rid win-arm64        # build the ARM64 exe instead
.\scripts\build.ps1 -SkipZip              # skip the zip (and the checksum) step
.\scripts\build.ps1 -SkipInstaller        # zip but no setup.exe
.\scripts\build.ps1 -SkipGates            # publish only (CI reuse)
```

The installer step needs [Inno Setup 6.3+](https://jrsoftware.org/isdl.php)
(`iscc` on `PATH`, or in `%ProgramFiles(x86)%\Inno Setup 6`). When it is missing
the script **fails with that download link** rather than silently producing only
a zip; `-SkipInstaller` is how you build without it. `-SkipZip` skips the
installer too: an installer without the zip beside it is a debugging mode nobody
wants, and the checksum step lives with the zip. The `windows-latest` CI image
already ships Inno Setup, so CI needs no extra step.

One `iscc` invocation, two architectures and two install modes: `-Rid` selects
the architecture (`x64compatible` or `arm64`), and the mode is chosen in the
wizard at run time, not at build time.

The packaged-CLI selftest step runs only when the published exe matches the
machine running the script (an ARM64 exe cannot run on an x64 host); the
pre-publish `--selftest` gate is architecture-independent and always runs.

### Option 2 — the Bash script (WSL / Linux, no PowerShell)

`scripts/build.sh` produces the same Windows packages from Debian or another
Linux distribution, using a **Linux** .NET 8 SDK. Nothing has to be installed on
the Windows side, and the resulting exe still runs there.

```bash
cd ~/sources/pt-monitor-win
./scripts/build.sh
```

It runs the same gates in the same order as the PowerShell script, then publishes
and packs `win-x64`:

```text
publish/win-x64/PTMonitor.exe
publish/win-x64/cli/PTMonitor.Cli.exe
artifacts/PTMonitor-1.0.0-win-x64.zip
artifacts/SHA256SUMS.txt
```

Options:

```bash
./scripts/build.sh --rid win-arm64     # build the ARM64 exe instead
./scripts/build.sh --version 1.2.3     # stamp a version
./scripts/build.sh --skip-zip          # no zip (and no checksum) step
./scripts/build.sh --skip-installer    # accepted for parity; installers are Windows-only
./scripts/build.sh --skip-gates        # publish only (CI reuse)
./scripts/build.sh --help              # full usage
```

Details worth knowing:

- **It cannot build the installer.** Inno Setup is a Windows compiler; on Linux
  the script prints `installers are built on Windows only (CI or a Windows box)`
  and moves on instead of pretending. `--skip-installer` is accepted for
  command-line parity with `build.ps1`; there is nothing to skip on this host, so
  it only changes the log line.
- It still rewrites `artifacts/SHA256SUMS.txt` from **every** published artifact
  it can see, including `*-setup.exe` files an earlier Windows run left there, so
  a Linux run cannot silently drop checksums it is unable to rebuild.
- It finds the SDK on `PATH` or in `~/.dotnet` and refuses a Windows
  `dotnet.exe` reached through WSL interop. Only a **Linux** SDK builds this.
- If the distro has no ICU (`libicu`), the script switches the *host* build and
tests to invariant globalization automatically. The published Windows app keeps
normal globalization either way; to check, the embedded runtimeconfig should read
`"System.Globalization.Invariant": false`:
  `grep -ao 'System.Globalization.Invariant": [a-z]*' publish/win-x64/PTMonitor.exe`
- Host build output goes to a temporary directory, so a Linux `bin/obj` never
leaks into the Windows package. A failed gate or publish leaves the previous
`publish/<rid>` untouched.
- The packaged exe is not executed here (a Windows PE cannot run on Linux), so
the pre-publish `--selftest` is the gate. Copy `PTMonitor.exe` to a local Windows
folder before launching it — see the WSL interop notes below.

### Option 3 — plain `dotnet` commands

```powershell
dotnet build -c Release
dotnet run --project src/PTMonitor.Cli -- --selftest
dotnet test
dotnet run --project src/PTMonitor.App          # run from source
```

To produce the distributable exe by hand:

```powershell
dotnet publish src/PTMonitor.App -c Release -r win-x64 `
    --self-contained true `
    -p:PublishSingleFile=true `
    -p:IncludeNativeLibrariesForSelfExtract=true `
    -p:Version=1.0.0 `
    -o publish/win-x64
```

> `IncludeNativeLibrariesForSelfExtract` is required: Avalonia ships native
> Skia/HarfBuzz binaries, and without it they are left beside the exe instead of
> being bundled.

### Option 4 — an IDE

Open `PTMonitor.sln` in Visual Studio 2022 or Rider, set `PTMonitor.App` as the
startup project, and press <kbd>F5</kbd>.

### Option 5 — publishing by hand from WSL / Linux / macOS

`scripts/build.sh` is the supported path; this is the same publish spelled out.
Cross-targeting works because the publish is fully self-contained:

```bash
# one-time: get the SDK if you don't have it
curl -sSL https://dot.net/v1/dotnet-install.sh | bash -s -- --channel 8.0
export PATH="$HOME/.dotnet:$PATH"

cd pt-monitor-win
dotnet publish src/PTMonitor.App -c Release -r win-x64 --self-contained true \
  -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true \
  -o publish/win-x64
```

The resulting `publish/win-x64/PTMonitor.exe` runs on Windows. To *run* the GUI
on Linux for development you additionally need the usual Avalonia natives
(`libfontconfig`, `libfreetype`, `libice`, X11/Wayland libs, and at least one
installed font).

**Launching the Windows exe from WSL** (interop) works, but copy the exe to the
Windows filesystem first and start it detached — a process that inherits WSL's
stdout/stderr pipes dies when the launching command exits:

```bash
powershell.exe -Command "Start-Process -FilePath
  'C:\Users\you\AppData\Local\PTMonitor\PTMonitor.exe'
  -WorkingDirectory 'C:\Users\you\AppData\Local\PTMonitor'"
```

The tray icon then lives on the Windows desktop, and settings/secrets are written
under the Windows `%APPDATA%\PTMonitor\`.

---

## Command line (no GUI)

`PTMonitor.Cli.exe` is the headless entry point — the same binary the build
script and CI use as the gate. It never touches the UI.

### `--selftest`

Runs the built-in check suite and exits `0` (pass) or `1` (fail).

```powershell
PTMonitor.Cli.exe --selftest
# → selftest: OK (642 checks passed)
```

On failure it prints every failing check, e.g.:

```
selftest: FAILED — qb eta: valid: expected 3600, got nil | …
```

### `--probe`

Fetches one snapshot from one server and prints it as JSON. It polls twice —
once for the whole list, once for the summary — so the answer also proves that
the qBittorrent client keeps the `rid` and merges the server's delta. The
`snapshot` is the full poll (with the torrent list); the `summary` object next
to it carries the counters of the second poll.

```powershell
PTMonitor.Cli.exe --probe qbittorrent --host 192.168.1.2 --port 8080 --user admin --pass secret
PTMonitor.Cli.exe --probe transmission --host nas.local --port 9091 --user admin --pass secret
```

Exit codes: `0` success, `1` server failure, `2` usage error.

| Flag | Meaning | Default |
|---|---|---|
| `--probe <type>` | `qbittorrent` or `transmission` | required |
| `--host <host>` | host name, IP, or full URL | required |
| `--port <port>` | server port | 8080 (qb) / 9091 (tr) |
| `--user <username>` | user name | — |
| `--pass <password>` | password | — |
| `--https` | use HTTPS | off |
| `--insecure` | accept a self-signed certificate | off |

Example output (trimmed):

```json
{
  "server": { "kind": "qbittorrent", "name": "qBittorrent", "host": "192.168.1.2", "port": 8080, "tls": false },
  "snapshot": {
    "downSpeed": 1258291,
    "upSpeed": 348160,
    "activeTorrents": 3,
    "totalTorrents": 7,
    "freeSpace": 442918502400,
    "connectionState": "connected",
    "fetchedAt": "2026-10-26T02:05:28.9277292+00:00",
    "torrents": [
      { "id": "aaaa…", "name": "Ubuntu ISO", "state": "downloading", "progress": 0.62,
        "downSpeed": 1258291, "upSpeed": 5120, "etaSeconds": 1800 }
    ]
  }
}
```

Failures print a cause-specific label to stderr:

```
probe: auth failed: invalid username or password
probe: banned: the WebUI has banned this PC's IP after too many failed logins — …
probe: unreachable: connection refused
```

### Verifying the client without a NAS

`scripts/fake-qbittorrent.mjs` is a stub WebUI that mirrors qBittorrent's real
auth behaviour, so transport bugs look like what they are instead of like "the
server banned this IP":

- a private API call **without a session cookie** → `403` (the same status the
  ban uses — this is what makes the distinction matter),
- 5 failed logins → IP ban for the rest of the process,
- `WEBAPI=5.2` switches to the 5.2 login shapes (`204` success / `401` wrong
  credentials) instead of 4.6's (`200 "Ok."` / `200 "Fails."`),
- `/api/v2/sync/maindata` speaks the **rid protocol**: the first request
  (`rid=0`) gets the whole library, every later request gets only what
  changed. The probe polls twice — once for the list, once for the summary —
  so the printed `summary` comes from a merged delta: one torrent left, one
  removed, and the delta's download speed. The stub's log must not contain
  `UNEXPECTED rid`.

```powershell
node scripts\fake-qbittorrent.mjs 18080
PTMonitor.Cli.exe --probe qbittorrent --host 127.0.0.1 --port 18080 --user admin --pass adminadmin
# → snapshot JSON, exit 0

# the 5.2 shapes — the outcome must be identical
$env:WEBAPI = "5.2"; node scripts\fake-qbittorrent.mjs 18081
PTMonitor.Cli.exe --probe qbittorrent --host 127.0.0.1 --port 18081 --user admin --pass adminadmin
```

Wrong credentials must report **`auth failed`**, not `banned`, for the first
five attempts — and only then `banned`.

The stub's credentials are `admin` / `adminadmin` (qBittorrent's documented
defaults). They are test fixtures, not secrets.

---

## Data, settings and secrets

Everything lives under `%APPDATA%\PTMonitor\`:

| File | Contents | Protection |
|---|---|---|
| `settings.json` | servers (id, kind, name, host, port, TLS flags, username, enabled), poll interval, tray toggle, floating-chip toggle and position, desktop-widget toggle, position and lock, list mode, language | plain text — **never contains passwords** |
| `secrets.dat` | password per server id | DPAPI, `DataProtectionScope.CurrentUser` |
| `ptmonitor.log` | startup line, launch timeline, unhandled exceptions, poll **failure transitions**, secret-store/TLS/settings trouble | plain text, **no secrets** — see below |

- The settings file is written atomically (temp file + move), so a crash cannot
  truncate it. A corrupt or older payload is treated as "not configured" rather
  than crashing.
- `secrets.dat` is only readable by the Windows account that wrote it. Copying
  it to another machine or user yields unreadable values.
- On non-Windows development builds the secret store falls back to base64 with a
  `plain:` marker, so `dotnet run` on Linux/macOS still works for UI work. This
  path is never used by the Windows build.
- When you save a server, the **secret is written before the configuration**.
  A failed DPAPI write therefore cannot leave an enabled server polling with an
  empty password — which is exactly how you trip qBittorrent's IP ban. If the
  write fails, the save is aborted and the error names the failure.
- **HTTPS is on for new servers.** Typing `http://` in the host field still
  disables it, and the form then warns that the password will be sent in clear.
- **"Allow self-signed certificate" accepts any certificate** (expired,
  wrong-host, or a man-in-the-middle). When it does, Test Connection shows the
  leaf certificate's SHA-256 so a swap between sessions is visible, and the log
  records it (one line per server and thumbprint). Compare it with the server's
  own certificate; there is no pinning.
- A pasted `user:pass@host` visibly fills the endpoint and empty credential fields
  when leaving Host or pressing Test/Save, removing userinfo from Host. Explicit
  credentials win; notices identify imports. The plaintext warning uses the
  effective URL scheme/password immediately, even before normalization.
- If `secrets.dat` cannot be parsed, Preferences shows a banner. The next write
  attempts to preserve it as `secrets.dat.corrupt` without replacing an existing
  backup. Auth failures explain the unreadable password; passwordless servers
  keep working. Unreadable individual ciphertext inside valid JSON is still a
  known unresolved recovery limitation.
- Same-origin redirects keep Basic auth. Cross-origin redirects (including
  HTTPS→HTTP) never reauthenticate, even after 401, and cannot replay a request
  body. Same-origin body replay is allowed; POST 301/302/303 redirects become GET
  without the body.

### The log

`%APPDATA%\PTMonitor\ptmonitor.log` is always on. It records **events only**:

- the startup record: version, OS, data directory, secret-store state;
- every unhandled exception, with its stack trace on a single line;
- poll failures **when they start or change kind** — a server that keeps failing
  the same way logs once, not once per 2-second poll;
- secret-store trouble (unreadable file, preserved `.corrupt` copy, failed
  write), TLS certificates accepted under "allow self-signed certificate" (with
  the SHA-256 thumbprint), and settings writes that failed;
- one **launch timeline** per start, with named phases and their offsets from
  process entry, ending in a `total`. It exists to be pasted into a performance
  report — see [Troubleshooting](#troubleshooting).

A timeline line looks like this:

```
2026-11-05T22:37:45.942Z [info] startup: timeline entry=0.0 log-ready=12.2 avalonia=345.2 glyph=418.2 tray-set=418.4 stores=423.6 windows=575.4 total=575.4 ms
```

That is a real run on Windows 10 (build 1.0.0): the tray icon was on the
taskbar at **418 ms**, the whole launch took **575 ms**, against a target of
1500 ms. The biggest single phase is `avalonia` — the framework's own start-up,
not the app's work.

The phases are fixed labels, never values, so the line carries nothing that
needs redacting: `entry` → `log-ready` (sink up) → `avalonia` (framework
initialised) → `glyph` (tray icon rendered) → `tray-set` (icon on the taskbar) →
`stores` (secret store loaded, DPAPI) → `windows` (first optional window).
Offsets are cumulative and non-decreasing. Only one line is written per launch,
at the end, when the launch is done.

It is capped at 512 KiB plus one rotated predecessor (`ptmonitor.log.1`), so the
pair never exceeds ~1 MiB. Nothing else is logged: no passwords, no auth
headers, no cookies or `SID`, no payload bodies, no per-poll chatter. A single
redaction pass runs over every line at write time as a safety net, but the rule
is still "do not pass secrets to the logger". A logging failure (read-only
folder, full disk) is swallowed — it never interrupts polling.

There is no log level to configure and no toggle: a log the user has to enable
beforehand cannot explain a crash that already happened.

To wipe everything: quit the app and delete `%APPDATA%\PTMonitor\`. The
installer's uninstaller deliberately does **not** touch that folder — it holds
your server list and your DPAPI secrets, and an uninstall should not silently
destroy them. Settings are per Windows user in both install modes, so a
per-machine install gives each user their own server list, not a shared one.

---

## Architecture

Three projects, strictly layered — the same split as the macOS original.

```
┌──────────────────────────┐   ┌──────────────────────────┐
│      PTMonitor.App       │   │      PTMonitor.Cli       │
│  Avalonia tray agent     │   │  --selftest / --probe    │
│  views, view-models,     │   │  (headless, no UI refs)  │
│  tray icon, L10n         │   │                          │
└────────────┬─────────────┘   └────────────┬─────────────┘
             │                              │
             └──────────┬───────────────────┘
                        ▼
        ┌───────────────────────────────────┐
        │         PTMonitor.Core            │
        │  Model · Client · Store ·         │
        │  Format · Diagnostics             │
        │  (no UI references at all)        │
        └───────────────────────────────────┘
```

**`PTMonitor.Core`** owns everything reusable and testable:

| Folder | Responsibility |
|---|---|
| `Model/` | `ServerConfig`, `ServerStatus`, `ServerFailure`, `TorrentSummary`, `TransferSnapshot`, `TorrentListMode`, `AppLanguage`, `MenuBarState` |
| `Client/` | `ITorrentClient`; `QBittorrentClient`, `TransmissionClient`, `HttpTransport`, `HostFieldParser`, `ServerConfigValidator`, pure parsers |
| `Store/` | `SettingsStore` (JSON), `DpapiSecretStore` / `InMemorySecretStore`, `MonitorStore` (polling loops, aggregation) |
| `Format/` | `ByteRateFormatter` (rates, byte counts, tray text ladder) |
| `Diagnostics/` | `SelfTest` (the 698-check suite), `ProbeRunner`, `Log` (the file sink) |

**Key design rules** (kept from the macOS original, and enforced by the check
suite):

1. **Both APIs normalise into one domain model.** Nothing above the client layer
   branches on `ServerKind`. The UI never re-reads raw JSON.
2. **Parse each payload exactly once**, in a pure parser
   (`QBittorrentParser` / `TransmissionParser`), so the normalisation tables have
   a single owner.
3. **All presentation *decisions* are pure and string-free** — which row
   segments to show (`TorrentSummary.InfoSegments`), which detail lines exist
   (`ExpandedLines`), the sort (`Sorted`), the site label
   (`SiteFromAnnounceUrl`). The app target turns those decisions into localized
   text, so `--selftest` can assert the decision without depending on a
   translatable string.
4. **`nil` means "the server did not report it"** — never zero. A missing ratio
   or free space renders as nothing / an em dash, not as a fake `0`.
5. **Read-only.** No mutating RPC ever leaves the app.

### Polling model

`MonitorStore` runs **one independent async loop per enabled server**:

```
loop(server):
    client = factory(server, secret(server.id))   # built once, keeps auth state
    forever:
        interval = settings.pollInterval
        detail = summary | full                   # full only while the panel is open
        try:
            publish(online(client.fetchSnapshot(detail)))
        catch auth   → publish(failed); interval = max(interval, 600s)
        catch banned → publish(failed); interval = max(interval, 900s)
        catch other  → publish(failed); interval = interval
        sleep(interval)                           # a scope change interrupts it
```

- Results are compared before publishing (`IsEquivalent`, which **ignores**
  `fetchedAt`) so an unchanged poll does not churn the UI.
- `Reconcile()` cancels and rebuilds every loop after any configuration change.
  It deliberately rebuilds even when only the password changed, because a
  password edit is invisible in `ServerConfig`.
- Disabled servers are never contacted — the client factory is not even invoked.

#### What a closed panel costs

The poll interval stays at **2 seconds** — the speeds in the tooltip and on the
floating chip are always that fresh. What changes is the *work* behind the poll:

- **qBittorrent** — while the panel is closed the app sends the last `rid` the
  server handed out, so the server reports only the torrents that changed
  instead of the whole library on every poll. The counts stay exact. A full
  re-sync every 5 minutes repairs any drift.
- **Transmission** — the summary poll asks only for `session-stats` (rates and
  counts). The torrent list is fetched only while the panel is on screen.
- **The panel itself** — a hidden panel is not rebuilt. The window is cached
  and only hidden, so before this change every 2-second poll re-created the
  whole row list for a window nobody could see.

With the panel open, the behaviour is the one you had: the full list is
fetched and the panel stays live. Opening the panel shows the current numbers
immediately and the fresh list within a fraction of a second; the list it shows
before that is the last one it fetched, never an invented one.

---

## Project layout

```
PTMonitor.sln
Directory.Build.props            shared MSBuild settings (nullable, LangVersion)
src/
  PTMonitor.App/                 Avalonia tray app (the GUI)
    Program.cs                   entry point + AppBuilder
    App.axaml / App.axaml.cs     styles, ShutdownMode=OnExplicitShutdown, bootstrap
    app.manifest                 PerMonitorV2 DPI awareness
    app.ico                      exe icon, drawn by scripts/make-app-icon.py
    Services/
      AppServices.cs             composition root: stores, tray icon, windows
      L10n.cs                    English + zh-Hans string tables
      DesktopLayer.cs            Win32: the Windows desktop layer (Progman/WorkerW)
      TrayIconFactory.cs         tray icons drawn at runtime (no binary assets)
      IcoEncoder.cs              .ico container writer for the tray icon
      UrlLauncher.cs             opens a URL in the default browser
    ViewModels/
      PanelViewModel.cs          sections, rows, expansion, aggregate, filters
    Views/
      MainPanelWindow.axaml(.cs)     the dropdown panel
      FloatingSpeedWindow.axaml(.cs) optional floating speed chip
      DesktopWidgetWindow.axaml(.cs) optional card on the Windows desktop
      SpeedGraph.cs                  rolling two-colour graph, drawn at runtime
      PreferencesWindow.axaml(.cs)   server list + preferences + language
      ServerEditorWindow.axaml(.cs)  add/edit + Test Connection
  PTMonitor.Core/                all reusable logic (no UI references)
    Model/                       domain types
    Client/                      API clients, transport, parsers, validation
    Store/                       settings, secrets, polling monitor
    Format/                      ByteRateFormatter
    Diagnostics/                 SelfTest, ProbeRunner
  PTMonitor.Cli/                 headless --selftest / --probe entry point
tests/
  PTMonitor.Core.Tests/          xUnit suite (121 tests, mirrors the selftest)
scripts/
  build.ps1                      restore → build → selftest → test → publish → zip → installer (Windows)
  build.sh                       the same pipeline on WSL/Linux minus the installer (Linux SDK only)
  installer/PTMonitor.iss        Inno Setup script: per-user or per-machine, x64 or ARM64
  make-app-icon.py               draw + encode app.ico (flat Windows style)
  fake-qbittorrent.mjs           stub qBittorrent WebUI (4.6 and 5.2 shapes)
.github/workflows/build.yml      windows-latest CI: PR → gate, main → artifacts, tag → release
.github/workflows/branch-release.yml  windows-latest CI: branch → prerelease; ubuntu cleanup
```

---

## Behaviour reference

Exact values, so you do not have to read the source:

| Thing | Value |
|---|---|
| Default poll interval | 2 s |
| Poll interval range | 1–60 s (clamped, never rejected) |
| Credential-failure backoff | 600 s (10 min) |
| Ban backoff | 900 s (15 min) |
| Visible torrent rows per server | 100 (rest → "+ N more torrents") |
| Panel width | 420 px (392 px card + shadow margin); height content-driven, list capped at 430 px |
| Panel position | bottom-right of the primary screen's work area |
| Desktop widget size | 304 × 152 px window (300 × 148 island card), fixed |
| Desktop widget position | saved position, else bottom-right of the primary screen's work area |
| Default ports | qBittorrent 8080, Transmission 9091 |
| HTTP timeouts | 15 s per request |
| Transmission `free-space` refresh | every 30 s, independent of the speed poll |
| Torrent list sort | downloading → seeding → rest; then down speed ↓; then name |
| Progress clamp | always 0…1, malformed → 0 |
| qBittorrent "infinite" ETA | `8640000` → no ETA shown |
| Transmission ETA sentinels | `-1`, `-2` → no ETA shown |
| Ratio sentinel (`-1`) | treated as "not reported" |

### API notes worth knowing

**qBittorrent** (`/api/v2`)

- Login is form-encoded `username=&password=` with **no `Origin`/`Referer`**
  (CSRF is on by default and only skipped when both are absent).
- The login verdict **moved from the body to the status code in 5.2**:

  | server | success | wrong credentials | banned IP |
  |---|---|---|---|
  | ≤ 5.1 | `200 "Ok."` | `200 "Fails."` | `403` |
  | 5.2+ | `204`, no body | `401` | `403` |

  All shapes are accepted. `"Ok."` is not proof of credentials (the
  localhost/subnet bypass also returns it).
- A `403` **on `auth/login`** is the IP ban. A `403` on any **other** endpoint
  means "no usable session cookie" — *not* a ban. Conflating them once reported
  a broken cookie as "the server banned this IP".
- A `401` or `403` on a normal GET triggers exactly one re-login and one retry,
  then the failure propagates — never a login loop.
- `free_space_on_disk` is only read when the cached WebAPI version is ≥ 2.1.1.
- Polls `GET /sync/maindata?rid=0` (full snapshot every time, no deltas).
- The top-level `trackers` map is **announce URL → [hash]** (the inverse of what
  it looks like). It is only a fallback for a torrent with no `tracker` field.

**Transmission** (`/transmission/rpc`)

- Every request runs the `X-Transmission-Session-Id` `409` handshake: on a 409
  the id is taken from the response header and the *same* request is resent
  exactly once. A second 409 never recurses.
- HTTP `200` with `result != "success"` is still a failure — the `result`
  string, not the status code, decides.
- Basic auth is set proactively as an `Authorization` header, because
  URLSession-equivalent challenge callbacks are unreliable on some platforms.
- `free-space` does a synchronous `statvfs` that can block on a hung NFS/SMB
  mount, so it runs on its own slow cadence and its failures are swallowed.
- `error != 0` overrides the status mapping → the row shows `.error` with the
  client's own `errorString`.

---

## Testing

Two gates, both run by the build scripts and by CI.

### 1. In-binary check suite — `--selftest`

698 assertions, no network, no fixtures on disk. It covers:

- host-field parsing (`host:port`, IPv6 literals, pasted URLs, scheme
  rejection) and config validation/normalisation;
- both API parsers against recorded wire payloads, including qBittorrent's
  announce-URL→hash tracker map and Transmission's 409 handshake;
- the state mapping tables for both clients, ETA/ratio sentinels, progress
  clamping;
- the fixed sort, row-segment decisions, expanded-detail lines, PT site
  extraction and hoisting;
- byte-rate formatting (including printf-style half-to-even rounding);
- settings round-trip, migration, clamping; backoff ladder; aggregate and
  menu-state mapping; disabled servers never being contacted;
- the log sink: the redaction table, rotation, one line per event, silence
  before `Initialize`, an unwritable path, and the failure-transition rule that
  keeps a steady failure to one line.

Because it is a pure-logic suite, it runs anywhere — that is why it exists
instead of relying only on unit tests.

### 2. xUnit suite

151 tests in `tests/PTMonitor.Core.Tests`, including a test that runs the whole
`SelfTest` suite, so the two can never drift apart.

```powershell
dotnet test
dotnet test --filter "FullyQualifiedName~QBittorrentParserTests"
```

### 3. End-to-end against a stub server

See [Verifying the client without a NAS](#verifying-the-client-without-a-nas).
This is the only way to exercise cookies, redirects, status-code branches, and
the ban logic without a real NAS.

---

## Continuous integration & releases

Two workflows, both building the two architectures on the same `windows-latest`
x64 runner (ARM64 is cross-compiled). Both also compile the Inno Setup
installer with the `iscc` that ships on that image — the workflows install
nothing extra, and the package step fails loudly if `iscc` is absent or too old.
The branch lane adds an `ubuntu-latest` cleanup job.

Both lanes are split into jobs, because the job that compiles does not need to
write to the repository: the workflow is `contents: read` and only the job that
creates, edits or deletes a release escalates (plus `id-token: write` and
`attestations: write` for the attestation). Every action is pinned to a full
40-character commit SHA with the human-readable release in a trailing comment,
so a repointed `vN` tag cannot change what runs here.

**`build.yml` — `main`, stable releases, and pull requests:**

```
gate     checkout → setup .NET 8 → build → selftest → test
package  resolve version → package x64 → package ARM64 (exe + zip + setup.exe)
         → SHA256SUMS.txt → upload artifacts
release  download → verify sums → attest provenance → create Release
```

`main` merges stay artifact-only; `v*` tags are the stable-release lane. Branch
pushes are handled by `branch-release.yml` below.

- **Every merge to `main`** runs the gates and publishes the
  `PTMonitor-win-x64`, `PTMonitor-win-arm64` and `PTMonitor-release` workflow
  artifacts.
- **Every push of a tag `v*`** additionally runs the release job: it re-verifies
  the checksums from the downloaded artifacts, attests build provenance for both
  zips and both installers, and creates a GitHub Release with **both zips, both
  installers and `SHA256SUMS.txt`**.
  The tag (minus the leading `v`) becomes the app version. This is the only lane
  that produces a stable, non-prerelease release. A failed attestation fails the
  job before the release is created, so an unattested binary is never published.
- **Every pull request** runs the gates and nothing else — build + `--selftest`
  + `dotnet test`, no packaging, no release, no artifact upload that needs write
  scope. Fork pull requests are included: they get a read-only token and the
  packaging and release jobs are guarded, so a PR can never reach a publishing
  step. This does **not** replace the branch lane — a same-repo branch push still
  publishes its rolling prerelease; only a fork PR is invisible to that lane.
- **Manual runs** (`workflow_dispatch`, or
  `gh workflow run build.yml --ref main`) produce the artifacts only.

**`branch-release.yml` — try a branch on a real machine:**

```
gate     checkout → setup .NET 8 → build → selftest → test
publish  resolve slug/version → package x64 → package ARM64 (exe + zip + setup.exe)
         → SHA256SUMS.txt → verify sums → attest provenance → move tag
         → upsert prerelease
cleanup  (branch delete) delete release + tag
```

- **Every push to any branch other than `main`** (a new branch's first push
  included) runs the same gates and publishes one **rolling prerelease** for
  that branch, marked `prerelease` and never "Latest".
- The release uses the tag `branch-build/<branch-slug>-<refhash>` and the
  version `1.0.0-<branch-slug>-<refhash>.<sha7>`. Branch names are sanitised to
  lowercase `[a-z0-9-]`, max 33 characters, plus a 6-hex digest of the raw ref
  so two branches that sanitise alike (`feature/x`, `feature-x`) never share a
  release; `feature/Tray Panel Fix` becomes
  `branch-build/feature-tray-panel-fix-<refhash>`. Raw branch names never appear
  in tags.
- Repeated pushes update the **same** release, replace its assets (including
  `SHA256SUMS.txt`) and re-point its tag — no release per commit, and the
  previous commit's zips and installers are deleted after the new ones upload. A
  newer push cancels the older run, and a failing gate leaves the previous release
  untouched.
- **Deleting a branch** deletes its release and its tag.
- `workflow_dispatch` can run this lane for a chosen ref, including `main` — such
  a release is never cleaned up automatically, because `main` is never deleted.
- Re-running an older run rewinds the release to that run's commit.
- A branch build is a throwaway: nothing is bumped, signed or tagged on `main`.
- Pull requests never publish: `build.yml` gates them, `branch-release.yml`
  never sees them.

To cut a stable release:

```powershell
git tag v1.0.0
git push origin v1.0.0
```

> Note on the published exe name: `AssemblyName` is set to `PTMonitor` in
> `PTMonitor.App.csproj`. Do **not** pass `-p:AssemblyName=PTMonitor` on the
> command line — MSBuild applies it to every project in the graph, so
> `PTMonitor.Core` and the app both become "PTMonitor" and NuGet fails with
> *Ambiguous project name*.

---

## Troubleshooting

| Symptom | Cause / fix |
|---|---|
| **"Unreachable: connection refused"** | Wrong port, or the WebUI/RPC is not enabled on the server. Check qBittorrent → Options → Web UI, or Transmission → `rpc-enabled`. |
| **"Unreachable: host not found"** | DNS. Try the IP address. |
| **"Unreachable: timed out"** | Firewall, or the server is on a different VLAN. Windows Defender Firewall prompts on first outbound connection — allow it. |
| **"Unreachable: TLS handshake failed"** | Self-signed certificate: enable **Allow self-signed certificate**. If the server speaks plain HTTP, uncheck **Use HTTPS** instead — the message names that too when the attempted endpoint is `https://`. |
| **"Sign-in failed"** | Wrong username/password. Note the app then waits 10 minutes before retrying, by design. Use **Test Connection** in the editor (or **Refresh Now**) to retry immediately. |
| **"Temporarily banned"** | The server banned your IP. qBittorrent's default is 3600 s. Wait it out or restart qBittorrent; the app backs off for 15 minutes so it will not make it worse. |
| **"Unexpected response"** with HTTP 403 on a non-login endpoint | The session cookie was not accepted. Usually a host-header mismatch — connect by IP, or check `WebUI/HostHeaderValidation`. |
| **Free space shows "—"** | qBittorrent older than WebAPI 2.1.1, or the Transmission `free-space` call failed. Not an error. |
| **Panel appears in an odd place** | It anchors to the bottom-right of the *primary* screen's work area. Secondary-taskbar placement is not detected (see limitations). |
| **No tray icon** | Windows hides new tray icons by default — expand the overflow chevron and drag it out. |
| **The tray icon still looks like the old one** | The exe you started predates the change, or the previous instance is still running. Quit from the tray menu (`tasklist \| findstr PTMonitor` must be empty), compare `Get-FileHash PTMonitor.exe -Algorithm SHA256` against the build you mean to run, then start it. If the hash is right and the icon is still old, the shell is holding its cached tray entry: restart Explorer. |
| **App starts twice** | There is no single-instance guard; two copies poll independently. Quit one from its tray menu. |
| **The app takes a second or more to show its tray icon** | Read the first `startup: timeline` line of the log and paste it into a performance report. The target is `total` ≤ 1500 ms; a healthy Windows 10 run reads `entry → log-ready` ≈ 12 ms, `tray-set` ≈ 420 ms, `total` ≈ 575 ms. A large `entry → log-ready` (bundle load) points at antivirus or SmartScreen scanning the exe; large `avalonia` or `windows` offsets point at JIT on a cold start; a large `glyph` offset is Skia starting up. |
| **Antivirus / SmartScreen warning** | The binaries — setup exe and app exe alike — are unsigned; there is no code-signing certificate. "More info" → "Run anyway", or build it yourself. Every release carries `SHA256SUMS.txt` and a build-provenance attestation if you want to confirm what you downloaded ([Verifying a download](#verifying-a-download)). |

Logs: the app writes `%APPDATA%\PTMonitor\ptmonitor.log` (see
[Data, settings and secrets](#data-settings-and-secrets)) — start there when the
tray icon disappears or the app dies without a dialog. For a single failure the
CLI probe prints the exact cause without touching the log:

```powershell
PTMonitor.Cli.exe --probe qbittorrent --host 192.168.1.2 --port 8080 --user admin --pass secret
```

---

## Known limitations & roadmap

Deliberate scope decisions for the first release:

- **No single-instance guard** — launching twice starts two independent agents.
- **No "start with Windows" toggle.** Workaround: put a shortcut in
  `shell:startup`.
- **Tray panel position is approximated** at the bottom-right of the primary
  screen, because Avalonia does not expose the tray icon's screen coordinates.
  A secondary monitor with its own taskbar is not handled.
- **Desktop widget placement is not multi-monitor aware on a scale change.**
  The card restores its saved position only when it still lands on a screen's
  work area; otherwise it docks bottom-right on the primary. The card is an
  ordinary top-level window — it no longer inherits the desktop host's DPI
  context — so it scales with the monitor it is on.
- **No notifications / no sound** — the app is observational.
- **No torrent actions** (add, pause, remove, set category) and no per-torrent
  deep link — neither upstream web UI supports one. Use the `↗` button.
- **The exe is unsigned**, so SmartScreen will warn on first run. Signing needs
  a code-signing certificate.

Plausible next steps, in rough order of value: single-instance guard, start with
Windows, per-server free-space display, a code-signed release.

---

## Porting notes (macOS → Windows)

For anyone comparing the two codebases:

| macOS original | This port |
|---|---|
| `NSStatusItem` + template SF Symbol | Avalonia `TrayIcon` + a flat mark (a bright tile with the arrow knocked out of it), the same in the light and the dark theme, drawn at runtime by `TrayIconFactory` (Windows flat style, not a port of `make-icon.swift`) |
| `AppIcon.icns` (bundle icon) | `app.ico` via `ApplicationIcon`, drawn from scratch in the Windows flat style by `scripts/make-app-icon.py` — deliberately **not** a port of the macOS artwork |
| `NSPanel` (borderless, non-activating) | Borderless `Window` (`SystemDecorations=None`) anchored bottom-right |
| SwiftUI views | Avalonia XAML + view-models |
| `UserDefaults` | `settings.json` in `%APPDATA%` |
| Keychain (`kSecClassGenericPassword`) | DPAPI (`ProtectedData`, `CurrentUser`) |
| `URLSession` + cookie storage | `HttpClient` + `HttpClientHandler.CookieContainer` |
| `NSAllowsLocalNetworking` ATS exception | no equivalent needed; plain HTTP to a LAN host just works |
| `AppleLanguages` override + relaunch | in-app string tables, applied immediately |
| `swift build` / `build-app.sh` / `.app` bundle | `dotnet publish` single-file exe |
| `LSUIElement` agent | `ShutdownMode.OnExplicitShutdown`, no main window |
| `--selftest` (Swift, no XCTest under CLT) | `--selftest` **plus** a real xUnit suite |

Kept identical on purpose: the domain model, both parsers and their sentinel
tables, the fixed sort, the row/detail decisions, the site derivation and
hoisting rules, the backoff ladder, the secrets-before-config write order, and
the "cause-specific failure headline + English technical detail" split.

---

## Contributing

1. `dotnet build` and `dotnet test` must be green.
2. If you change behaviour covered by `--selftest`, update the checks **and**
   the `tests/` mirror in the same commit — they are the contract.
3. New user-facing strings go into `Services/L10n.cs` in **both** languages.
4. Keep `PTMonitor.Core` free of UI references; that is what makes the suite
   runnable headlessly.
5. For client changes, verify against `scripts/fake-qbittorrent.mjs` in both
   `WEBAPI` modes, and against a real server if you have one.

---

## License

No license file is included yet, so the default "all rights reserved" applies.
If you intend others to reuse this, add a `LICENSE` (MIT is a common choice for
a project like this) — the repository owner can do that at any time.
