# PT Monitor UI/UX Review

**Review type:** Source-based visual and usability review; product code unchanged.  
**Scope:** Floating speed window, desktop widget, main panel, Preferences, server editor, shared styles and localization.  
**Evidence:** XAML/C# source, frontend guidelines, README, archived widget verification, current Release build, Core tests and CLI selftest.  
**Visual-test limitation:** This review environment did not provide a running Windows desktop or screenshots. Findings about fixed dimensions, font sizes, theme declarations, and control structure are source-confirmed; actual clipping, contrast on a given monitor, focus behavior, and perceived visual quality require Windows validation.

## Executive summary

The product's UI is functional and carefully engineered in several non-obvious areas: the floating chip has a deliberate hit-testable rounded window shape, the desktop widget avoids activation, localization is built in, and monitor placement accounts for DPI. The main opportunity is not a wholesale widget redesign in isolation: it is to establish a calmer, cohesive visual system across surfaces and improve the smallest text and settings ergonomics.

The visual identity currently combines three different treatments: a dark, shadowed dropdown card; a dark opaque TV-like floating chip; and a translucent desktop overlay with outlined text. Preferences and the editor use native Fluent controls, while the tray panel's own card has a fixed dark fill. That can make the experience feel like several UI generations rather than one product. This is a high-value design opportunity, not a demonstrated functional defect.

## Prioritized findings

### P1 — Unify the visual language across windows

**Type:** Design opportunity / consistency.  
**Evidence:** `src/PTMonitor.App/App.axaml` sets a fixed dark fill (`Border.card`) for the panel and explicit dark chip fills (`floatingChip`, `floatingScreen`); `DesktopWidgetWindow.axaml` uses a 50% black translucent mask; `PreferencesWindow.axaml` and `ServerEditorWindow.axaml` rely mainly on Fluent defaults. Meanwhile `App.axaml` requests `RequestedThemeVariant="Default"`, and README describes light/dark themes.  
**Impact:** Primary panel, optional surfaces, and configuration dialogs can feel like separate apps. A dark panel against a light-mode Preferences window is especially liable to look inconsistent.  
**Recommendation:** Choose a coherent product direction first: either a deliberately dark product surface system (with dialogs styled to match) or OS-adaptive surfaces with semantic theme resources. Define shared surface, text, muted text, border, accent, danger, spacing, and radius tokens, then apply them to every window. Keep any fixed dark widget treatment only where it improves glance readability. Avoid adopting a fashion style without testing both OS themes.

### P1 — Raise the readability floor for small text and graph readouts

**Type:** Evidence-based accessibility/usability concern.  
**Evidence:** `src/PTMonitor.App/App.axaml` sets desktop widget summaries to 10 px and its status dot to 9 px; floating graph rate/arrow labels are 9/8 px; chip arrow labels are 8.5 px. `MainPanelWindow.axaml` includes secondary detail labels at 9.5–10 px. These sit at or below the project's own guideline floor (9.5 px) and are particularly small for glanceable/distance viewing or scaled displays.  
**Impact:** Users with reduced vision, high scaling, or a desktop widget viewed from a distance may struggle to read status and rates. Graph mode has the most constrained surface and weakest text.  
**Recommendation:** Increase secondary text where space allows; treat the graph's tiny labels as the exception to investigate rather than a target. Consider a compact mode that prioritizes the rate and reduces secondary content, configurable/readable at 100–200% scaling. Validate at 100%, 150%, and 200% Windows scaling, plus both supported languages. Do not simply enlarge every glyph within the existing fixed chip without checking clipping.

### P1 — Make Preferences resilient to narrow windows, longer translations, and more servers

**Type:** Evidence-based usability risk; actual failure needs runtime validation.  
**Evidence:** `PreferencesWindow.axaml` fixes the window at 560×500 and prevents resizing, though its content is scrollable. Its server row reserves five columns (`Auto,*,Auto,Auto,Auto`) for a checkbox, name/endpoint, Edit, and Delete with 10 px gaps. The app has English/Chinese labels and displays full endpoint text.  
**Impact:** At high display scaling, narrow screens, long server names/endpoints, or expanded text, the fixed dialog can become cramped. The actions take permanent horizontal space and multiple server rows become harder to scan.  
**Recommendation:** Allow resizing with sensible minimum dimensions, constrain content to the available work area, and let the server row adapt—e.g. row-level overflow menu for secondary actions or a responsive second line—rather than permanently reserving three separate action columns. Test multi-server data with long localized labels, 100/150/200% scaling and keyboard navigation. This is a likely pressure point, not a confirmed rendered overflow.

