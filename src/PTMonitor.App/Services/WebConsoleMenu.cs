using Avalonia.Controls;

namespace PTMonitor.App.Services;

/// <summary>
/// Builds the per-server web-UI entries shared by the desktop widget and the
/// floating chip: one top-level item per enabled server, in configuration
/// order, each opening that server's own web UI.
/// </summary>
/// <remarks>
/// The builder returns the entries and never takes a container. That is the
/// point: <c>MenuItem.Click</c> is a bubbling routed event, so a click on a
/// child entry runs the handlers of its ancestors too. A parent that carried
/// its own <c>Click</c> action therefore fired on every child click — clicking
/// a server opened that server *and* the first enabled one. With no container
/// to hand over, that shape cannot be expressed again.
/// </remarks>
public static class WebConsoleMenu
{
    public static IReadOnlyList<MenuItem> Build()
    {
        // Enabled only, matching the panel: a disabled server is not part of
        // what the agent monitors. Nothing configured means no entries at all,
        // not a disabled placeholder.
        return AppServices.Instance.Settings.Servers
            .Where(server => server.IsEnabled)
            .Select(server =>
            {
                var entry = new MenuItem { Header = server.DisplayName };
                entry.Click += (_, e) =>
                {
                    AppServices.Instance.OpenServerWebConsole(server);
                    // Defensive: the entries are top-level today, so there is
                    // no ancestor handler. Keep the click from reaching one if
                    // they are ever nested again.
                    e.Handled = true;
                };
                return entry;
            })
            .ToList();
    }
}
