namespace OledSentinel.Core.Animation.Effects;

/// <summary>Two strands wound around a gently bending axis, with depth shading and occasional rungs.</summary>
public sealed class Helix : Effect
{
    private const int Samples = 84;

    private static readonly Rgb Warm = new(255, 120, 170);
    private static readonly Rgb Cool = new(90, 200, 255);

    private readonly Vector2[] _a = new Vector2[Samples];
    private readonly Vector2[] _b = new Vector2[Samples];
    private Wander _path = null!;
    private float _tilt;
    private float _spin;

    protected override void Reset()
    {
        _path = new Wander(Rng, Area, 260 * U, 1.3f);
        _tilt = Angle();
        _spin = Angle();
    }

    protected override void Step(float dt)
    {
        _spin += dt * 0.85f;
        _tilt += dt * (0.045f + 0.03f * MathF.Sin(Time * 0.07f));
    }

    public override void Draw(Scene scene)
    {
        Vector2 center = _path.At(Time);
        Vector2 axis = MathUtil.Polar(_tilt);
        Vector2 side = axis.Perpendicular();
        float length = 760 * U;
        float radius = 62 * U;

        for (int i = 0; i < Samples; i++)
        {
            float t = i / (Samples - 1f) - 0.5f;
            Vector2 spine = center + axis * (t * length) + side * (34 * U * MathF.Sin(t * 4 + Time * 0.4f));
            float angle = t * MathF.Tau * 3.2f + _spin;
            _a[i] = Strand(spine, side, axis, angle, radius);
            _b[i] = Strand(spine, side, axis, angle + MathF.PI * 0.8f, radius);
        }

        for (int i = 1; i < Samples; i++)
        {
            float t = i / (Samples - 1f);
            float ends = MathUtil.Smooth(Math.Min(t, 1 - t) * 4);
            float angle = (t - 0.5f) * MathF.Tau * 3.2f + _spin;
            Segment(scene, _a, i, MathF.Sin(angle), Warm, ends);
            Segment(scene, _b, i, MathF.Sin(angle + MathF.PI * 0.8f), Cool, ends);

            if (i % 4 == 0)
            {
                // Rungs brighten and disappear along the strand rather than forming a fixed ladder.
                float shown = MathUtil.Smooth(0.5f + MathF.Sin(i * 0.9f + Time * 0.5f));
                Vector2 middle = (_a[i] + _b[i]) / 2;
                scene.Line(_a[i], middle, 1.2f * U, Warm, 0.26f * shown * ends);
                scene.Line(middle, _b[i], 1.2f * U, Cool, 0.26f * shown * ends);
                scene.Disc(_a[i], 2.6f * U, Warm, 0.7f * shown * ends);
                scene.Disc(_b[i], 2.6f * U, Cool, 0.7f * shown * ends);
            }
        }
    }

    private static Vector2 Strand(Vector2 spine, Vector2 side, Vector2 axis, float angle, float radius)
    {
        float depth = MathF.Sin(angle);
        float scale = 1 / (1 - 0.22f * depth);
        return spine + side * (MathF.Cos(angle) * radius * scale) + axis * (depth * radius * 0.18f);
    }

    private void Segment(Scene scene, Vector2[] strand, int i, float depth, Rgb color, float ends)
    {
        float near = 0.5f + 0.5f * depth;
        scene.Line(strand[i - 1], strand[i], (1.1f + 1.5f * near) * U, color, (0.14f + 0.62f * near) * ends);
    }
}
