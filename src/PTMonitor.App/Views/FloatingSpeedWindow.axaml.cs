using System.Diagnostics;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Threading;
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
/// <para>
/// The capsule hugs its data at rest and morphs like Shima's island: the size
/// and corner radius are spring-driven targets measured from the content, with
/// the horizontal centre held fixed and the height lagging the width. Hovering
/// (Numbers mode) expands the capsule to show the per-server breakdown and the
/// gesture hint; Graph mode is a fixed 340x138 rounded card.
/// </para>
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

    // Island geometry (logical px). The body size is set from code-behind; the
    // Graph content box is 2 px smaller than its 340x138 body because the
    // border takes 1 px on each side.
    private const double GraphWidth = 340;
    private const double GraphHeight = 138;
    private const double GraphCornerRadius = 30;
    private const double HoverCornerRadius = 32;
    private const double MinNumbersWidth = 108;
    private const double MaxHoverWidth = 360;
    private const double IslandBorder = 2;
    // The transparent ring around the body: the Win32 window region needs room
    // to clip the corners without touching the antialiased edge (WindowShape).
    private const double WindowMargin = 2;

    // Spring parameters (see the Shima design notes: width leads, height lags,
    // expand overshoots ~8 %, shrink returns flat and faster).
    private const double SpringWidth = 520;
    private const double SpringHeight = 360;
    private const double SpringRadius = 520;
    private const double ExpandingZeta = 0.62;
    private const double ShrinkingZeta = 0.92;
    // Leaving the capsule collapses it only after this grace period, so a
    // transient pointer exit while the window morphs under the cursor cannot
    // make the chip flicker open/closed.
    private const int CollapseGraceMs = 150;
    // The widest form of a rate (see Services/RateParts): the rest capsule is
    // sized for this, so value updates never resize the window.
    private const string WidestRateValue = "1023";
    private const string WidestRateUnit = "B/s";

    private FloatingDisplayMode _displayMode = FloatingDisplayMode.Numbers;
    private bool _hovered;
    private bool _opened;
    private IReadOnlyList<ChipServerLine> _serverLines = [];

    // Animated geometry. Width/height are body sizes (logical px); radius is
    // the corner radius. Targets are recomputed from the content.
    private double _width;
    private double _height;
    private double _radius;
    private double _targetWidth;
    private double _targetHeight;
    private double _targetRadius;
    private double _velocityWidth;
    private double _velocityHeight;
    private double _velocityRadius;
    private bool _expandingWidth;
    private bool _expandingHeight;
    private bool _expandingRadius;
    private long? _lastTick;

    // The horizontal centre in device pixels: the capsule grows and collapses
    // around it, so it never drifts to one side.
    private double _centerX;
    private bool _hasCenter;

    private readonly DispatcherTimer _animation;
    private readonly DispatcherTimer _collapseTimer;

    private PointerPressedEventArgs? _pressArgs;
    private Point _pressPoint;
    private bool _pressed;
    private bool _dragged;
    // The last completed click, so the next one can be paired with it.
    private ulong? _lastClickTime;
    private Point _lastClickPoint;

    // The menu is built in code: the server entries follow the configuration
    // and change with it, which XAML cannot express.
    private readonly MenuItem _preferencesItem = new();
    private readonly MenuItem _hideItem = new();
    private readonly MenuItem _quitItem = new();

    public FloatingSpeedWindow()
    {
        InitializeComponent();
        // The system hand cursor: the OS owns the shape, the app does not.
        Cursor = new Cursor(StandardCursorType.Hand);
        BuildMenu();
        _animation = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(16) };
        _animation.Tick += OnAnimationTick;
        _collapseTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(CollapseGraceMs) };
        _collapseTimer.Tick += OnCollapseGraceElapsed;
        // A DPI change (dragging the chip to another monitor) leaves a stale
        // region unless it is re-applied.
        ScalingChanged += (_, _) => ApplyShape();
    }

    private void BuildMenu()
    {
        _preferencesItem.Click += (_, _) => AppServices.Instance.ShowPreferences();
        _hideItem.Click += (_, _) => AppServices.Instance.HideFloatingSpeedWindow();
        _quitItem.Click += (_, _) => AppServices.Instance.Quit();
        Chip.ContextMenu = new ContextMenu();
    }

    protected override void OnOpened(EventArgs e)
    {
        base.OnOpened(e);
        ApplyLocalization();
        _opened = true;
        UpdateTargets(animate: false);
        Place();
        CaptureCenter();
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
        // Rest geometry is sized for the widest rate form, so new values never
        // resize the capsule.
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
        if (_displayMode == FloatingDisplayMode.Numbers && _hovered)
        {
            // Only the text inside the expanded card changes; the hover width
            // was measured on enter and stays put while rates tick.
            BuildServerLines();
        }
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
                // Compact form (1.2M / 340K) keeps the breakdown narrow.
                rate.Text = $"{ByteRateFormatter.DownArrow} {ByteRateFormatter.Rate(line.Down)}  {ByteRateFormatter.UpArrow} {ByteRateFormatter.Rate(line.Up)}";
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
        UpdateTargets(animate: true);
    }

    /// <summary>Appends one sample to the rolling graph.</summary>
    public void PushSample(long down, long up) => Graph.Push(down, up);

    // MARK: - Sizing + morph

    /// <summary>
    /// Recomputes the target body size and radius from the current mode, hover
    /// state and content, then snaps (first open) or springs to it.
    /// </summary>
    private void UpdateTargets(bool animate)
    {
        var graph = _displayMode == FloatingDisplayMode.Graph;
        GraphView.IsVisible = graph;
        NumbersView.IsVisible = !graph;

        double targetWidth, targetHeight, targetRadius;
        if (graph)
        {
            CollapseHover(apply: false);
            targetWidth = GraphWidth;
            targetHeight = GraphHeight;
            targetRadius = GraphCornerRadius;
        }
        else
        {
            var content = MeasureNumbers(_hovered);
            targetWidth = content.Width + IslandBorder;
            targetHeight = content.Height + IslandBorder;
            if (_hovered) targetWidth = Math.Min(targetWidth, MaxHoverWidth);
            targetWidth = Math.Max(targetWidth, MinNumbersWidth);
            targetRadius = _hovered ? HoverCornerRadius : targetHeight / 2;
        }
        SetTargets(targetWidth, targetHeight, targetRadius, animate);
    }

    /// <summary>
    /// Natural size of the Numbers content: the two rate rows, plus the hover
    /// breakdown when it is shown. Measured unconstrained so the capsule can
    /// shrink to its data instead of filling a fixed width.
    /// </summary>
    private Size MeasureNumbers(bool hovered)
    {
        // Measure the rate rows with the widest possible rate form so the rest
        // capsule keeps one size for every value ("0 B/s" up to "1023 B/s").
        var downValue = DownText.Text;
        var downUnit = DownUnit.Text;
        var upValue = UpText.Text;
        var upUnit = UpUnit.Text;
        DownText.Text = WidestRateValue;
        DownUnit.Text = WidestRateUnit;
        UpText.Text = WidestRateValue;
        UpUnit.Text = WidestRateUnit;
        RateRows.Measure(Size.Infinity);
        var width = RateRows.DesiredSize.Width;
        var height = RateRows.DesiredSize.Height;
        DownText.Text = downValue;
        DownUnit.Text = downUnit;
        UpText.Text = upValue;
        UpUnit.Text = upUnit;

        if (hovered)
        {
            // Measure the hidden hover panel directly (no IsVisible toggle, so
            // no transient layout/hit-test change under the pointer).
            HoverPanel.Measure(Size.Infinity);
            var hover = HoverPanel.DesiredSize;
            width = Math.Max(width, hover.Width);
            height += hover.Height;
        }
        return new Size(width, height);
    }

    private void SetTargets(double width, double height, double radius, bool animate)
    {
        var changed = Math.Abs(width - _targetWidth) > 0.01
            || Math.Abs(height - _targetHeight) > 0.01
            || Math.Abs(radius - _targetRadius) > 0.01;
        _targetWidth = width;
        _targetHeight = height;
        _targetRadius = radius;

        if (!animate || !_opened)
        {
            _width = width;
            _height = height;
            _radius = radius;
            _velocityWidth = _velocityHeight = _velocityRadius = 0;
            _animation.Stop();
            ApplyGeometry();
            return;
        }
        if (!changed) return;

        _expandingWidth = width >= _width;
        _expandingHeight = height >= _height;
        _expandingRadius = radius >= _radius;
        // Reverse interrupt: keep a little momentum, not all of it, or the
        // capsule visibly carries on the wrong way before turning around.
        if (Math.Abs(_velocityWidth) > 1 && Math.Sign(_velocityWidth) != Math.Sign(width - _width))
            _velocityWidth *= 0.35;
        if (Math.Abs(_velocityHeight) > 1 && Math.Sign(_velocityHeight) != Math.Sign(height - _height))
            _velocityHeight *= 0.35;
        if (Math.Abs(_velocityRadius) > 1 && Math.Sign(_velocityRadius) != Math.Sign(radius - _radius))
            _velocityRadius *= 0.35;

        if (!_animation.IsEnabled)
        {
            _lastTick = null;
            _animation.Start();
        }
    }

    private void OnAnimationTick(object? sender, EventArgs e)
    {
        var now = Stopwatch.GetTimestamp();
        var dt = _lastTick is { } last
            ? (now - last) / (double)Stopwatch.Frequency
            : 1.0 / 60.0;
        _lastTick = now;
        dt = Math.Clamp(dt, 0.004, 0.045);
        var steps = dt > 0.022 ? 2 : 1;
        var step = dt / steps;
        for (var i = 0; i < steps; i++)
        {
            Step(ref _width, ref _velocityWidth, _targetWidth, SpringWidth, _expandingWidth, step);
            Step(ref _height, ref _velocityHeight, _targetHeight, SpringHeight, _expandingHeight, step);
            Step(ref _radius, ref _velocityRadius, _targetRadius, SpringRadius, _expandingRadius, step);
        }

        if (Math.Abs(_width - _targetWidth) < 0.25
            && Math.Abs(_height - _targetHeight) < 0.25
            && Math.Abs(_radius - _targetRadius) < 0.25
            && Math.Abs(_velocityWidth) < 1.5
            && Math.Abs(_velocityHeight) < 1.5
            && Math.Abs(_velocityRadius) < 1.5)
        {
            _width = _targetWidth;
            _height = _targetHeight;
            _radius = _targetRadius;
            _velocityWidth = _velocityHeight = _velocityRadius = 0;
            _animation.Stop();
        }
        ApplyGeometry();
    }

    private static void Step(ref double value, ref double velocity, double target, double stiffness, bool expanding, double dt)
    {
        var zeta = expanding ? ExpandingZeta : ShrinkingZeta;
        var damping = zeta * 2 * Math.Sqrt(stiffness);
        var acceleration = -stiffness * (value - target) - damping * velocity;
        velocity += acceleration * dt;
        value += velocity * dt;
    }

    private void ApplyGeometry()
    {
        var width = Math.Max(8, _width);
        var height = Math.Max(8, _height);
        Chip.Width = width;
        Chip.Height = height;
        Chip.CornerRadius = new CornerRadius(Math.Max(0, _radius));
        if (_hasCenter)
        {
            var scaling = RenderScaling > 0 ? RenderScaling : 1.0;
            var left = (int)Math.Round(_centerX - (width + WindowMargin * 2) * scaling / 2);
            var position = Position;
            if (position.X != left) Position = new PixelPoint(left, position.Y);
        }
        ApplyShape();
    }

    /// <summary>
    /// Clips the window to the capsule's rounded shape, so the transparent
    /// corners do not swallow clicks meant for the window underneath. Reads the
    /// animator's live body size and radius; a failure is harmless (the chip is
    /// then simply a rectangle).
    /// </summary>
    private void ApplyShape()
    {
        if (!WindowShape.IsSupported) return;
        if (_width <= 1 || _height <= 1) return;
        var handle = TryGetPlatformHandle()?.Handle ?? IntPtr.Zero;
        if (handle == IntPtr.Zero) return;
        var scaling = RenderScaling > 0 ? RenderScaling : 1.0;
        WindowShape.ApplyRoundedRect(
            handle,
            (int)Math.Round(_width * scaling),
            (int)Math.Round(_height * scaling),
            (int)Math.Round(_radius * scaling));
    }

    /// <summary>Remembers the horizontal centre the capsule morphs around.</summary>
    private void CaptureCenter()
    {
        var scaling = RenderScaling > 0 ? RenderScaling : 1.0;
        _centerX = Position.X + (_width + WindowMargin * 2) * scaling / 2;
        _hasCenter = true;
    }

    // MARK: - Hover breakdown

    private void OnPointerEntered(object? sender, PointerEventArgs e)
    {
        _collapseTimer.Stop();
        if (_displayMode != FloatingDisplayMode.Numbers || _dragged || _hovered) return;
        _hovered = true;
        BuildServerLines();
        HoverPanel.IsVisible = true;
        HoverPanel.Opacity = 1;
        UpdateTargets(animate: true);
    }

    private void OnPointerExited(object? sender, PointerEventArgs e)
    {
        // Do not trust the exit itself: during the morph the window is resized
        // and repositioned under the cursor every frame, so Avalonia can report
        // an exit while the pointer is still on the chip (or a child exit may
        // bubble). Wait out a short grace and then check the real state.
        if (_pressed || _dragged) return;
        _collapseTimer.Stop();
        _collapseTimer.Start();
    }

    private void OnCollapseGraceElapsed(object? sender, EventArgs e)
    {
        _collapseTimer.Stop();
        if (_pressed || _dragged) return;
        if (IsCursorOverChip()) return;
        CollapseHover();
    }

    /// <summary>
    /// Whether the OS cursor is really inside the chip's current screen rect.
    /// Avalonia's <c>IsPointerOver</c> goes stale while the window is resized
    /// and repositioned under a stationary pointer during the morph (no mouse
    /// move arrives to recompute it), so the collapse check reads the cursor
    /// position directly; off Windows it falls back to Avalonia's state.
    /// </summary>
    private bool IsCursorOverChip()
    {
        if (DesktopLayer.CursorPosition() is { } cursor)
        {
            var scaling = RenderScaling > 0 ? RenderScaling : 1.0;
            var position = Position;
            var width = (int)Math.Round((_width + WindowMargin * 2) * scaling);
            var height = (int)Math.Round((_height + WindowMargin * 2) * scaling);
            return cursor.X >= position.X && cursor.X < position.X + width
                && cursor.Y >= position.Y && cursor.Y < position.Y + height;
        }
        return Chip.IsPointerOver;
    }

    private void CollapseHover(bool apply = true)
    {
        if (!_hovered) return;
        _hovered = false;
        HoverPanel.Opacity = 0;
        HoverPanel.IsVisible = false;
        if (apply) UpdateTargets(animate: true);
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
        // The move loop changed the window position: the morph centre follows
        // the chip to its new place.
        CaptureCenter();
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
        // the animator's body size and scale the logical size to physical px.
        var width = ((_width > 1 ? _width : 140) + WindowMargin * 2) * scaling;
        var height = ((_height > 1 ? _height : 80) + WindowMargin * 2) * scaling;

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
        HoverHint.Text = L10n.S("Drag to move · Right-click menu · Double-click web UI");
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
    private static MenuItem NewDivider()
    {
        var divider = new MenuItem { IsEnabled = false, IsHitTestVisible = false, Focusable = false };
        divider.Classes.Add("menuSeparator");
        return divider;
    }

    private void RefreshMenu()
    {
        _preferencesItem.Header = L10n.S("Preferences…");
        _hideItem.Header = L10n.S("Hide floating speed window");
        _quitItem.Header = L10n.S("Quit PT Monitor");

        var entries = WebConsoleMenu.Build();
        var items = new List<object>(entries);
        // The first divider separates the server entries from the fixed items,
        // so it is only there when a server entry exists.
        if (entries.Count > 0) items.Add(NewDivider());
        items.Add(_preferencesItem);
        items.Add(_hideItem);
        items.Add(NewDivider());
        items.Add(_quitItem);
        Chip.ContextMenu!.ItemsSource = items;
    }
}
