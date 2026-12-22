namespace OledSentinel.Core.Animation.Effects;

/// <summary>Stars approach in perspective. They fade in far away and out at the edge, so nothing pops.</summary>
public sealed class Starfield : Effect
{
    private const float Far = 1;
    private const float Near = 0.08f;

    private static readonly Rgb[] Tints = [new(200, 220, 255), new(255, 236, 210), new(160, 200, 255), new(255, 205, 190)];

    private Star[] _stars = [];
    private Wander _vanishing = null!;

    protected override void Reset()
    {
        _vanishing = new Wander(Rng, Area, Math.Min(Area.Width, Area.Height) * 0.38f, 0.8f);
        _stars = [.. Enumerable.Range(0, Count(170)).Select(_ => Spawn(Range(Near, Far)))];
    }

    private Star Spawn(float z)
    {
        // Uniform on the far plane, excluding a narrow core so no star sits on the vanishing point.
        Vector2 p;
        do
        {
            p = new(Range(-1, 1), Range(-1, 1));
        }
        while (p.LengthSquared() < 0.0025f);

        return new Star(p, z, Range(0.6f, 1.3f), Tints[Rng.Next(Tints.Length)]);
    }

    protected override void Step(float dt)
    {
        for (int i = 0; i < _stars.Length; i++)
        {
            Star s = _stars[i];
            float z = s.Z - dt * 0.045f;
            _stars[i] = z < Near ? Spawn(Far) : s with { Z = z };
        }
    }

    public override void Draw(Scene scene)
    {
        Vector2 origin = _vanishing.At(Time);
        Vector2 spread = new(Area.Width * 0.42f, Area.Height * 0.42f);
        foreach (Star s in _stars)
        {
            Vector2 p = origin + s.Direction * spread / s.Z;
            if (p.X < -9 || p.Y < -9 || p.X > Area.Width + 9 || p.Y > Area.Height + 9)
            {
                continue;
            }

            float closeness = 1 - (s.Z - Near) / (Far - Near);
            float alpha = MathUtil.Smooth(closeness * 5) * (0.22f + 0.68f * closeness);
            float radius = (0.7f + 2.1f * closeness * closeness) * s.Size * U;
            Vector2 tail = origin + s.Direction * spread / (s.Z + 0.012f);
            scene.Line(tail, p, radius * 0.9f, s.Tint, alpha * 0.35f);
            scene.Disc(p, radius, s.Tint, alpha);
            if (closeness > 0.7f)
            {
                scene.Glow(p, radius * 5, s.Tint, alpha * (closeness - 0.7f));
            }
        }
    }

    private readonly record struct Star(Vector2 Direction, float Z, float Size, Rgb Tint);
}
