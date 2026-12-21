using PTMonitor.Core.Format;

namespace PTMonitor.App.Services;

/// <summary>
/// Splits a formatted byte rate into the big numeric value and the small unit
/// label used by the island surfaces (<c>1.2</c> + <c>MB/s</c>). Core owns the
/// formatting; this is presentation only.
/// </summary>
internal static class RateParts
{
    public static (string Value, string Unit) Split(long bytesPerSecond)
    {
        var text = ByteRateFormatter.Rate(bytesPerSecond);
        if (text.EndsWith(" B/s", StringComparison.Ordinal))
            return (text[..^4], "B/s");
        // Scaled forms end with the unit letter: "1.2M" → ("1.2", "MB/s").
        if (text.Length >= 2 && char.IsLetter(text[^1]))
            return (text[..^1], text[^1] + "B/s");
        return (text, "");
    }
}
