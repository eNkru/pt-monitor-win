using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using PTMonitor.App.Services;
using PTMonitor.Core.Format;
using PTMonitor.Core.Model;
using PTMonitor.Core.Store;

namespace PTMonitor.App.Views;

public sealed class ServerRowItem
{
    public required ServerConfig Server { get; init; }
    public Guid Id => Server.Id;
    public bool IsEnabled
    {
        get => Server.IsEnabled;
        set { }
    }
    public string DisplayName => Server.DisplayName;
    public string Endpoint => $"{(Server.UseTls ? "https" : "http")}://{Server.EndpointDescription} · {Server.Kind.DisplayName()}";
    public string ToggleTip => L10n.S("Enable or disable this server");
    public string EditTip => L10n.S("Edit");
    public string DeleteTip => L10n.S("Delete");
}

public partial class PreferencesWindow : Window
{
    private enum SettingsPage { General, Displays, Servers, About }

    private const string RepositoryUrl = "https://github.com/eNkru/pt-monitor-win";

    private SettingsPage _page = SettingsPage.General;

    public PreferencesWindow()
    {
        InitializeComponent();
        ResizeGrip.Cursor = new Cursor(StandardCursorType.BottomRightCorner);
        KeyDown += (_, e) =>
        {
            if (e.Key is Key.Escape) Close();
        };
        ShowPage(SettingsPage.General);
    }

    protected override void OnOpened(EventArgs e)
    {
        base.OnOpened(e);
        ApplyLocalization();
        Reload();
    }

    private bool _loadingUi;

    // MARK: - Window chrome