### P2 — Add clearer information hierarchy and section navigation in Preferences

**Type:** Design opportunity / usability.  
**Evidence:** `PreferencesWindow.axaml` renders all settings and server management as one long `ScrollViewer` / `StackPanel`: servers, poll interval, three independent toggles, floating mode, torrent list mode, and language. Separators provide only limited grouping.  
**Impact:** Settings are harder to scan and revisit as features grow; display-mode and list-mode controls may appear visually detached from the option they configure.  
**Recommendation:** Group settings into named sections (Servers, Updates, Floating displays, Panel, Language), with a concise explanation for non-obvious toggles. If the page grows, consider a modest navigation rail or tab groups, but avoid a settings redesign that adds navigation overhead for the current number of options. Keep the first-run add-server path especially obvious.

### P2 — Clarify interaction affordances and discoverability on the floating surfaces

**Type:** Evidence-based discoverability risk.  
**Evidence:** `FloatingSpeedWindow.axaml.cs` documents a single click as no-op, drag moves, double-click opens the first enabled server web console, and right-click opens its menu. `DesktopWidgetWindow.axaml.cs` uses a similar drag/double-click/right-click model; its lock button appears only on hover, with lock also in the context menu. The chip's tooltip communicates double-click but not the drag or right-click menu.  
**Impact:** These gestures are not self-evident, particularly single-click doing nothing and double-click launching a browser. Users may miss useful actions or discover them accidentally.  
**Recommendation:** Make the primary action and available context actions discoverable without adding permanent visual clutter. Options include a concise first-use hint, a small visible/hover affordance, or a settings help line describing click/drag/right-click behavior. Clearly differentiate “move” from “open” and document that double-click opens the web console. Test with a new user rather than assuming the icon shape communicates intent.

### P2 — Make panel controls and row expansion easier to discover and operate

**Type:** Usability/accessibility opportunity.  
**Evidence:** `MainPanelWindow.axaml` has a small trailing `↗` button with a tooltip; row expansion is wired to `PointerPressed` across a `StackPanel`; filters are four compact radio buttons; footer actions are text rows. Project guidance explicitly exempts the icon-only web UI button if it has a tooltip.  
**Impact:** Tooltips help mouse users but do not provide equal discoverability to keyboard, touch, or first-time users. It may not be obvious that torrent rows expand or that the arrow opens the web UI.  
**Recommendation:** Give rows and the web UI action clear hover/focus states and accessible names; ensure row expansion is keyboard-operable and does not conflict with the nested button. Preserve compactness, but make the icon action's purpose apparent via accessible name and/or a more explicit hover affordance. Verify tab order, focus visibility, Enter/Space behavior, and screen-reader naming. The source establishes the pointer wiring; runtime accessibility behavior was not inspected.

### P2 — Reassess the desktop widget's translucent-mask-plus-outline treatment

**Type:** Subjective design opportunity with evidence-based contrast uncertainty.  
**Evidence:** `DesktopWidgetWindow.axaml` uses a uniformly translucent 50% black window background; `App.axaml` outlines each text run using `OutlinedText` and applies various opacity levels. Its graph and status all live on the desktop wallpaper. Archived verification (`.trellis/tasks/archive/2026-11/11-10-desktop-widget-hover-header/verification.md`) explicitly says Windows checks for wallpaper contrast, languages and 100/150% scaling were pending at that time; it is historical evidence, not proof of today's behavior.  
**Impact:** A mask plus glyph outlines can look visually noisy and can still vary in legibility with wallpaper; the widget may feel less refined than a standard translucent desktop overlay. Actual contrast is background-dependent.  
**Recommendation:** Compare a small set of restrained alternatives on real varied wallpapers: (a) current mask/outline, (b) a subtle rounded translucent card with consistent padding, (c) a compact solid/opaque surface. Prefer one predictable contrast solution instead of relying on a heavy per-glyph outline. Validate over light, dark, detailed, and high-contrast wallpapers before choosing. This is a preference decision, not an objective defect.

### P3 — Standardize spacing, typography, and component feedback states

