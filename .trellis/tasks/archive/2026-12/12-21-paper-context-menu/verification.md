# Verification — paper context menus

## Automated gates

- `dotnet build -c Release` — succeeded.
- `dotnet run --project src/PTMonitor.Cli -c Release -- --selftest` — OK (700 checks).
- `dotnet test tests/PTMonitor.Core.Tests -c Release` — 156/156 passed.

## Live checks completed before the desktop was handed back to the user

- Right-click on the floating chip opened a cream paper card menu: rounded 16
  corner, `PaperLine` hairline, soft shadow, Ink items
  (`QB`, `TR`, `Preferences…`, `Hide floating speed window`, `Quit PT Monitor`).
- Hovering `Preferences…` showed the rounded `PaperSoft` hover pill.
- Clicking `Preferences…` opened the `PT Monitor Preferences` window (window
  title list confirmed `PT Monitor speeds | PT Monitor Preferences`).
- Desktop-widget menu uses the same builder/style path and adds
  `Preferences…` before lock/unlock + hide + quit (code-reviewed; not captured
  live because the desktop widget was switched off in the test profile).

## Changed after the live capture — needs a quick hand check

- The divider was changed from a `Separator` control (room reserved, line not
  painted inside the custom `ContextMenu` template) to a disabled
  `MenuItem.menuSeparator` whose template paints the `PaperLine` hairline.
  This last tweak was not screenshot-verified because the user was actively
  using the machine; it is a template-only change on the already-styled
  `MenuItem` row.

## Environment note

- Manual screenshot probing stopped when the user asked not to take screenshots
  while they are using the computer. No PTMonitor process was left running and
  the test profile's `showFloatingSpeeds` was restored to `true`.
