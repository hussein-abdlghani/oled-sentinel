namespace OledSentinel.Core.Animation;

internal static class MathUtil
{
    public static Vector2 Polar(float angle, float radius = 1) =>
        new(MathF.Cos(angle) * radius, MathF.Sin(angle) * radius);

    public static Vector2 Perpendicular(this Vector2 v) => new(-v.Y, v.X);

    public static float Smooth(float t)
    {
        t = Math.Clamp(t, 0, 1);
        return t * t * (3 - 2 * t);
    }

    /// <summary>Rises over <paramref name="fadeIn"/>, holds at 1, and falls over the last <paramref name="fadeOut"/> seconds.</summary>
    public static float Envelope(float age, float life, float fadeIn, float fadeOut) =>
        Smooth(age / fadeIn) * Smooth((life - age) / fadeOut);

    /// <summary>Signed shortest rotation from one angle to another.</summary>
    public static float AngleDelta(float from, float to) => MathF.IEEERemainder(to - from, MathF.Tau);

    /// <summary>Simple pinhole projection of a point near the origin; the denominator can never reach zero.</summary>
    public static Vector2 Project(Vector3 p, float distance, out float scale)
    {
        scale = distance / Math.Max(distance * 0.2f, distance - p.Z);
        return new(p.X * scale, p.Y * scale);
    }
}

/// <summary>
/// A smooth, never-repeating path that covers the area while staying inside a margin. Built from
/// incommensurate sines, so no location is favoured for long and there is nothing to integrate.
/// </summary>
internal sealed class Wander(Random rng, Viewport area, float margin, float speed = 1)
{
    private readonly float[] _phase = [.. Enumerable.Range(0, 6).Select(_ => rng.NextSingle() * MathF.Tau)];
    private readonly float _rate = speed * (0.9f + 0.2f * rng.NextSingle());

    public Vector2 At(float time)
    {
        float t = time * _rate;
        float x = 0.62f * MathF.Sin(t * 0.071f + _phase[0]) + 0.28f * MathF.Sin(t * 0.113f + _phase[1]) + 0.10f * MathF.Sin(t * 0.29f + _phase[2]);
        float y = 0.62f * MathF.Sin(t * 0.083f + _phase[3]) + 0.28f * MathF.Sin(t * 0.127f + _phase[4]) + 0.10f * MathF.Sin(t * 0.31f + _phase[5]);
        float rx = Math.Max(area.Width * 0.08f, area.Width / 2 - margin);
        float ry = Math.Max(area.Height * 0.08f, area.Height / 2 - margin);
        return new(area.Width / 2 + x * rx, area.Height / 2 + y * ry);
    }
}

/// <summary>A fixed-capacity history of recent positions sampled at a steady interval.</summary>
internal sealed class Trail(int capacity, float interval)
{
    private readonly Vector2[] _points = new Vector2[capacity];
    private int _head = -1;
    private float _sinceSample;

    public int Count { get; private set; }

    public void Clear()
    {
        Count = 0;
        _head = -1;
        _sinceSample = 0;
    }

    /// <summary>Moves the live end of the trail, committing a new sample whenever the interval has passed.</summary>
    public void Push(Vector2 point, float dt)
    {
        _sinceSample += dt;
        if (Count == 0 || _sinceSample >= interval)
        {
            _sinceSample = Count == 0 ? 0 : _sinceSample % interval;
            _head = (_head + 1) % capacity;
            Count = Math.Min(Count + 1, capacity);
        }

        _points[_head] = point;
    }

    /// <summary>Index 0 is the newest point.</summary>
    public Vector2 this[int age] => _points[(_head - age + capacity) % capacity];

    /// <summary>0 at the newest point and 1 where the trail has completely faded; advances smoothly between samples.</summary>
    public float Fade(int age) => Math.Clamp((age + _sinceSample / interval) / (capacity - 1), 0, 1);
}