**Type:** Design opportunity.  
**Evidence:** `App.axaml` contains reusable typography/style classes, but many font sizes, margins, opacities, and colors are specified locally in `MainPanelWindow.axaml` and other view files. The widget and chip use different typography systems (`OutlinedText` versus `TextBlock`) for understandable reasons. The shared styles define selected/hover states in places, but no explicit cross-window visual token system is apparent in the inspected views.  
**Impact:** Fine-grained visual drift accumulates; changes to the design become costly and the product can look inconsistent even where individual controls are sound.  
**Recommendation:** After choosing the broad visual direction, define a compact scale for spacing, type sizes, radii, border opacity, and semantic colors. Apply it incrementally to repeated elements. Ensure hover, pressed, disabled, focus, and selected states are intentional and have adequate contrast. Do not centralize every one-off value or add a design system package just for ceremony.

### P3 — Revisit fixed-height, fixed-width dialog ergonomics

**Type:** Evidence-based responsive-design opportunity.  
**Evidence:** `PreferencesWindow.axaml` uses fixed 560×500 dimensions with `CanResize="False"`; `ServerEditorWindow.axaml` fixes width at 440, sizes to content vertically, and cannot resize. The server editor includes potentially wrapping HTTPS/security explanations and live notice/error text (`ServerEditorWindow.axaml.cs`).  
**Impact:** Long validation/security messages and increased scaling can make the editor taller or more crowded, while users cannot resize it. This may still fit ordinary systems; source inspection alone cannot establish clipping.  
**Recommendation:** Test worst-case validation, certificate, and plain-HTTP warnings at supported scaling factors and small work areas. If cramped, enable resizing with minimum dimensions or put long secondary notices in a wrapping region that respects available height. Keep Save/Cancel consistently visible and keyboard accessible.

## Modern desktop direction (independent of current preferences)

A strong current direction for this small Windows utility would be **quiet, native-feeling, content-first desktop UI**, not maximal glass or decoration:

- Use one consistent light/dark semantic surface system across panel and dialogs, following OS preference unless a clear product reason requires otherwise.
- Reserve accent color for selection, primary action, and status; avoid using opacity alone to distinguish essential labels.
- Use readable type hierarchy and comfortable spacing; preserve compactness only on the glanceable chip where it is part of the use case.
- Make interactive controls clearly interactive with pointer, keyboard-focus, pressed, disabled, and selected states.
- Keep optional desktop widgets unobtrusive, but provide reliable contrast over real wallpaper.
- Favor clear grouping, concise labels, and responsive resizing in configuration windows.
- Use animation sparingly and only to communicate state; the existing hover fade is not itself a problem.

These are recommendations, not a request to copy any one Windows application or adopt a specific Fluent/Mica aesthetic.

## Windows validation checklist

1. Run the application on Windows 10/11 with both light and dark system themes.
2. Check 100%, 150%, and 200% display scaling and a smaller laptop work area.
3. Inspect English and Simplified Chinese, long server display names, long hostnames, multiple server entries, and long warnings/errors.
4. Check the desktop widget over varied wallpapers, with lock/unlock and pointer-hover interactions.
5. Check floating chip number and graph modes, largest rate strings, no-data states, and transparent-corner hit testing.
6. Navigate all windows using keyboard only; inspect focus order/visibility and screen-reader accessible names.
7. Capture screenshots of the panel, Preferences, editor, chip and widget in both themes. Record any actual clipping/contrast defects separately from visual taste.

## Live Windows observation

The application was launched locally with `dotnet run --project src/PTMonitor.App -c Release` on Windows. The process remained responsive. A 2560×1440 desktop capture showed the floating chip rendered at the upper area of the desktop over a photographic wallpaper. The chip is visibly very small at that viewing distance; its dark rounded body and light rate text are readable when inspected, but it has little visual presence and no obvious affordance beyond the numbers. This strengthens the P1/P2 recommendations around readable glanceable sizing and interaction discoverability. The capture also confirms that the chip's transparent rounded-corner treatment is rendering rather than falling back to a square white/opaque rectangle.

The current session did not expose a convenient way to open the tray-owned main panel, Preferences, or server editor without taking over the user's tray interaction, so those windows remain source-reviewed rather than screenshot-verified. The next practical Windows pass should open them from the tray and capture both system themes.

## Verification performed

- `dotnet build -c Release` — passed, 0 errors, 4 warnings: `CS8602` and two `CA1416` warnings in Core plus Avalonia `AVLN3001` for `ServerEditorWindow`.
- `dotnet test tests/PTMonitor.Core.Tests -c Release --no-build` — passed, 156/156.
- `dotnet run --project src/PTMonitor.Cli -c Release --no-build -- --selftest` — passed, 700 checks.
- `git status --short` — no product source changes; report/task artifacts only.
- No Windows UI session/screenshots available, so visual rendering and interactive accessibility remain unverified.
