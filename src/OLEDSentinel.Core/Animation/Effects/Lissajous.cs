namespace OledSentinel.Core.Animation.Effects;

/// <summary>Three pens trace harmonic curves whose frequency ratio glides between simple intervals.</summary>
public sealed class Lissajous : Effect
{
    private const int Pens = 3;
    private const int Points = 210;

    private static readonly (float X, float Y)[] Ratios = [(3, 2), (3, 4), (5, 4), (2, 1), (5, 3), (4, 3), (5, 2)];
    private static readonly Rgb[] Colors = [new(90, 215, 255), new(185, 130, 255), new(255, 140, 190)];

    private readonly Trail[] _trails = [.. Enumerable.Range(0, Pens).Select(_ => new Trail(Points, 0.028f))];
    private Wander _path = null!;
    private Vector2 _phase;
    private Vector2 _frequency;
    private Vector2 _target;
    private float _untilChange;

    protected override void Reset()
    {
        _path = new Wander(Rng, Area, 330 * U, 0.8f);
        _phase = new(Angle(), Angle());
        _frequency = _target = Pick();
        _untilChange = Range(12, 18);
        foreach (Trail t in _trails)
        {
            t.Clear();
        }
    }

    private Vector2 Pick()
    {
        (float x, float y) = Ratios[Rng.Next(Ratios.Length)];
        return Chance(0.5f) ? new(x, y) : new(y, x);
    }

    protected override void Step(float dt)
    {
        _untilChange -= dt;
        if (_untilChange <= 0)
        {
            _target = Pick();
            _untilChange = Range(12, 18);
        }

        _frequency += (_target - _frequency) * (1 - MathF.Exp(-dt * 0.35f));
        _phase += _frequency * (dt * 0.62f);
        Vector2 center = _path.At(Time);
        float sx = (215 + 60 * MathF.Sin(Time * 0.13f)) * U;
        float sy = (215 + 60 * MathF.Sin(Time * 0.17f + 1)) * U;
        for (int i = 0; i < Pens; i++)
        {
            float lag = i * 0.34f;
            float x = MathF.Sin(_phase.X + lag + 0.15f * Time) + 0.16f * MathF.Sin(_phase.Y * 2 + i);
            float y = MathF.Sin(_phase.Y + lag * 0.6f) + 0.16f * MathF.Sin(_phase.X * 2 + i);
            _trails[i].Push(center + new Vector2(x * sx, y * sy), dt);
        }
    }

    public override void Draw(Scene scene)
    {
        for (int p = 0; p < Pens; p++)
        {
            Trail trail = _trails[p];
            if (trail.Count == 0)
            {
                continue;
            }

            for (int i = 1; i < trail.Count; i++)
            {
                float rest = 1 - trail.Fade(i);
                scene.Line(trail[i - 1], trail[i], (0.8f + 1.3f * rest) * U, Colors[p], 0.75f * MathF.Pow(rest, 1.6f));
            }

            scene.Glow(trail[0], 13 * U, Colors[p], 0.5f);
            scene.Disc(trail[0], 2.4f * U, new(240, 245, 255), 0.85f);
        }
    }
}
