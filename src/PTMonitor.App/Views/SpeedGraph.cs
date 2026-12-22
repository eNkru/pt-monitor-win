using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace PTMonitor.App.Views;

/// <summary>
/// Rolling two-series speed graph, drawn at runtime (no assets): download in
/// green as a solid smooth curve with a soft vertical area fill, upload in
/// orange as a dashed smooth curve, overlaid on one plot with the newest sample
/// at the right. Both series share the visible scale so their heights are
/// comparable.
/// <para>
/// The plotted trace is a heartbeat-monitor style transform of the raw samples:
/// an asymmetric EMA (quick attack, slower decay) so a burst rises promptly and
/// tapers like a pulse instead of cliff-dropping, plus a peak scale that relaxes
/// instead of snapping so the visible history never rescales in one frame. The
/// readouts still show the exact rates.
/// </para>
/// <para>
/// One sample per second is noisy, so the drawn line is filtered twice more: two
/// passes of a [1 2 1] average over the stored samples remove the one-second
/// needles, and the curve itself is a cubic Hermite whose control points are
/// clamped inside the segment's own value range. That clamp is what keeps the
/// line calm: no overshoot, no needle tips, no flattened corners where an
/// overshoot used to be clipped, just one continuous smooth wave. The scale
/// follows the filtered peak, so a smoothed wave still fills the plot.
/// </para>
/// </summary>
public sealed class SpeedGraph : Control
{
    /// <summary>Samples kept; at the one-per-second tick this is one minute.</summary>
    public const int Capacity = 60;

    // Plot bands, as a share of the control height: the top band is the row of
    // readouts, the bottom band is the "60s ago / now" labels. The trace is
    // scaled inside what is left, so it never draws through either label, and
    // the same rule works for the 34 px tall desktop widget.
    private const double TopBand = 0.23;
    private const double BottomBand = 0.2;
    private const double MinBand = 4;
    private const double MaxTopBand = 32;
    private const double MaxBottomBand = 27;
    private const double RiseAlpha = 0.34;
    private const double FallAlpha = 0.13;
    // How fast the visible scale relaxes toward the window peak (per sample).
    // A new high is taken at once (a spike is never clipped), a falling peak
    // relaxes smoothly so the trace grows back into the plot instead of sitting
    // squashed against the bottom for the rest of the minute.
    private const double PeakFall = 0.08;
    // Scale headroom, so the top of the highest peak has a little air and never
    // sits on the band edge like a clipped line.
    private const double PeakHeadroom = 1.08;

    private static readonly Color DownColor = Color.Parse("#5AD98C");
    private static readonly Color UpColor = Color.Parse("#F0A85E");
    private static readonly IBrush DownArea = AreaBrush(DownColor);

    private readonly double[] _down = new double[Capacity];
    private readonly double[] _up = new double[Capacity];
    private readonly double[] _ordered = new double[Capacity];
    private readonly double[] _scratch = new double[Capacity];
    private readonly double[] _downPlot = new double[Capacity];
    private readonly double[] _upPlot = new double[Capacity];
    private int _start;
    private int _count;
    private double _downTrace;
    private double _upTrace;
    private double _peak = 1;
    // The filtered trace and the peak scale only change when a sample arrives,
    // not on a resize repaint.
    private bool _plotDirty = true;

    /// <summary>Appends one aggregate sample and repaints.</summary>
    public void Push(long down, long up)
    {
        down = Math.Max(0, down);
        up = Math.Max(0, up);
        _downTrace = Smooth(_downTrace, down);
        _upTrace = Smooth(_upTrace, up);

        if (_count < Capacity)
        {
            var index = (_start + _count) % Capacity;
            _down[index] = _downTrace;
            _up[index] = _upTrace;
            _count++;
        }
        else
        {
            _down[_start] = _downTrace;
            _up[_start] = _upTrace;
            _start = (_start + 1) % Capacity;
        }

        // The scale is recomputed in Render from the filtered trace: that is
        // what is drawn, so a smoothed peak also fills the plot.
        _plotDirty = true;
        InvalidateVisual();
    }

    private static double Smooth(double previous, double raw)
    {
        var alpha = raw > previous ? RiseAlpha : FallAlpha;
        return previous + (raw - previous) * alpha;
    }

    public override void Render(DrawingContext context)
    {
        base.Render(context);
        var width = Bounds.Width;
        var height = Bounds.Height;
        if (width <= 4 || height <= 4 || _count == 0) return;
        if (_plotDirty) RefreshPlot();

        var peak = Math.Max(1, _peak * PeakHeadroom);
        var bottom = height - Math.Clamp(height * BottomBand, MinBand, MaxBottomBand);
        var top = Math.Clamp(height * TopBand, MinBand, MaxTopBand);
        if (bottom - top < 6) return;

        var down = BuildPoints(_downPlot, width, bottom, top, peak);
        var up = BuildPoints(_upPlot, width, bottom, top, peak);

        RenderSeries(context, down, DownColor, DownArea, bottom, filled: true, dashed: false, thickness: 1.8);
        RenderSeries(context, up, UpColor, null, bottom, filled: false, dashed: true, thickness: 1.6);
    }

