using Avalonia.Controls;
using PTMonitor.Core.Model;

namespace PTMonitor.App.Services;

/// <summary>
/// Fills the "Open web UI" submenu shared by the desktop widget and the
/// floating chip: one entry per enabled server, in configuration order, each
/// opening that server's own web UI. The parent is disabled when nothing is
/// configured, so it never opens an empty submenu.
/// </summary>
public static class WebConsoleMenu
{
    public static void Fill(MenuItem item)
    {
        // Enabled only, matching the panel: a disabled server is not part of
        // what the agent monitors.
        var servers = AppServices.Instance.Settings.Servers
            .Where(server => server.IsEnabled)
            .ToList();

        item.Header = L10n.S("Open web UI");
        item.IsEnabled = servers.Count > 0;
        item.ItemsSource = servers
            .Select(server =>
            {
                var entry = new MenuItem { Header = server.DisplayName };
                entry.Click += (_, _) => AppServices.Instance.OpenServerWebConsole(server);
                return entry;
            })
            .ToList();
    }
}
