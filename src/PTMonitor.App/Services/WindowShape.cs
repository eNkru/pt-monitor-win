using System.Runtime.InteropServices;
using PTMonitor.Core.Diagnostics;

namespace PTMonitor.App.Services;

/// <summary>
/// Window shaping: clips a top-level window to a rounded rectangle.
/// <para>
/// The floating chip is a small capsule with rounded corners, but Avalonia 11
/// on Win32 does no per-pixel hit testing for a transparent window — a
/// transparent window would swallow every click in the corners the capsule does
/// not cover. A <b>window region</b> is the Windows answer: it clips the
/// window's drawing <i>and</i> its hit area, so a corner click belongs to the
/// window underneath again.
/// </para>
/// <para>
/// Every call is guarded: off Windows the class reports "not available" and
/// nothing throws. A missing region costs the chip its click-through corners,
/// never the app.
/// </para>
/// </summary>
public static class WindowShape
{
    /// <summary>Whether this build can shape a window at all.</summary>
    public static bool IsSupported => OperatingSystem.IsWindows();

    /// <summary>
    /// Clips <paramref name="hwnd"/> to a rounded rectangle at the given client
    /// origin, in device pixels. The region is drawn one pixel <i>larger</i>
    /// than the shape on every side: a region's edge is aliased, so it must
    /// stay outside the shape's antialiased edge instead of cutting it.
    /// </summary>
    /// <returns>false when the platform has no regions, or the call failed —
    /// the caller keeps its rectangular window.</returns>
    public static bool ApplyRoundedRect(
        IntPtr hwnd,
        int left,
        int top,
        int width,
        int height,
        int cornerRadius)
    {
        if (!IsSupported || hwnd == IntPtr.Zero) return false;
        if (width <= 0 || height <= 0) return false;
        try
        {
            // One pixel of slack on every side: the region's aliased edge then
            // sits outside the shape's antialiased edge instead of cutting it.
            var region = CreateRoundRectRgn(
                left - 1,
                top - 1,
                left + width + 1,
                top + height + 1,
                (cornerRadius + 1) * 2,
                (cornerRadius + 1) * 2);
            if (region == IntPtr.Zero) return false;
            // On success the system owns the region: deleting it would be a
            // double free, so only the failure path releases it.
            if (SetWindowRgn(hwnd, region, true) != 0) return true;
            DeleteObject(region);
            return false;
        }
        catch (Exception exception)
        {
            Log.Warn("chip", $"window shaping failed: {exception.Message}");
            return false;
        }
    }

    /// <summary>
    /// Removes the window region, so the whole window rect takes hits and is
    /// painted again. Used while the capsule morphs: the spring overshoots the
    /// target size, so a region set to the current or target shape would clip
    /// the animation. The exact shape is re-applied when the spring settles.
    /// </summary>
    public static void ClearRegion(IntPtr hwnd)
    {
        if (!IsSupported || hwnd == IntPtr.Zero) return;
        try
        {
            SetWindowRgn(hwnd, IntPtr.Zero, true);
        }
        catch (Exception exception)
        {
            Log.Warn("chip", $"window region clear failed: {exception.Message}");
        }
    }

    // MARK: - Win32

    [DllImport("gdi32.dll", SetLastError = true)]
    private static extern IntPtr CreateRoundRectRgn(
        int left, int top, int right, int bottom, int ellipseWidth, int ellipseHeight);

    [DllImport("gdi32.dll", SetLastError = true)]
    private static extern bool DeleteObject(IntPtr handle);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern int SetWindowRgn(IntPtr hwnd, IntPtr region, bool redraw);
}
