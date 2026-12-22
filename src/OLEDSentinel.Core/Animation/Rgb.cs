namespace OledSentinel.Core.Animation;

public readonly record struct Rgb(byte R, byte G, byte B)
{
    public static Rgb Lerp(Rgb a, Rgb b, float t)
    {
        t = Math.Clamp(t, 0, 1);
        return new((byte)(a.R + (b.R - a.R) * t), (byte)(a.G + (b.G - a.G) * t), (byte)(a.B + (b.B - a.B) * t));
    }

    /// <summary>Samples evenly spaced colour stops with t in [0, 1].</summary>
    public static Rgb Gradient(ReadOnlySpan<Rgb> stops, float t)
    {
        float x = Math.Clamp(t, 0, 1) * (stops.Length - 1);
        int i = Math.Min((int)x, stops.Length - 2);
        return Lerp(stops[i], stops[i + 1], x - i);
    }

    /// <summary>A soft, slightly desaturated spectral hue; t wraps around.</summary>
    public static Rgb Hue(float t)
    {
        static byte Channel(float x) => (byte)(150 + 105 * MathF.Cos(MathF.Tau * x));
        return new(Channel(t), Channel(t - 1 / 3f), Channel(t - 2 / 3f));
    }
}
