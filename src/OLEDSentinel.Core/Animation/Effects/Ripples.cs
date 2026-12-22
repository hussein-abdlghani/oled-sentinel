namespace OledSentinel.Core.Animation.Effects;

/// <summary>Drops send out damped wave trains; bright nodes appear where crests from different drops cross.</summary>
public sealed class Ripples : Effect
{
    private const int MaxDrops = 6;
    private const int Crests = 3;
    private const float Life = 9;

    private static readonly Rgb[] Colors = [new(90, 200, 255), new(140, 150, 255), new(110, 255, 220)];

    private readonly List<Drop> _drops = new(MaxDrops);
    private float _untilNext;

    protected override void Reset()
    {
        _drops.Clear();
        _untilNext = 0.2f;
    }

    protected override void Step(float dt)
    {
        for (int i = _drops.Count - 1; i >= 0; i--)
        {
            Drop d = _drops[i] with { Age = _drops[i].Age + dt };
            if (d.Age > Life)
            {
                _drops.RemoveAt(i);
            }
            else
            {
                _drops[i] = d;
            }
        }

        _untilNext -= dt;
        if (_untilNext <= 0 && _drops.Count < MaxDrops)
        {
            // Often land near an earlier drop so that their waves meet while still visible.
            Vector2 p = RandomPoint(60 * U);
            if (_drops.Count > 0 && Chance(0.7f))
            {
                Vector2 near = _drops[^1].Position + MathUtil.Polar(Angle(), Range(150, 300) * U);
                p = Vector2.Clamp(near, new(40 * U), new Vector2(Area.Width, Area.Height) - new Vector2(40 * U));
            }

            _drops.Add(new Drop(p, 0, Colors[Rng.Next(Colors.Length)], Range(0.8f, 1.15f)));
            _untilNext = Range(1, 2.6f);
        }
    }

    private float Radius(in Drop d, int crest) => (d.Age - crest * 0.62f) * 52 * U * d.Speed;

    private static float Strength(in Drop d, int crest)
    {
        float age = d.Age - crest * 0.62f;
        return age <= 0 ? 0 : MathUtil.Smooth(age / 0.4f) * MathF.Exp(-age * 0.33f) * MathUtil.Smooth((Life - d.Age) / 2) * (1 - 0.24f * crest);
    }

    /// <summary>Intersection points of two circles; returns false when they do not cross.</summary>
    internal static bool Intersect(Vector2 a, float ra, Vector2 b, float rb, out Vector2 p, out Vector2 q)
    {
        p = q = default;
        Vector2 d = b - a;
        float distance = d.Length();
        if (distance < 1e-3f || distance > ra + rb || distance < Math.Abs(ra - rb))
        {
            return false;
        }

        float along = (ra * ra - rb * rb + distance * distance) / (2 * distance);
        float height = MathF.Sqrt(Math.Max(0, ra * ra - along * along));
        Vector2 unit = d / distance;
        Vector2 foot = a + unit * along;
        p = foot + unit.Perpendicular() * height;
        q = foot - unit.Perpendicular() * height;
        return true;
    }

    public override void Draw(Scene scene)
    {
        for (int i = 0; i < _drops.Count; i++)
        {
            Drop d = _drops[i];
            for (int c = 0; c < Crests; c++)
            {
                float s = Strength(d, c);
                if (s <= 0)
                {
                    continue;
                }

                scene.Ring(d.Position, Radius(d, c), 1.8f * U, d.Color, 0.75f * s);
                for (int j = i + 1; j < _drops.Count; j++)
                {
                    Interfere(scene, d, c, s, _drops[j]);
                }
            }

            scene.Glow(d.Position, 15 * U, d.Color, 0.6f * MathF.Exp(-d.Age * 2.2f) * MathUtil.Smooth(d.Age / 0.15f));
        }
    }

    private void Interfere(Scene scene, in Drop a, int crest, float strength, in Drop b)
    {
        for (int c = 0; c < Crests; c++)
        {
            float both = strength * Strength(b, c);
            if (both > 0 && Intersect(a.Position, Radius(a, crest), b.Position, Radius(b, c), out Vector2 p, out Vector2 q))
            {
                Rgb color = Rgb.Lerp(Rgb.Lerp(a.Color, b.Color, 0.5f), new(255, 255, 255), 0.4f);
                float light = MathF.Sqrt(both);
                scene.Glow(p, 11 * U, color, 0.65f * light);
                scene.Glow(q, 11 * U, color, 0.65f * light);
                scene.Disc(p, 1.8f * U, color, 0.9f * light);
                scene.Disc(q, 1.8f * U, color, 0.9f * light);
            }
        }
    }

    private readonly record struct Drop(Vector2 Position, float Age, Rgb Color, float Speed);
}
