using OledSentinel.Core.Configuration;

namespace OledSentinel.Core.Displays;

/// <summary>A rectangle in physical pixels of the virtual desktop. Offsets can be negative.</summary>
public readonly record struct PixelRect(int Left, int Top, int Width, int Height)
{
    public int Right => Left + Width;

    public int Bottom => Top + Height;

    /// <summary>Converts the size to WPF device-independent units (1/96 inch) for a monitor DPI.</summary>
    public (double Width, double Height) SizeInDips(double dpi)
    {
        double scale = double.IsFinite(dpi) && dpi > 0 ? dpi / 96.0 : 1.0;
        return (Width / scale, Height / scale);
    }
}

/// <param name="Id">Stable device path when Windows provides one, otherwise the GDI device name.</param>
public sealed record DisplayInfo(string Id, string Name, PixelRect Bounds, bool IsPrimary, bool IsInternal);

/// <param name="Targets">Displays to cover right now.</param>
/// <param name="Missing">Chosen displays that are not connected.</param>
public sealed record DisplayResolution(IReadOnlyList<DisplayInfo> Targets, IReadOnlyList<DisplayChoice> Missing);

public static class DisplaySelector
{
    /// <summary>
    /// Maps the saved selection to connected displays. A missing display is reported, never replaced
    /// by another one: covering a screen the user did not choose is worse than not protecting.
    /// </summary>
    public static DisplayResolution Resolve(Settings settings, IReadOnlyList<DisplayInfo> connected)
    {
        if (settings.AllDisplays)
        {
            return new(connected, []);
        }

        bool Matches(DisplayChoice choice, DisplayInfo display) =>
            string.Equals(choice.Id, display.Id, StringComparison.OrdinalIgnoreCase);

        return new(
            [.. connected.Where(d => settings.Displays.Any(c => Matches(c, d)))],
            [.. settings.Displays.Where(c => !connected.Any(d => Matches(c, d)))]);
    }
}
