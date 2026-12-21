using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using PTMonitor.App.Services;
using PTMonitor.Core.Format;
using PTMonitor.Core.Model;

namespace PTMonitor.App.Views;

/// <summary>One per-server line shown while the chip is hovered.</summary>
public sealed record ChipServerLine(string Name, bool Online, long Down, long Up);

/// <summary>
/// Optional always-on-top island capsule with the aggregate down/up rates. A
/// drag moves the chip and persists the new position, a double left-click opens
/// the web console in the default browser, a right-click opens a menu (one
/// entry per enabled server / hide / quit). A single click does nothing.
/// Hovering expands the capsule to show the per-server breakdown and the
/// gesture hint (numbers mode only).
/// </summary>
public partial class FloatingSpeedWindow : Window
{
    private const double EdgeGap = 12;
    private const double DragThreshold = 4;
    // Two clicks are one double click when they land in the same spot within
    // this window. The platform double-click time is not used: the chip
    // captures the pointer while it is pressed, so the native double-click
    // message cannot be relied on.
    private const ulong DoubleClickIntervalMs = 400;
    private const double DoubleClickRadius = 6;
    // Island geometry (logical px). Height is content-driven; the rest capsule
    // is a pill (radius = height / 2), the graph and the hover-expanded card are
    // rounded cards.
    private const double NumbersWidth = 300;
    private const double GraphWidth = 340;
    private const double GraphHeight = 138;
    private const double CardCornerRadius = 32;
    // The transparent ring around the body: the Win32 window region needs room
    // to clip the corners without touching the antialiased edge (WindowShape).
    private const double WindowMargin = 2;

    private FloatingDisplayMode _displayMode = FloatingDisplayMode.Numbers;
    private bool _hovered;
    private IReadOnlyList<ChipServerLine> _serverLines = [];

    private PointerPressedEventArgs? _pressArgs;
    private Point _pressPoint;
    private bool _pressed;
    private bool _dragged;
    // The last completed click, so the next one can be paired with it.
    private ulong? _lastClickTime;
    private Point _lastClickPoint;

    // The menu is built in code: the server entries follow the configuration
    // and change with it, which XAML cannot express.
    private readonly MenuItem _hideItem = new();
    private readonly MenuItem _quitItem = new();

    public FloatingSpeedWindow()
    {
        InitializeComponent();
        // The system hand cursor: the OS owns the shape, the app does not.
        Cursor = new Cursor(StandardCursorType.Hand);
        BuildMenu();
        // Size changes (mode switch, hover expand) and DPI changes (another
        // monitor) both alter the window region.
        Chip.SizeChanged += (_, _) => ApplyShape();
        ScalingChanged += (_, _) => ApplyShape();
    }

    private void BuildMenu()
    {
        _hideItem.Click += (_, _) => AppServices.Instance.HideFloatingSpeedWindow();
        _quitItem.Click += (_, _) => AppServices.Instance.Quit();
        Chip.ContextMenu = new ContextMenu();
    }

    protected override void OnOpened(EventArgs e)
    {
        base.OnOpened(e);
        ApplyLocalization();
        ApplyGeometry();
        Place();
        ApplyShape();
    }

    /// <summary>
    /// Clips the window to the capsule's rounded shape, so the transparent
    /// corners do not swallow clicks meant for the window underneath. A failure
    /// is harmless: the chip is then simply a rectangle.
    /// </summary>
    private void ApplyShape()
    {
        var width = Chip.Bounds.Width;
        var height = Chip.Bounds.Height;
        if (width <= 1 || height <= 1) return;

        // The rest capsule is a pill; graph mode and the hover-expanded card
        // use one rounded card radius.
        var radius = _displayMode == FloatingDisplayMode.Graph || _hovered
            ? CardCornerRadius
            : Math.Min(height / 2, 40);
        var corners = new CornerRadius(radius);
        if (!Chip.CornerRadius.Equals(corners)) Chip.CornerRadius = corners;

        if (!WindowShape.IsSupported) return;
        var handle = TryGetPlatformHandle()?.Handle ?? IntPtr.Zero;
        if (handle == IntPtr.Zero) return;
        var scaling = RenderScaling;
        WindowShape.ApplyRoundedRect(
            handle,
            (int)Math.Round(width * scaling),
            (int)Math.Round(height * scaling),
            (int)Math.Round(radius * scaling));
    }

    /// <summary>Re-applies the localized title, hint and menu after a language change.</summary>
    public void RefreshLocalization() => ApplyLocalization();

