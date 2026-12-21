using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;

namespace PTMonitor.App.Views;

/// <summary>
/// Rolling two-series speed graph, drawn at runtime (no assets): download in
/// green as a solid smooth curve with a soft area fill, upload in orange as a
/// dashed smooth curve, overlaid on one plot with the newest sample at the
/// right. Both series share the peak of the visible window so their heights
/// are directly comparable.
/// </summary>
public sealed class SpeedGraph : Control
{
    /// <summary>Samples kept; at the one-per-second tick this is one minute.</summary>
    public const int Capacity = 60;

    private static readonly Color DownColor = Color.Parse("#5AD98C");
    private static readonly Color UpColor = Color.Parse("#F0A85E");

    private readonly long[] _down = new long[Capacity];
    private readonly long[] _up = new long[Capacity];
    private int _start;
    private int _count;

    /// <summary>Appends one aggregate sample and repaints.</summary>
    public void Push(long down, long up)
    {
        down = Math.Max(0, down);
        up = Math.Max(0, up);
        if (_count < Capacity)
        {
            var index = (_start + _count) % Capacity;
            _down[index] = down;
            _up[index] = up;
            _count++;
        }
        else
        {
            _down[_start] = down;
            _up[_start] = up;
            _start = (_start + 1) % Capacity;
        }
        InvalidateVisual();
    }

    public override void Render(DrawingContext context)
    {
        base.Render(context);
        var width = Bounds.Width;
        var height = Bounds.Height;
        if (width <= 4 || height <= 4 || _count == 0) return;

        long peak = 1;
        for (var i = 0; i < _count; i++)
        {
            peak = Math.Max(peak, Math.Max(_down[(_start + i) % Capacity], _up[(_start + i) % Capacity]));
        }

        var bottom = height - 1;
        var down = BuildPoints(_down, width, height, peak);
        var up = BuildPoints(_up, width, height, peak);

        RenderSeries(context, down, DownColor, bottom, filled: true, dashed: false, thickness: 1.8);
        RenderSeries(context, up, UpColor, bottom, filled: false, dashed: true, thickness: 1.6);
    }

    private Point[] BuildPoints(long[] values, double width, double height, long peak)
    {
        var step = width / (Capacity - 1);
        var bottom = height - 1;
        var usable = height - 2;
        var points = new Point[_count];
        for (var i = 0; i < _count; i++)
        {
            var rate = Math.Max(0, values[(_start + i) % Capacity]);
            var x = width - (_count - 1 - i) * step;
            var y = bottom - (double)rate / peak * usable;
            points[i] = new Point(x, y);
        }
        return points;
    }

    private void RenderSeries(
        DrawingContext context,
        Point[] points,
        Color color,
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

        if (filled)
        {
            var area = new StreamGeometry();
            using (var geometry = area.Open())
            {
                geometry.BeginFigure(new Point(points[0].X, bottom), true);
                geometry.LineTo(points[0]);
                AppendSmoothCurve(geometry, points, bottom);
                geometry.LineTo(new Point(points[^1].X, bottom));
                geometry.EndFigure(true);
            }
            context.DrawGeometry(
                new SolidColorBrush(Color.FromArgb(0x3D, color.R, color.G, color.B)), null, area);
        }

        var line = new StreamGeometry();
        using (var geometry = line.Open())
        {
            geometry.BeginFigure(points[0], false);
            AppendSmoothCurve(geometry, points, bottom);
            geometry.EndFigure(false);
        }

        var pen = new Pen(brush, thickness)
        {
            LineCap = PenLineCap.Round,
            LineJoin = PenLineJoin.Round,
        };
        if (dashed) pen.DashStyle = new DashStyle(new double[] { 4, 3 }, 0);
        context.DrawGeometry(null, pen, line);
    }

    /// <summary>
    /// Catmull-Rom through the sample points, converted to cubic Beziers. Control
    /// points are clamped to the plot so an overshoot can never draw outside the
    /// capsule.
    /// </summary>
    private static void AppendSmoothCurve(StreamGeometryContext geometry, Point[] points, double bottom)
    {
        for (var i = 0; i < points.Length - 1; i++)
        {
            var previous = i == 0 ? points[i] : points[i - 1];
            var current = points[i];
            var next = points[i + 1];
            var afterNext = i + 2 < points.Length ? points[i + 2] : points[i + 1];

            var c1 = new Point(
                current.X + (next.X - previous.X) / 6,
                Math.Clamp(current.Y + (next.Y - previous.Y) / 6, 0, bottom));
            var c2 = new Point(
                next.X - (afterNext.X - current.X) / 6,
                Math.Clamp(next.Y - (afterNext.Y - current.Y) / 6, 0, bottom));
            geometry.CubicBezierTo(c1, c2, next);
        }
    }
}