    private void OnTitleBarPressed(object? sender, PointerPressedEventArgs e)
    {
        if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed) return;
        BeginMoveDrag(e);
    }

    private void OnResizeGripPressed(object? sender, PointerPressedEventArgs e)
    {
        if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed) return;
        BeginResizeDrag(WindowEdge.SouthEast, e);
    }

    private void OnMinimize(object? sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;

    private void OnClose(object? sender, RoutedEventArgs e) => Close();

    // MARK: - Navigation

    private void OnNavGeneral(object? sender, RoutedEventArgs e) => ShowPage(SettingsPage.General);
    private void OnNavDisplays(object? sender, RoutedEventArgs e) => ShowPage(SettingsPage.Displays);
    private void OnNavServers(object? sender, RoutedEventArgs e) => ShowPage(SettingsPage.Servers);
    private void OnNavAbout(object? sender, RoutedEventArgs e) => ShowPage(SettingsPage.About);

    private void ShowPage(SettingsPage page)
    {
        _page = page;
        PageGeneral.IsVisible = page == SettingsPage.General;
        PageDisplays.IsVisible = page == SettingsPage.Displays;
        PageServers.IsVisible = page == SettingsPage.Servers;
        PageAbout.IsVisible = page == SettingsPage.About;
        NavGeneral.Classes.Set("active", page == SettingsPage.General);
        NavDisplays.Classes.Set("active", page == SettingsPage.Displays);
        NavServers.Classes.Set("active", page == SettingsPage.Servers);
        NavAbout.Classes.Set("active", page == SettingsPage.About);
        // Only General and Displays have restorable defaults.
        ResetPageButton.IsVisible = page is SettingsPage.General or SettingsPage.Displays;
    }

    private void OnResetPage(object? sender, RoutedEventArgs e)
    {
        var settings = AppServices.Instance.Settings;
        if (_page == SettingsPage.General)
        {
            settings.SetAppLanguage(AppLanguage.System);
            L10n.SetLanguage(AppLanguage.System);
            settings.SetPollInterval(2);
            settings.SetShowSpeedsInMenuBar(false);
            ApplyLocalization();
        }
        else if (_page == SettingsPage.Displays)
        {
            settings.SetShowFloatingSpeeds(false);
            settings.SetShowDesktopWidget(false);
            settings.SetFloatingDisplayMode(FloatingDisplayMode.Numbers);
            settings.SetTorrentListMode(TorrentListMode.All);
        }
        Reload();
    }

    // MARK: - Localization

    private void ApplyLocalization()
    {
        _loadingUi = true;
        try
        {
            Title = L10n.S("PT Monitor Preferences");
            RailSubtitle.Text = L10n.S("Preferences");
            LiveLabel.Text = L10n.S("Changes apply live");
            ResetPageButton.Content = L10n.S("Reset page");
            AutomationProperties.SetName(MinButton, L10n.S("Minimize"));
            AutomationProperties.SetName(CloseButton, L10n.S("Close"));

            NavGeneralLabel.Text = L10n.S("General");
            NavDisplaysLabel.Text = L10n.S("Displays");
            NavServersLabel.Text = L10n.S("Servers");
            NavAboutLabel.Text = L10n.S("About");

            GeneralEyebrow.Text = $"01 · {L10n.S("General")}";
            GeneralTitle.Text = L10n.S("General");
            GeneralSubtitle.Text = L10n.S("Language, polling and tray tooltip.");
            LanguageLabel.Text = L10n.S("Language");
            LanguageHint.Text = L10n.S("Applies immediately across the panel, tray and floating surfaces.");
            LangSystem.Content = L10n.S("Follow System");
            LangEnglish.Content = "English";
            LangChinese.Content = "简体中文";
            PollHint.Text = L10n.S("Global interval for polling every enabled server.");
            TrayTipLabel.Text = L10n.S("Show speeds in the tray tooltip");
            TrayTipHint.Text = L10n.S("Shows the current rates in the tray icon tooltip.");

            DisplaysEyebrow.Text = $"02 · {L10n.S("Displays")}";
            DisplaysTitle.Text = L10n.S("Displays");
            DisplaysSubtitle.Text = L10n.S("Floating chip, desktop widget and panel list.");
            PreviewTag.Text = L10n.S("Live preview");
            ChipSectionTitle.Text = L10n.S("Floating chip");
            ChipToggleLabel.Text = L10n.S("Show floating speed window");
            ChipToggleHint.Text = L10n.S("Always-on-top capsule; drag to move, right-click for options, double-click for web UI.");
            FloatingDisplayLabel.Text = L10n.S("Floating display");
            FloatingDisplayHint.Text = L10n.S("Numbers show the rates directly; Graph keeps a 60-second sparkline.");
            FloatingNumbers.Content = L10n.S("Numbers");
            FloatingGraph.Content = L10n.S("Graph");
            WidgetSectionTitle.Text = L10n.S("Desktop widget");
            DesktopWidgetLabel.Text = L10n.S("Show desktop widget");
            DesktopWidgetHint.Text = L10n.S("Sits above desktop icons and below every window; hover to lock.");
            PanelSectionLabel.Text = L10n.S("Panel");
            ListModeLabel.Text = L10n.S("Torrents shown in the panel");
            ListModeHint.Text = L10n.S("Also switchable from the panel's filter bar.");
            ModeAll.Content = L10n.ListMode(TorrentListMode.All);
            ModeDown.Content = L10n.ListMode(TorrentListMode.Downloading);
            ModeUp.Content = L10n.ListMode(TorrentListMode.Uploading);
            ModeActive.Content = L10n.ListMode(TorrentListMode.Active);

            ServersEyebrow.Text = $"03 · {L10n.S("Servers")}";
            ServersTitle.Text = L10n.S("Servers");
            ServersSubtitle.Text = L10n.S("Manage the qBittorrent and Transmission servers.");
            EmptyHelp.Text = L10n.S("No servers configured. Add a qBittorrent or Transmission server to start monitoring.");
            AddServerButton.Content = L10n.S("Add Server…");

            AboutEyebrow.Text = $"04 · {L10n.S("About")}";
            AboutTitle.Text = L10n.S("About");
            AboutSubtitle.Text = L10n.S("Version, privacy and the project repository.");
            VersionLabel.Text = L10n.S("Version");
            PrivacyText.Text = L10n.S("Read-only by design: PT Monitor only polls your servers and keeps credentials on this PC (DPAPI).");
            RepoButton.Content = L10n.S("Open the project repository");
            ToolTip.SetTip(RepoButton, L10n.S("Open the project repository"));
            SecretsWarningText.Text = L10n.S(
                "Stored passwords could not be read (secrets.dat is damaged). Re-enter each password; the old file is kept as secrets.dat.corrupt.");
        }
        finally
        {
            _loadingUi = false;
        }
    }

    private void UpdatePollLabel()
    {
        PollLabel.Text = string.Format(
            L10n.S("Poll every %lld seconds").Replace("%lld", "{0}"),
            (int)AppServices.Instance.Settings.PollInterval);
    }

    private void Reload()
    {
        _loadingUi = true;
        try
        {
            var services = AppServices.Instance;
            var rows = services.Settings.Servers
                .Select(server => new ServerRowItem { Server = server })
                .ToList();
            ServerList.ItemsSource = rows;
            EmptyHelp.IsVisible = rows.Count == 0;
            ServerListCard.IsVisible = rows.Count > 0;

            // A corrupt secrets.dat leaves every stored password unreadable; say so
            // once here instead of letting each server fail on its own.
            var unreadable = services.Secrets.State == SecretStoreState.Unreadable;
            SecretsWarning.IsVisible = unreadable;

            UpdatePollLabel();
            PollInterval.Value = (int)services.Settings.PollInterval;
            ShowSpeedsToggle.IsChecked = services.Settings.ShowSpeedsInMenuBar;
            FloatingSpeedsToggle.IsChecked = services.Settings.ShowFloatingSpeeds;
            DesktopWidgetToggle.IsChecked = services.Settings.ShowDesktopWidget;
            var display = services.Settings.FloatingDisplay;
            FloatingNumbers.IsChecked = display == FloatingDisplayMode.Numbers;
            FloatingGraph.IsChecked = display == FloatingDisplayMode.Graph;
            var mode = services.Settings.TorrentListMode;
            ModeAll.IsChecked = mode == TorrentListMode.All;
            ModeDown.IsChecked = mode == TorrentListMode.Downloading;
            ModeUp.IsChecked = mode == TorrentListMode.Uploading;
            ModeActive.IsChecked = mode == TorrentListMode.Active;
            var language = services.Settings.AppLanguage;
            LangSystem.IsChecked = language == AppLanguage.System;
            LangEnglish.IsChecked = language == AppLanguage.English;
            LangChinese.IsChecked = language == AppLanguage.Chinese;

            var version = typeof(PreferencesWindow).Assembly.GetName().Version;
            VersionValue.Text = version is null
                ? "—"
                : $"{version.Major}.{version.Minor}.{Math.Max(0, version.Build)}";
            UpdatePreview();
        }
        finally
        {
            _loadingUi = false;
        }
    }

    /// <summary>
    /// The Displays preview stage mirrors the current settings: the island
    /// materials, the live aggregate rates and on/off state of each surface.
    /// </summary>
    private void UpdatePreview()
    {
        var services = AppServices.Instance;
        var settings = services.Settings;
        var aggregate = services.Monitor.Aggregate;
        var online = aggregate.OnlineServers > 0;
        var down = online ? RateParts.Split(aggregate.DownSpeed) : ("—", "");
        var up = online ? RateParts.Split(aggregate.UpSpeed) : ("—", "");
        PreviewChipText.Text =
            $"{ByteRateFormatter.DownArrow} {down.Item1} {down.Item2}   {ByteRateFormatter.UpArrow} {up.Item1} {up.Item2}";
        PreviewWidgetDown.Text = $"{ByteRateFormatter.DownArrow} {down.Item1} {down.Item2}";
        PreviewWidgetUp.Text = $"{ByteRateFormatter.UpArrow} {up.Item1} {up.Item2}";
        PreviewChip.Opacity = settings.ShowFloatingSpeeds ? 1 : 0.35;
        PreviewWidget.Opacity = settings.ShowDesktopWidget ? 1 : 0.35;
        PreviewWidgetStatus.Text = L10n.WidgetStatus(
            settings.Servers.Count(server => server.IsEnabled),
            aggregate.OnlineServers,
            aggregate.ActiveTorrents);
    }

    // MARK: - Server actions

    private void OnAddServer(object? sender, RoutedEventArgs e) => OpenEditor(null);

    private void OnEditServer(object? sender, RoutedEventArgs e)
    {
        if ((sender as Control)?.DataContext is ServerRowItem row) OpenEditor(row.Server);
    }

    private void OpenEditor(ServerConfig? existing)
    {
        var editor = new ServerEditorWindow(existing);
        editor.ShowDialog(this);
        editor.Closed += (_, _) => Reload();
    }

    private void OnToggleServer(object? sender, RoutedEventArgs e)
    {
        if ((sender as Control)?.DataContext is not ServerRowItem row) return;
        AppServices.Instance.Settings.SetEnabled(!row.Server.IsEnabled, row.Id);
        Reload();
    }

    private void OnDeleteServer(object? sender, RoutedEventArgs e)
    {
        if ((sender as Control)?.DataContext is not ServerRowItem row) return;
        AppServices.Instance.Settings.Delete(row.Server.Id);
        AppServices.Instance.Secrets.Delete(row.Server.Id);
        Reload();
    }

    // MARK: - Preferences

    private void OnPollIntervalChanged(object? sender, NumericUpDownValueChangedEventArgs e)
    {
        if (IsLoaded is false || _loadingUi) return;
        if (e.NewValue is { } value) AppServices.Instance.Settings.SetPollInterval((double)value);
        UpdatePollLabel();
    }

    private void OnShowSpeedsToggled(object? sender, RoutedEventArgs e)
    {
        AppServices.Instance.Settings.SetShowSpeedsInMenuBar(ShowSpeedsToggle.IsChecked == true);
    }

    private void OnFloatingSpeedsToggled(object? sender, RoutedEventArgs e)
    {
        AppServices.Instance.Settings.SetShowFloatingSpeeds(FloatingSpeedsToggle.IsChecked == true);
        UpdatePreview();
    }

    private void OnDesktopWidgetToggled(object? sender, RoutedEventArgs e)
    {
        AppServices.Instance.Settings.SetShowDesktopWidget(DesktopWidgetToggle.IsChecked == true);
        UpdatePreview();
    }

    private void OnFloatingDisplayClicked(object? sender, RoutedEventArgs e)
    {
        var mode = sender == FloatingGraph ? FloatingDisplayMode.Graph : FloatingDisplayMode.Numbers;
        AppServices.Instance.Settings.SetFloatingDisplayMode(mode);
    }

    private void OnListModeClicked(object? sender, RoutedEventArgs e)
    {
        var mode = sender switch
        {
            _ when sender == ModeAll => TorrentListMode.All,
            _ when sender == ModeDown => TorrentListMode.Downloading,
            _ when sender == ModeUp => TorrentListMode.Uploading,
            _ when sender == ModeActive => TorrentListMode.Active,
            _ => TorrentListMode.All,
        };
        AppServices.Instance.Settings.SetTorrentListMode(mode);
    }

    private void OnLanguageClicked(object? sender, RoutedEventArgs e)
    {
        if (_loadingUi) return;
        var language = sender == LangChinese
            ? AppLanguage.Chinese
            : sender == LangEnglish
                ? AppLanguage.English
                : AppLanguage.System;
        if (AppServices.Instance.Settings.AppLanguage == language)
        {
            Reload();
            return;
        }
        // Applies immediately: every window re-localizes when it next opens.
        AppServices.Instance.Settings.SetAppLanguage(language);
        L10n.SetLanguage(language);
        ApplyLocalization();
        Reload();
    }

    private void OnOpenRepo(object? sender, RoutedEventArgs e)
    {
        try
        {
            UrlLauncher.Open(new Uri(RepositoryUrl));
        }
        catch
        {
            // A cosmetic external link failure must never take the window down.
        }
    }
}
