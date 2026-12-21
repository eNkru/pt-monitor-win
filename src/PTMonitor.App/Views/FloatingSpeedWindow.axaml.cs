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
/// entry per enabled server / preferences / hide / quit). A single click does
/// nothing.
/// <para>
/// The capsule hugs its data at rest and morphs like Shima's island: the size
/// and corner radius are spring-driven targets measured from the content, with
/// the horizontal centre held fixed and the height lagging the width. Hovering
/// (Numbers mode) expands the capsule to show the per-server breakdown and the
/// gesture hint; Graph mode is a fixed 340x138 rounded card.
/// </para>
/// <para>
/// The OS window is a fixed transparent envelope sized for the largest state;
/// only the island Border inside animates. That keeps every animation frame to
/// one layout + paint with no per-frame window resize, move or region churn,
/// which is what makes the morph smooth. The exact Win32 region (click-through
/// corners) is applied when the capsule settles and cleared while it morphs so
/// spring overshoot is never clipped.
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

    // Island geometry (logical px). The Graph content box is 2 px smaller than
    // its 340x138 body because the border takes 1 px on each side.
    private const double GraphWidth = 340;
    private const double GraphHeight = 138;
    private const double GraphCornerRadius = 30;
    private const double HoverCornerRadius = 32;
    private const double MinNumbersWidth = 108;
    private const double MaxHoverWidth = 360;
    private const double IslandBorder = 2;
    // The transparent ring around the island inside the envelope window: the
    // Win32 region needs room to clip the corners without touching the body's
    // antialiased edge.
    private const double WindowMargin = 2;

    // Spring parameters (see the Shima design notes: width leads, height lags,
    // expand overshoots ~8 %, shrink returns flat and faster).
    private const double SpringWidth = 520;
    private const double SpringHeight = 360;
    private const double SpringRadius = 520;
    private const double ExpandingZeta = 0.62;
    private const double ShrinkingZeta = 0.92;
    // Leaving the capsule collapses it only after this grace period, so a
    // transient pointer exit while the content moves under the cursor cannot
    // make the chip flicker open/closed.
    private const int CollapseGraceMs = 150;
    // The widest form of a rate (see Services/RateParts): the rest capsule is
    // sized for this, so value updates never resize the window.
    private const string WidestRateValue = "1023";
    private const string WidestRateUnit = "B/s";

    private FloatingDisplayMode _displayMode = FloatingDisplayMode.Numbers;
    private bool _hovered;
    private bool _opened;
    // Animation is allowed only once the post-layout re-measure has run, so
    // the calls made during Show() snap to their final size.
    private bool _ready;
    private IReadOnlyList<ChipServerLine> _serverLines = [];

    // Envelope window size (logical) and the measured island targets.
    private double _envWidth;
    private double _envHeight;
    private double _restWidth;
    private double _restHeight;
    private double _hoverWidth;
    private double _hoverHeight;

    // Animated island geometry (logical): body size and corner radius.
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

    // Screen anchor (device px): the rest capsule's top-left corner. The window
    // is positioned around this anchor; the capsule morphs around the same
    // anchor's horizontal centre and top edge.
    private double _anchorX;
    private double _anchorY;
    private bool _hasAnchor;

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
        // A DPI change (dragging the chip to another monitor) needs the exact
        // region and window size re-applied in the new scale.
        ScalingChanged += (_, _) =>
        {
            if (_envWidth > 0 && _envHeight > 0)
            {
                Width = _envWidth + WindowMargin * 2;
                Height = _envHeight + WindowMargin * 2;
            }
            PositionWindowFromAnchor();
            ApplyShape();
        };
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
        BuildServerLines();
        RecomputeEnvelope();
        _opened = true;
        UpdateTargets(animate: false);
        Place();

        // Font metrics and styles can be incomplete at Opened, which used to
        // leave the startup capsule at a wrong size until the first hover
        // re-measured it. Re-measure once after the first real layout and snap.
        Dispatcher.UIThread.Post(() =>
        {
            if (!IsVisible) return;
            if (RecomputeEnvelope()) PositionWindowFromAnchor();
            UpdateTargets(animate: false);
            ApplyShape();
            _ready = true;
        }, DispatcherPriority.Loaded);
    }

    /// <summary>Re-applies the localized title, hint and menu after a language change.</summary>
    public void RefreshLocalization()
    {
        ApplyLocalization();
        if (!_opened) return;
        if (RecomputeEnvelope()) PositionWindowFromAnchor();
        UpdateTargets(animate: false);
        ApplyShape();
    }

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
        // Lines are rebuilt even when hidden so the envelope's hover height is
        // always measurable (the hover card lists every enabled server).
        BuildServerLines();
        if (!_opened) return;
        // Only a change in the envelope (e.g. a server added/enabled) resizes
        // the window; rate updates leave the geometry untouched.
        if (RecomputeEnvelope())
        {
            PositionWindowFromAnchor();
            if (!_animation.IsEnabled) ApplyShape();
            if (_hovered) UpdateTargets(animate: true);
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
    /// Recomputes the target island size and radius from the mode, hover state
    /// and cached measurements, then snaps (startup) or springs to it.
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
            if (_hovered)
            {
                targetWidth = _hoverWidth;
                targetHeight = _hoverHeight;
                targetRadius = HoverCornerRadius;
            }
            else
            {
                targetWidth = _restWidth;
                targetHeight = _restHeight;
                targetRadius = targetHeight / 2;
            }
            targetWidth = Math.Max(targetWidth, MinNumbersWidth);
        }
        SetTargets(targetWidth, targetHeight, targetRadius, animate && _ready);
    }

    /// <summary>
    /// Measures the island content and sets the fixed window envelope to the
    /// largest state (numbers rest, hover breakdown, graph), plus the cached
    /// targets. Returns true when the envelope changed.
    /// </summary>
    private bool RecomputeEnvelope()
    {
        var rest = MeasureNumbers(hovered: false);
        var hover = MeasureNumbers(hovered: true);
        _restWidth = rest.Width + IslandBorder;
        _restHeight = rest.Height + IslandBorder;
        _hoverWidth = Math.Min(hover.Width + IslandBorder, MaxHoverWidth);
        _hoverHeight = hover.Height + IslandBorder;

        var envWidth = Math.Max(GraphWidth, Math.Max(_restWidth, _hoverWidth));
        var envHeight = Math.Max(GraphHeight, Math.Max(_restHeight, _hoverHeight));
        var changed = Math.Abs(envWidth - _envWidth) > 0.01 || Math.Abs(envHeight - _envHeight) > 0.01;
        _envWidth = envWidth;
        _envHeight = envHeight;
        if (changed)
        {
            Width = _envWidth + WindowMargin * 2;
            Height = _envHeight + WindowMargin * 2;
        }
        return changed;
    }

    /// <summary>
    /// Natural size of the Numbers content: the two rate rows, plus the hover
    /// breakdown when requested. Rate rows are measured with the widest rate
    /// form swapped in, so the rest capsule keeps one size for every value and
    /// value updates never resize it.
    /// </summary>
    private Size MeasureNumbers(bool hovered)
    {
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
            // Avalonia measures an invisible control as empty, so show the
            // panel for this single synchronous measure and restore it before
            // the frame renders (no visible flash, no pointer hit-test change).
            var wasVisible = HoverPanel.IsVisible;
            HoverPanel.IsVisible = true;
            HoverPanel.Measure(Size.Infinity);
            var hover = HoverPanel.DesiredSize;
            HoverPanel.IsVisible = wasVisible;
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

        if (!animate)
        {
            _width = width;
            _height = height;
            _radius = radius;
            _velocityWidth = _velocityHeight = _velocityRadius = 0;
            _animation.Stop();
            ApplyGeometry();
            ApplyShape();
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
            // While the spring runs (and overshoots), the whole envelope window
            // must accept drawing/hit-testing; the exact region is restored
            // when the spring settles.
            ClearRegion();
            _lastTick = null;
            _animation.Start();
        }
    }

    private void OnAnimationTick(object? sender, EventArgs e)
    {
        var now = Stopwatch.GetTimestamp();
        var rawDt = _lastTick is { } last
            ? (now - last) / (double)Stopwatch.Frequency
            : 1.0 / 60.0;
        _lastTick = now;
        var dt = Math.Clamp(rawDt, 0.004, 0.045);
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
            ApplyGeometry();
            ApplyShape();
            return;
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

    /// <summary>
    /// Writes the animator's size to the island Border inside the fixed
    /// envelope window. No window move, resize or region call here: this runs
    /// every frame of the spring.
    /// </summary>
    private void ApplyGeometry()
    {
        Chip.Width = Math.Max(8, _width);
        Chip.Height = Math.Max(8, _height);
        Chip.CornerRadius = new CornerRadius(Math.Max(0, _radius));
    }

    /// <summary>
    /// Clips the window to the island's rounded shape, so the transparent
    /// corners do not swallow clicks meant for the window underneath. Uses the
    /// island's position inside the envelope (centred horizontally, 2 px from
    /// the top edge). Called only when settled: open, snap, animation end,
    /// envelope/language changes.
    /// </summary>
    private void ApplyShape()
    {
        if (!WindowShape.IsSupported) return;
        if (_envWidth <= 0 || _width <= 1 || _height <= 1) return;
        var handle = TryGetPlatformHandle()?.Handle ?? IntPtr.Zero;
        if (handle == IntPtr.Zero) return;
        var scaling = RenderScaling > 0 ? RenderScaling : 1.0;
        var leftLogical = (_envWidth + WindowMargin * 2 - _width) / 2;
        WindowShape.ApplyRoundedRect(
            handle,
            (int)Math.Round(leftLogical * scaling),
            (int)Math.Round(WindowMargin * scaling),
            (int)Math.Round(_width * scaling),
            (int)Math.Round(_height * scaling),
            (int)Math.Round(Math.Max(0, _radius) * scaling));
    }

    private void ClearRegion()
    {
        if (!WindowShape.IsSupported) return;
        var handle = TryGetPlatformHandle()?.Handle ?? IntPtr.Zero;
        if (handle != IntPtr.Zero) WindowShape.ClearRegion(handle);
    }

    // MARK: - Anchor + window placement

    /// <summary>Device-pixel offset from the envelope window's left edge to the rest capsule's left edge.</summary>
    private double RestOffsetX(double scaling) =>
        (_envWidth + WindowMargin * 2 - _restWidth) / 2 * scaling;

    private void PositionWindowFromAnchor()
    {
        if (!_hasAnchor) return;
        var scaling = RenderScaling > 0 ? RenderScaling : 1.0;
        Position = new PixelPoint(
            (int)Math.Round(_anchorX - RestOffsetX(scaling)),
            (int)Math.Round(_anchorY - WindowMargin * scaling));
    }

    /// <summary>Recomputes the screen anchor from the window's current position (after a drag).</summary>
    private void CaptureAnchorFromWindow()
    {
        var scaling = RenderScaling > 0 ? RenderScaling : 1.0;
        _anchorX = Position.X + RestOffsetX(scaling);
        _anchorY = Position.Y + WindowMargin * scaling;
        _hasAnchor = true;
    }

    // MARK: - Hover breakdown

    private void OnPointerEntered(object? sender, PointerEventArgs e)
    {
        _collapseTimer.Stop();
        if (_displayMode != FloatingDisplayMode.Numbers || _dragged || _hovered) return;
        _hovered = true;
        HoverPanel.IsVisible = true;
        HoverPanel.Opacity = 1;
        UpdateTargets(animate: true);
    }

    private void OnPointerExited(object? sender, PointerEventArgs e)
    {
        // Do not trust the exit itself: while the capsule morphs, content moves
        // under the cursor and a child exit may bubble. Wait out a short grace
        // and then check the real OS cursor position.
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
    /// Whether the OS cursor is really inside the island's current screen rect.
    /// Avalonia's <c>IsPointerOver</c> goes stale while content moves under a
    /// stationary pointer, so the collapse check reads the cursor position
    /// directly; off Windows it falls back to Avalonia's state.
    /// </summary>
    private bool IsCursorOverChip()
    {
        if (DesktopLayer.CursorPosition() is { } cursor)
        {
            var scaling = RenderScaling > 0 ? RenderScaling : 1.0;
            var position = Position;
            var left = position.X + (_envWidth + WindowMargin * 2 - _width) / 2 * scaling;
            var top = position.Y + WindowMargin * scaling;
            var right = left + _width * scaling;
            var bottom = top + _height * scaling;
            return cursor.X >= left && cursor.X < right && cursor.Y >= top && cursor.Y < bottom;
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
        // child (a digit or the graph) or the cursor leaves the chip.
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
        // The move loop changed the window position: follow it with the anchor.
        CaptureAnchorFromWindow();
        SavePosition();
        ApplyShape();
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
        var scaling = RenderScaling > 0 ? RenderScaling : 1.0;

        var target = screens?.FirstOrDefault(screen =>
                settings.FloatingPositionX is { } x
                && settings.FloatingPositionY is { } y
                && screen.WorkingArea.Contains(new PixelPoint(x, y)))
            ?? Screens?.Primary;

        var workArea = target?.WorkingArea ?? new PixelRect(0, 0, 1920, 1040);
        var gap = EdgeGap * scaling;
        var windowWidth = (_envWidth + WindowMargin * 2) * scaling;
        var windowHeight = (_envHeight + WindowMargin * 2) * scaling;
        var offsetX = RestOffsetX(scaling);
        var offsetY = WindowMargin * scaling;

        // Clamp the whole envelope window inside the work area (so the hover
        // breakdown and graph stay on screen too), expressed through the rest
        // capsule anchor.
        var minWindowX = workArea.X + gap;
        var maxWindowX = Math.Max(minWindowX, workArea.Right - windowWidth - gap);
        var minWindowY = workArea.Y + gap;
        var maxWindowY = Math.Max(minWindowY, workArea.Bottom - windowHeight - gap);

        double anchorX, anchorY;
        if (settings.FloatingPositionX is { } savedX && settings.FloatingPositionY is { } savedY
            && target is not null)
        {
            anchorX = savedX;
            anchorY = savedY;
        }
        else
        {
            anchorX = maxWindowX + offsetX;
            anchorY = maxWindowY + offsetY;
        }

        anchorX = Math.Clamp(anchorX, minWindowX + offsetX, maxWindowX + offsetX);
        anchorY = Math.Clamp(anchorY, minWindowY + offsetY, maxWindowY + offsetY);
        _anchorX = anchorX;
        _anchorY = anchorY;
        _hasAnchor = true;
        PositionWindowFromAnchor();
    }

    private void SavePosition()
    {
        if (!_hasAnchor) return;
        var scaling = RenderScaling > 0 ? RenderScaling : 1.0;
        var restLeft = Position.X + RestOffsetX(scaling);
        var restTop = Position.Y + WindowMargin * scaling;
        AppServices.Instance.Settings.SetFloatingPosition(
            (int)Math.Round(restLeft), (int)Math.Round(restTop));
    }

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
        if (_serverLines.Count > 0) BuildServerLines();
        RefreshMenu();
    }

    private static MenuItem NewDivider()
    {
        var divider = new MenuItem { IsEnabled = false, IsHitTestVisible = false, Focusable = false };
        divider.Classes.Add("menuSeparator");
        return divider;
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
