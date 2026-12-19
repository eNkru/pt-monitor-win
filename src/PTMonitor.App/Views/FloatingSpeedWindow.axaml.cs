using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using PTMonitor.App.Services;
using PTMonitor.Core.Format;
using PTMonitor.Core.Model;

namespace PTMonitor.App.Views;

/// <summary>
/// Optional always-on-top chip with the aggregate down/up rates. A drag moves
/// the chip and persists the new position, a double left-click opens the web
/// console in the default browser, a right-click opens a menu (one entry per
/// enabled server / hide / quit). A single click does nothing.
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
    // The body's size and corner radius, and the window it lives in: the 2 px
    // ring gives the Win32 window region room to clip the corners without
    // touching the antialiased edge of the body (see WindowShape).
    private const double ChipWidth = 96;
    private const double ChipHeight = 68;
    private const double ChipCornerRadius = 12;
    private const double WindowMargin = 2;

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
        // The region is in device pixels, so a DPI change (dragging the chip to
        // another monitor) leaves a stale shape behind unless it is re-applied.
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
        Place();
        ApplyShape();
    }

    /// <summary>
    /// Clips the window to the chip's rounded shape, so the transparent corners
    /// do not swallow clicks meant for the window underneath. A failure is
    /// harmless: the chip is then simply a rectangle, as it was before.
    /// </summary>
    private void ApplyShape()
    {
        if (!WindowShape.IsSupported) return;
        var handle = TryGetPlatformHandle()?.Handle ?? IntPtr.Zero;
        if (handle == IntPtr.Zero) return;
        // The region is the body's shape, one pixel larger on every side: a
        // region's edge is aliased, so it must stay outside the body's
        // antialiased edge instead of cutting it.
        var scaling = RenderScaling;
        WindowShape.ApplyRoundedRect(
            handle,
            (int)Math.Round(ChipWidth * scaling),
            (int)Math.Round(ChipHeight * scaling),
            (int)Math.Round(ChipCornerRadius * scaling));
    }

    /// <summary>Re-applies the localized title, tooltip and menu after a language change.</summary>
    public void RefreshLocalization() => ApplyLocalization();

    /// <summary>Writes the aggregate rates; an offline aggregate renders a dash.
    /// The chip uses the compact form: a circle has far less usable width than
    /// a square, and the widest long form (<c>1023 B/s</c>) would be clipped by
    /// the curve.</summary>
    public void ShowRates(long down, long up, bool online)
    {
        var downText = online ? ByteRateFormatter.RateCompact(down) : "—";
        var upText = online ? ByteRateFormatter.RateCompact(up) : "—";
        DownText.Text = downText;
        UpText.Text = upText;
        // The graph-mode corner readout mirrors the numbers-mode readout.
        GraphDownText.Text = downText;
        GraphUpText.Text = upText;
    }

    /// <summary>Switches between the numeric readout and the rolling graph.</summary>
    public void SetDisplayMode(FloatingDisplayMode mode)
    {
        var graph = mode == FloatingDisplayMode.Graph;
        NumbersView.IsVisible = !graph;
        Graph.IsVisible = graph;
        GraphRates.IsVisible = graph;
    }

    /// <summary>Appends one sample to the rolling graph.</summary>
    public void PushSample(long down, long up) => Graph.Push(down, up);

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
        var width = (Bounds.Width > 1 ? Bounds.Width : ChipWidth + WindowMargin * 2) * scaling;
        var height = (Bounds.Height > 1 ? Bounds.Height : ChipHeight + WindowMargin * 2) * scaling;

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
        ToolTip.SetTip(Chip, L10n.S("Drag to move · Right-click for options · Double-click for web UI"));
        // Glyphs, not words — taken from the formatter so they cannot drift
        // from the panel's arrows.
        DownArrow.Text = ByteRateFormatter.DownArrow;
        UpArrow.Text = ByteRateFormatter.UpArrow;
        GraphDownArrow.Text = ByteRateFormatter.DownArrow;
        GraphUpArrow.Text = ByteRateFormatter.UpArrow;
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
