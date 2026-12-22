namespace OledSentinel.Core.Animation.Effects;

/// <summary>Dust spirals together, a small star swells, then sheds expanding shells that cool to black.</summary>
public sealed class Supernova : Effect
{
    private const int Particles = 300;
    private const float Gather = 6;
    private const float Shine = 3.5f;
    private const float Burst = 11;
    private const float Rest = 1.2f;

    private static readonly Rgb[][] Palettes =
    [
        [new(255, 244, 220), new(255, 180, 90), new(240, 80, 110), new(110, 50, 170)],
        [new(230, 250, 255), new(110, 215, 255), new(120, 110, 255), new(130, 50, 170)],
        [new(255, 235, 250), new(255, 140, 210), new(160, 90, 255), new(50, 80, 200)],
    ];

    private readonly Mote[] _motes = new Mote[Particles];
    private Rgb[] _palette = Palettes[0];
    private Vector2 _origin;
    private Vector2 _drift;
    private float _age;

    protected override void Reset() => Begin();

    private void Begin()
    {
        _age = 0;
        _palette = Palettes[Rng.Next(Palettes.Length)];
        _origin = RandomPoint(330 * U);
        _drift = MathUtil.Polar(Angle(), 5 * U);
        for (int i = 0; i < Particles; i++)
        {
            // Two shells plus stragglers, seen as a projected sphere so the rim is naturally denser.
            float z = Range(-1, 1);
            float shell = i % 3 == 0 ? Range(0.25f, 0.75f) : i % 3 == 1 ? Range(0.86f, 1) : Range(0.55f, 0.62f);
            _motes[i] = new Mote(Angle(), MathF.Sqrt(1 - z * z) * shell, Range(0, 1), Range(0.6f, 1.5f), Range(0.55f, 1));
        }
    }

    protected override void Step(float dt)
    {
        _age += dt;
        _origin += _drift * dt;
        if (_age > Gather + Shine + Burst + Rest)
        {
            Begin();
        }
    }

    public override void Draw(Scene scene)
    {
        float burst = _age - Gather - Shine;
        if (burst < 0)
        {
            DrawFormation(scene);
        }
        else
        {
            DrawRemnant(scene, burst);
        }

        // The star swells smoothly and dies over a second and a half; there is no flash frame.
        float star = MathUtil.Smooth((_age - Gather * 0.5f) / (Gather * 0.5f + Shine)) * (1 - MathUtil.Smooth(burst / 1.6f));
        float size = 0.6f + 0.5f * star + 0.05f * MathF.Sin(Time * 3);
        scene.Glow(_origin, 62 * U * size, _palette[1], 0.32f * star);
        scene.Glow(_origin, 20 * U * size, _palette[0], 0.7f * star);
        scene.Disc(_origin, 4 * U * size, _palette[0], 0.85f * star);
    }

    private void DrawFormation(Scene scene)
    {
        for (int i = 0; i < Particles / 2; i++)
        {
            Mote m = _motes[i];
            float t = Math.Clamp((_age - m.Delay * 2.5f) / (Gather - 1), 0, 1);
            if (t is <= 0 or >= 1)
            {
                continue;
            }

            float radius = (60 + 210 * m.Reach) * U * (1 - t * t);
            float angle = m.Angle + 3.2f * t * t;
            Vector2 p = _origin + MathUtil.Polar(angle, radius);
            Vector2 tail = _origin + MathUtil.Polar(angle - 0.05f - 0.10f * t, radius * (1.01f + 0.04f * t));
            float alpha = 0.6f * MathUtil.Envelope(t, 1, 0.3f, 0.2f);
            scene.Line(tail, p, 1.2f * m.Size * U, _palette[2], alpha);
        }
    }

    private void DrawRemnant(Scene scene, float burst)
    {
        foreach (Mote m in _motes)
        {
            float life = Burst * m.Life;
            float t = burst / life;
            if (t >= 1)
            {
                continue;
            }

            // Drag: fast at first, asymptotically approaching the final radius.
            float reach = 330 * U * m.Reach;
            float radius = reach * (1 - MathF.Exp(-burst * 0.62f));
            float before = reach * (1 - MathF.Exp(-Math.Max(0, burst - 0.22f) * 0.62f));
            Vector2 direction = MathUtil.Polar(m.Angle + burst * 0.012f);
            float alpha = 0.72f * MathUtil.Smooth(burst / 0.7f) * (1 - t) * (1 - t);
            Rgb color = Rgb.Gradient(_palette, t);
            scene.Line(_origin + direction * before, _origin + direction * radius, m.Size * U, color, alpha * 0.6f);
            scene.Disc(_origin + direction * radius, 1.3f * m.Size * U, color, alpha);
        }

        float shock = 360 * U * (1 - MathF.Exp(-burst * 0.7f));
        scene.Ring(_origin, shock, 1.2f * U, _palette[2], 0.22f * MathUtil.Smooth(burst / 0.6f) * MathF.Exp(-burst * 0.7f));
    }

    /// <param name="Reach">Projected distance from the centre as a fraction of the remnant radius.</param>
    private readonly record struct Mote(float Angle, float Reach, float Delay, float Size, float Life);
}
