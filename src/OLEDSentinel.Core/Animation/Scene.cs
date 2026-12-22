namespace OledSentinel.Core.Animation;

public enum PrimitiveKind : byte
{
    Line,
    Disc,

    /// <summary>A radial gradient that falls to fully transparent at its radius.</summary>
    Glow,
    Ring,
}

public readonly record struct Primitive(
    PrimitiveKind Kind, float X, float Y, float X2, float Y2, float Radius, float Width, Rgb Color, float Alpha);

/// <summary>
/// One frame as a flat, reusable list of primitives. Effects write to it without knowing about WPF,
/// which is what lets every effect be simulated and rasterised in tests on any platform.
/// </summary>
public sealed class Scene
{
    /// <summary>Hard ceiling on work per frame. Effects are designed to stay well below it.</summary>
    public const int Capacity = 4096;

    private const float MinWidth = 0.8f;
    private const float MinAlpha = 0.004f;

    private readonly Primitive[] _items = new Primitive[Capacity];
    private int _count;

    /// <summary>Multiplies every alpha. Used for brightness, dimming and transitions.</summary>
    public float Level { get; set; } = 1;

    public ReadOnlySpan<Primitive> Items => _items.AsSpan(0, _count);

    /// <summary>Primitives refused because they were not finite or the frame was full. Zero in a healthy effect.</summary>
    public int Rejected { get; private set; }

    public void Clear()
    {
        _count = 0;
        Rejected = 0;
        Level = 1;
    }

    public void Line(float x1, float y1, float x2, float y2, float width, Rgb color, float alpha) =>
        Add(new(PrimitiveKind.Line, x1, y1, x2, y2, 0, Math.Max(MinWidth, width), color, alpha));

    public void Line(Vector2 a, Vector2 b, float width, Rgb color, float alpha) =>
        Line(a.X, a.Y, b.X, b.Y, width, color, alpha);

    public void Disc(Vector2 center, float radius, Rgb color, float alpha) =>
        Add(new(PrimitiveKind.Disc, center.X, center.Y, 0, 0, Math.Max(MinWidth / 2, radius), 0, color, alpha));

    public void Glow(Vector2 center, float radius, Rgb color, float alpha) =>
        Add(new(PrimitiveKind.Glow, center.X, center.Y, 0, 0, Math.Max(MinWidth, radius), 0, color, alpha));

    public void Ring(Vector2 center, float radius, float width, Rgb color, float alpha) =>
        Add(new(PrimitiveKind.Ring, center.X, center.Y, 0, 0, Math.Max(MinWidth, radius), Math.Max(MinWidth, width), color, alpha));

    private void Add(in Primitive p)
    {
        float alpha = p.Alpha * Level;
        bool finite = float.IsFinite(p.X + p.Y + p.X2 + p.Y2 + p.Radius + p.Width + alpha);
        if (!finite || _count == Capacity)
        {
            Rejected++;
            return;
        }

        if (alpha >= MinAlpha)
        {
            _items[_count++] = p with { Alpha = Math.Min(1, alpha) };
        }
    }
}