    private Point[] BuildPoints(double[] plot, double width, double bottom, double top, double peak)
    {
        var step = width / (Capacity - 1);
        var usable = Math.Max(1, bottom - top);
        var points = new Point[_count];
        for (var i = 0; i < _count; i++)
        {
            var rate = Math.Max(0, plot[i]);
            var x = width - (_count - 1 - i) * step;
            var y = bottom - rate / peak * usable;
            points[i] = new Point(x, Math.Clamp(y, top, bottom));
        }
        return points;
    }

    /// <summary>
    /// Rebuilds the filtered trace both series are drawn from and relaxes the
    /// visible scale toward its new peak. Runs once per sample, not per repaint.
    /// </summary>
    private void RefreshPlot()
    {
        Filter(_down, _downPlot);
        Filter(_up, _upPlot);
        _plotDirty = false;

        var visiblePeak = 1.0;
        for (var i = 0; i < _count; i++)
        {
            visiblePeak = Math.Max(visiblePeak, Math.Max(_downPlot[i], _upPlot[i]));
        }
        // A new high is taken at once (a spike is never clipped); a falling peak
        // relaxes smoothly, so the trace grows back into the plot instead of
        // sitting squashed against the bottom for the rest of the minute.
        _peak = Math.Max(visiblePeak, _peak + (visiblePeak - _peak) * PeakFall);
    }

    /// <summary>
    /// Two passes of a 1-2-1 average over the stored samples, oldest to newest,
    /// into <paramref name="destination"/>. Ends are clamped so the newest sample
    /// (the tail at "now") is never pulled by a sample that does not exist.
    /// </summary>
    private void Filter(double[] values, double[] destination)
    {
        for (var i = 0; i < _count; i++)
        {
            _ordered[i] = values[(_start + i) % Capacity];
        }
        Average(_ordered, _scratch);
        Average(_scratch, destination);
    }

    private void Average(double[] source, double[] destination)
    {
        for (var i = 0; i < _count; i++)
        {
            var previous = source[Math.Max(0, i - 1)];
            var next = source[Math.Min(_count - 1, i + 1)];
            destination[i] = (previous + source[i] * 2 + next) * 0.25;
        }
    }

    private void RenderSeries(
        DrawingContext context,
        Point[] points,
        Color color,
        IBrush? area,
        double bottom,
        bool filled,
        bool dashed,
        double thickness)
    {
        var brush = new SolidColorBrush(color);

        // A single sample has no line yet: draw a dot so a fresh graph is not
        // blank.
        if (points.Length == 1)
        {
            context.DrawEllipse(brush, null, points[0], thickness + 0.6, thickness + 0.6);
            return;
        }

        if (filled && area is not null)
        {
            var outline = new StreamGeometry();
            using (var geometry = outline.Open())
            {
                geometry.BeginFigure(new Point(points[0].X, bottom), true);
                geometry.LineTo(points[0]);
                AppendSmoothCurve(geometry, points);
                geometry.LineTo(new Point(points[^1].X, bottom));
                geometry.EndFigure(true);
            }
            context.DrawGeometry(area, null, outline);
        }

        var line = new StreamGeometry();
        using (var geometry = line.Open())
        {
            geometry.BeginFigure(points[0], false);
            AppendSmoothCurve(geometry, points);
            geometry.EndFigure(false);
        }

        var pen = new Pen(brush, thickness)
        {
            LineCap = PenLineCap.Round,
            LineJoin = PenLineJoin.Round,
        };
        if (dashed) pen.DashStyle = new DashStyle([5, 4], 0);
        context.DrawGeometry(null, pen, line);
    }

    /// <summary>
    /// Cubic Hermite through the sample points, tangent taken from the
    /// neighbouring samples and both control points clamped into the segment's
    /// own y range. The clamp makes the curve C1-smooth with no overshoot, so
    /// the line can never poke above a peak, dip below a valley or draw outside
    /// the capsule.
    /// </summary>
    private static void AppendSmoothCurve(StreamGeometryContext geometry, Point[] points)
    {
        for (var i = 0; i < points.Length - 1; i++)
        {
            var previous = i == 0 ? points[i] : points[i - 1];
            var current = points[i];
            var next = points[i + 1];
            var afterNext = i + 2 < points.Length ? points[i + 2] : points[i + 1];

            var span = Math.Max(0.001, next.X - current.X);
            var riseIn = (next.Y - previous.Y) / Math.Max(0.001, next.X - previous.X);
            var riseOut = (afterNext.Y - current.Y) / Math.Max(0.001, afterNext.X - current.X);

            var low = Math.Min(current.Y, next.Y);
            var high = Math.Max(current.Y, next.Y);
            var c1 = new Point(current.X + span / 3, Math.Clamp(current.Y + riseIn * span / 3, low, high));
            var c2 = new Point(next.X - span / 3, Math.Clamp(next.Y - riseOut * span / 3, low, high));
            geometry.CubicBezierTo(c1, c2, next);
        }
    }

    /// <summary>A top-down fade, so the area under the curve has no hard edge at the bottom.</summary>
    private static IBrush AreaBrush(Color color) => new LinearGradientBrush
    {
        StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
        EndPoint = new RelativePoint(0, 1, RelativeUnit.Relative),
        GradientStops =
        {
            new GradientStop(Color.FromArgb(0x45, color.R, color.G, color.B), 0),
            new GradientStop(Color.FromArgb(0x00, color.R, color.G, color.B), 1),
        },
    };
}