    /// <summary>Writes the aggregate rates; an offline aggregate renders a dash.</summary>
    public void ShowRates(long down, long up, bool online)
    {
        SetRate(DownText, DownUnit, down, online);
        SetRate(UpText, UpUnit, up, online);
        SetRate(GraphDownText, GraphDownUnit, down, online);
        SetRate(GraphUpText, GraphUpUnit, up, online);
    }

    private static void SetRate(TextBlock value, TextBlock unit, long rate, bool online)
    {
        if (!online)
        {
            value.Text = "—";
            unit.Text = "";
            return;
        }
        var (number, suffix) = RateParts.Split(rate);
        value.Text = number;
        unit.Text = suffix;
    }

    /// <summary>Pushes the per-server lines shown while the chip is hovered.</summary>
    public void ShowServers(IReadOnlyList<ChipServerLine> lines)
    {
        _serverLines = lines;
        if (_displayMode == FloatingDisplayMode.Numbers && _hovered) BuildServerLines();
    }

    private void BuildServerLines()
    {
        ServerLines.Children.Clear();
        foreach (var line in _serverLines)
        {
            var row = new Grid
            {
                ColumnDefinitions = new ColumnDefinitions("*,Auto"),
                ColumnSpacing = 10,
            };
            var name = new TextBlock { Text = line.Name };
            name.Classes.Add("islandName");
            Grid.SetColumn(name, 0);
            row.Children.Add(name);

            var rate = new TextBlock();
            rate.Classes.Add("islandServerRate");
            if (line.Online)
            {
                var (downValue, downUnit) = RateParts.Split(line.Down);
                var (upValue, upUnit) = RateParts.Split(line.Up);
                rate.Text = $"{ByteRateFormatter.DownArrow} {downValue} {downUnit}  {ByteRateFormatter.UpArrow} {upValue} {upUnit}";
            }
            else
            {
                rate.Text = L10n.S("Offline");
                rate.Foreground = new SolidColorBrush(Color.Parse("#73FFFFFF"));
            }
            Grid.SetColumn(rate, 1);
            row.Children.Add(rate);
            ServerLines.Children.Add(row);
        }
        
    }

    /// <summary>Switches between the numeric readout and the rolling graph.</summary>
    public void SetDisplayMode(FloatingDisplayMode mode)
    {
        _displayMode = mode;
        ApplyGeometry();
    }

    private void ApplyGeometry()
    {
        var graph = _displayMode == FloatingDisplayMode.Graph;
        GraphView.IsVisible = graph;
        NumbersView.IsVisible = !graph;
        Chip.Width = graph ? GraphWidth : NumbersWidth;
        Graph.Height = graph ? GraphHeight : double.NaN;
        if (graph) CollapseHover(apply: false);
        else HoverPanel.IsVisible = _hovered;
        ApplyShape();
    }

    /// <summary>Appends one sample to the rolling graph.</summary>
    public void PushSample(long down, long up) => Graph.Push(down, up);

    // MARK: - Hover breakdown

    private void OnPointerEntered(object? sender, PointerEventArgs e)
    {
        if (_displayMode != FloatingDisplayMode.Numbers || _dragged) return;
        _hovered = true;
        HoverPanel.IsVisible = true;
        BuildServerLines();
        ApplyShape();
    }

    private void OnPointerExited(object? sender, PointerEventArgs e)
    {
        // Never collapse in the middle of a press or drag: the pointer
        // deliberately leaves the chip while it is being moved.
        if (_pressed || _dragged) return;
        CollapseHover();
    }

    private void CollapseHover(bool apply = true)
    {
        if (!_hovered) return;
        _hovered = false;
        HoverPanel.IsVisible = false;
        if (apply) ApplyShape();
    }

    // MARK: - Gesture

