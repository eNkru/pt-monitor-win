# Shima-inspired UI redesign: paper + island

## Goal

Replace the mixed UI generations with one deliberate two-material system, based on the
approved design proposal (`kettu://artifact/art_01MAAZTG92YEA3N68JXATARNMP`, copy kept in
this folder as `design-proposal.html`):

- **Paper (warm cream)** for every management surface: main panel, Preferences, server editor.
- **Island (pure black capsule)** for the glanceable floating surfaces: floating speed chip,
  desktop widget.

The change is visual and interaction-level only. Monitoring, polling, persistence, desktop
pinning, tray lifecycle and localization behaviour stay intact.

## Context

The earlier modernization tasks (`12-19-modernize-ui` and children) delivered functionality
but not a unified visual language: the panel is a fixed dark card while Preferences/editor
are native Fluent light windows, styles are ad-hoc hard-coded hex/opacity values, the chip
grew a TV bezel with decorative dots and a shadow, and the desktop widget doubles up a
translucent card with per-glyph outlines. The user reviewed the result and asked for a
redesign borrowing from Shima (github.com/Miruku-H/Shima).

The superseded `12-20-redesign-floating-widget` attempt (TV chip) lives on branch
`feat/redesign-floating-widget`; its design is intentionally replaced by this task.

## Requirements

### R1 — Two materials, one product

- Paper palette for panel / Preferences / server editor (fixed, brand material, not
  OS-adaptive): bg `#F6F4EC`, card `#FAF9F5`, soft `#EFECE2`, inset `#F3F0E6`, hairline
  `#DFDCD0`, ink `#141413`, secondary `#5E5D59`, muted `#8B8981`, ok `#1F9D4D`,
  warn `#B86B09`, danger `#C4362F`, sunset brand gradient (used sparingly).
- Island palette for chip / widget: body `#0A0A0B`, hairline `rgba(255,255,255,.10)`,
  white alpha tiers `.93 / .65 / .45`, data colours download `#5AD98C`, upload `#F0A85E`.
- Semantic tokens live in one place in `App.axaml` (`Application.Resources` + style classes);
  views stop hard-coding one-off colours where a token exists.

### R2 — Typography and shapes

- Three families: serif (Georgia / Songti) for product/page titles; UI sans (Inter / Segoe
  UI) for labels and body; mono (Cascadia Mono / Consolas) for rates, percentages,
  micro-labels.
- One shape family: capsules. Windows/cards get generous radii; switches, segmented
  controls, buttons, status pills and progress bars are pills.
- Native Fluent control appearance is replaced with self-drawn templates for CheckBox
  (pill switch), RadioButton (segment), buttons, scrollbars; TextBox/ComboBox styled to
  the paper language.

### R3 — Floating speed chip (island)

- Numbers mode: compact black capsule 300×80 logical px (was 360×144 TV bezel), two rate
  rows, mono 21 px values, 11.5 px units, coloured arrows.
- Graph mode: same capsule growing to 340×138, full-bleed dual-series sparkline; current
  rates overlaid top corners (mono 12 px) with a top readability fade, no opaque scrim boxes.
- Hover: capsule expands (spring feel) to show per-server rates and a one-line gesture hint
  (replaces the tooltip-only discoverability); collapses on leave.
- Right-click menu: flat per-server entries unchanged functionally; visual restyle through
  the shared menu styling where feasible.
- Delete TV bezel, inner screen, 6 grip dots, `floatingChipShadow`, `OutlinedText` readability
  device, and the 4 px window padding beyond what the Win32 region needs.
- Keep: opaque body, transparent click-through corners via `WindowShape`, drag, single-click
  no-op, double-click opens first enabled server web UI, position persistence, 1 s ticker,
  `—` when no server online, transparent fallback.

### R4 — Desktop widget (island)

- Same black island material; no translucent card + per-glyph outline combination.
- 300×148 card: top row, two rates, sparkline, status pill; hover header with title + lock.
- Keep hover fade, lock semantics, drag, desktop-layer pin, `WS_EX_NOACTIVATE`, Win+D
  restore, menu actions, position persistence.

### R5 — Main panel (paper)

- Paper tray card ~392 wide: brand mark + serif name + freshness pill; overview card with
  two hero rates and two mini tiles (active torrents, free space); segmented list filter;
  server headers; torrent rows as cards (state dot, name, percent, `↗` circle button,
  4 px progress capsule, meta line); expanded detail as inset grid; failure rows as red
  tinted cards with hint; overflow line; footer with primary Refresh pill, Preferences pill
  and danger Quit text button.
- Keyboard-operable row expansion with visible focus state.
- Keep data semantics, 100-row cap, dismissal, polling, existing localization keys.

### R6 — Preferences (paper settings centre)

- Borderless paper window 820×640 (min 720×560), custom title bar (drag to move, min/close
  buttons, bottom-right resize grip, Esc closes), left rail with brand + 4 nav items
  (General / Displays / Servers / About), "reset page" pill, "Changes apply live" line.
- Right pane: eyebrow + serif title + subtitle, optional live preview stage on Displays
  (mini chip + mini widget reflecting current settings), grouped cards with rows: label,
  one-line hint, control at right.
- Pages: General (language segmented, poll interval, tray tooltip toggle); Displays
  (floating chip switch + Numbers/Graph segmented + preview stage, desktop widget switch,
  panel list mode segmented); Servers (cards with enable switch, edit/delete, add primary
  button, secrets warning); About (version, build, privacy line, repo link).
- Changes still write immediately through `SettingsStore`; no OK/Cancel.

### R7 — Server editor (paper)

- Same borderless paper shell (~468 wide): title + subtitle, segmented server type, pill
  rounded fields, switches for HTTPS / self-signed / enabled, inline amber notice, test
  connection result, Cancel ghost + Save primary pills.
- Keep validation, host parsing, test connection, secret handling, localization.

### R8 — Motion, accessibility, i18n

- Micro transitions ~120–160 ms; switch on-overshoot / off-flat; segment collapsible to a
  white pill (sliding indicator where feasible); chip mode morph; window card fade-in.
- No text below 11 px for readable content (graph micro labels may stay ≥ 9.5), no
  opacity-only text hierarchy in paper surfaces, focus-visible ring on all interactive
  controls, UIA names retained, both languages, 100/150/200 % scaling considered.
- All new user-visible strings added to `L10n` in English and Chinese.

## Non-goals

- No new NuGet packages, no component library, no chart library.
- No changes to Core, polling, settings schema, persistence format, tray icon artwork,
  desktop layer strategy, or quit lifecycle.
- No OS-following dark theme in this iteration (paper is fixed; island is fixed).

## Acceptance criteria

- [x] All five surfaces share the two-material language: no fixed dark panel or native
      Fluent checkbox/radio chrome remains.
- [x] Chip renders numbers and graph modes on the island capsule; hover expands to server
      breakdown; TV bezel/dots/shadow gone; corners remain click-through.
- [x] Desktop widget uses the island material with no `OutlinedText`; hover header, lock,
      pin and gestures preserved.
- [x] Main panel paper layout matches the proposal hierarchy; rows show hover/focus/expand;
      failure and empty states usable.
- [x] Preferences is a borderless paper settings centre with left rail, live preview stage,
      immediate persistence and all existing settings; server editor uses the same shell.
- [x] English and Simplified Chinese strings complete, `dotnet build -c Release`,
      `--selftest`, and Core tests pass; manual Windows checks recorded (or limitations
      stated) in the task notes.
- [x] README and frontend spec docs updated to describe the new visual system.
