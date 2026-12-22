namespace OledSentinel.Core.Animation.Effects;

/// <summary>Phyllotaxis: seeds placed at the golden angle bloom outward, ripple, scatter, then reform elsewhere.</summary>
public sealed class Fibonacci : Effect
{
    /// <summary>137.507…°, the angle that divides a turn by the golden ratio.</summary>
    public static readonly float GoldenAngle = MathF.PI * (3 - MathF.Sqrt(5));

    private const int Seeds = 233;
    private const float Grow = 11;
    private const float Hold = 9;
    private const float Dissolve = 7;

    private static readonly Rgb[][] Palettes =
    [
        [new(255, 190, 90), new(255, 110, 120), new(170, 90, 230)],
        [new(120, 255, 190), new(70, 190, 255), new(110, 100, 240)],
        [new(255, 150, 210), new(170, 130, 255), new(80, 180, 255)],
    ];

    private readonly Vector2[] _points = new Vector2[Seeds];
    private readonly float[] _light = new float[Seeds];
    private readonly Vector2[] _scatter = new Vector2[Seeds];
    private Wander _path = null!;
    private Rgb[] _palette = Palettes[0];
    private float _age;
    private float _spin;
    private float _direction = 1;

    protected override void Reset() => Begin();

    private void Begin()
    {
        _age = 0;
        _spin = Angle();
        _direction = Chance(0.5f) ? 1 : -1;
        _path = new Wander(Rng, Area, 290 * U, 1.1f);
        _palette = Palettes[Rng.Next(Palettes.Length)];
        for (int i = 0; i < Seeds; i++)
        {
            _scatter[i] = MathUtil.Polar(Angle(), Range(20, 130) * U);
        }
    }

    protected override void Step(float dt)
    {
        _age += dt;
        _spin += _direction * dt * 0.07f;
        if (_age > Grow + Hold + Dissolve)
        {
            Begin();
        }
    }

    public override void Draw(Scene scene)
    {
        Vector2 center = _path.At(Time);
        float front = MathUtil.Smooth(_age / Grow) * (Seeds + 12);
        float gone = Math.Clamp((_age - Grow - Hold) / Dissolve, 0, 1);
        for (int i = 0; i < Seeds; i++)
        {
            float ring = MathF.Sqrt((i + 0.5f) / Seeds);
            float born = MathUtil.Smooth((front - i) / 12);
            // Seeds leave from the outside in, each drifting along its own direction.
            float leave = MathUtil.Smooth(gone * 1.9f - (1 - ring) * 0.9f);
            float radius = 235 * U * ring * (0.85f + 0.15f * born) * (1 + 0.04f * MathF.Sin(Time * 0.8f - ring * 7));
            _points[i] = center + MathUtil.Polar(_direction * i * GoldenAngle + _spin, radius) + _scatter[i] * leave;
            float ripple = MathF.Pow(0.5f + 0.5f * MathF.Sin(ring * 13 - Time * 1.15f), 3);
            _light[i] = born * (1 - leave) * (0.20f + 0.70f * ripple);
        }

        // Neighbours 21 apart lie on the same visible spiral arm.
        for (int i = 21; i < Seeds; i++)
        {
            scene.Line(_points[i - 21], _points[i], 0.9f * U, Color(i), 0.26f * Math.Min(_light[i], _light[i - 21]));
        }

        for (int i = 0; i < Seeds; i++)
        {
            float ring = MathF.Sqrt((float)i / Seeds);
            scene.Disc(_points[i], (1.3f + 2.4f * ring) * U * (0.7f + 0.5f * _light[i]), Color(i), _light[i]);
        }
    }

    private Rgb Color(int seed) => Rgb.Gradient(_palette, MathF.Sqrt((float)seed / Seeds));
}