    private void OnPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed) return;
        _pressed = true;
        _dragged = false;
        _pressPoint = e.GetPosition(this);
        _pressArgs = e;
        // Capture on the chip so moves still arrive if the press landed on a
        // child (a digit or the graph) or the cursor leaves the square.
        e.Pointer.Capture(Chip);
    }

    private void OnPointerMoved(object? sender, PointerEventArgs e)
    {
        if (!_pressed || _dragged) return;
        if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed) return;

        var delta = e.GetPosition(this) - _pressPoint;
        if (Math.Abs(delta.X) < DragThreshold && Math.Abs(delta.Y) < DragThreshold) return;

        // Hand the press to the window manager; the move loop owns the pointer
        // until the drag ends, so the click path is skipped. A drag also
        // breaks a click pair: it is not a click at all.
        _dragged = true;
        _pressed = false;
        _lastClickTime = null;
        if (_pressArgs is { } args) BeginMoveDrag(args);
        SavePosition();
        // The pointer may have left the chip during the move.
        CollapseHover();
    }

    private void OnPointerReleased(object? sender, PointerReleasedEventArgs e)
    {
        var wasClick = _pressed && !_dragged;
        if (_dragged) SavePosition();
        _pressed = false;
        _dragged = false;
        _pressArgs = null;
        e.Pointer.Capture(null);
        if (!wasClick) return;

        // A single click does nothing: the chip is a drag handle and a
        // launcher, not a panel toggle. Two quick clicks in the same spot
        // open the web console in the default browser.
        if (IsDoubleClick(e.Timestamp))
        {
            // A third click must not open a second browser tab.
            _lastClickTime = null;
            AppServices.Instance.OpenFirstServerWebConsole();
            return;
        }
        _lastClickTime = e.Timestamp;
        _lastClickPoint = _pressPoint;
    }

    /// <summary>
    /// Whether the click that just ended pairs with the previous one: same
    /// spot, close enough in time.
    /// </summary>
    private bool IsDoubleClick(ulong timestamp)
    {
        if (_lastClickTime is not { } last) return false;
        if (timestamp < last || timestamp - last > DoubleClickIntervalMs) return false;
        return Distance(_pressPoint, _lastClickPoint) <= DoubleClickRadius;
    }

    private static double Distance(Point a, Point b)
    {
        var dx = a.X - b.X;
        var dy = a.Y - b.Y;
        return Math.Sqrt(dx * dx + dy * dy);
    }

    // MARK: - Placement

    private void Place()
    {
        var screens = Screens?.All;
        var settings = AppServices.Instance.Settings;

        var target = screens?.FirstOrDefault(screen =>
                settings.FloatingPositionX is { } x
                && settings.FloatingPositionY is { } y
                && screen.WorkingArea.Contains(new PixelPoint(x, y)))
            ?? Screens?.Primary;

        var workArea = target?.WorkingArea ?? new PixelRect(0, 0, 1920, 1040);
        var scaling = RenderScaling;
        var gap = EdgeGap * scaling;

        // SizeToContent leaves Bounds empty until the first layout pass, so use
        // a fallback and scale the logical size to physical pixels.
        var width = (Bounds.Width > 1 ? Bounds.Width : NumbersWidth + WindowMargin * 2) * scaling;
        var height = (Bounds.Height > 1 ? Bounds.Height : 84 + WindowMargin * 2) * scaling;

        double x, y;
        if (settings.FloatingPositionX is { } savedX && settings.FloatingPositionY is { } savedY
            && target is not null)
        {
            x = savedX;
            y = savedY;
        }
        else
        {
            x = workArea.Right - width - gap;
            y = workArea.Bottom - height - gap;
        }

        var minX = workArea.X + gap;
        var maxX = Math.Max(minX, workArea.Right - width - gap);
        var minY = workArea.Y + gap;
        var maxY = Math.Max(minY, workArea.Bottom - height - gap);
        Position = new PixelPoint((int)Math.Clamp(x, minX, maxX), (int)Math.Clamp(y, minY, maxY));
    }

    private void SavePosition() =>
        AppServices.Instance.Settings.SetFloatingPosition(Position.X, Position.Y);

    private void ApplyLocalization()
    {
        Title = L10n.S("PT Monitor speeds");
        // Glyphs, not words — taken from the formatter so they cannot drift
        // from the panel's arrows.
        DownArrow.Text = ByteRateFormatter.DownArrow;
        UpArrow.Text = ByteRateFormatter.UpArrow;
        GraphDownArrow.Text = ByteRateFormatter.DownArrow;
        GraphUpArrow.Text = ByteRateFormatter.UpArrow;
        HoverHint.Text = L10n.S("Drag to move · Right-click for options · Double-click for web UI");
        GraphStartLabel.Text = L10n.S("60s ago");
        GraphEndLabel.Text = L10n.S("now");
        if (_hovered) BuildServerLines();
        RefreshMenu();
    }

    /// <summary>
    /// Rebuilds the whole item list: the server entries follow the
    /// configuration, so adding, removing, renaming, enabling or disabling a
    /// server shows up without a restart, and the labels follow the language.
    /// The items are flat — a parent menu item would run its own click handler
    /// on every child click.
    /// </summary>
    private void RefreshMenu()
    {
        _hideItem.Header = L10n.S("Hide floating speed window");
        _quitItem.Header = L10n.S("Quit PT Monitor");

        var entries = WebConsoleMenu.Build();
        var items = new List<object>(entries);
        items.Add(_hideItem);
        // The divider separates the server entries from the fixed items, so it
        // is only there when a server entry exists.
        if (entries.Count > 0) items.Add(new Separator());
        items.Add(_quitItem);
        Chip.ContextMenu!.ItemsSource = items;
    }
}
