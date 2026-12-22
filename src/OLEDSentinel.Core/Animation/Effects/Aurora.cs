namespace OledSentinel.Core.Animation.Effects;

/// <summary>Curtains of thin vertical rays hang from slowly folding ribbons.</summary>
public sealed class Aurora : Effect
{
    private const int Columns = 110;
    private const int RaySegments = 4;

    private static readonly (Rgb Low, Rgb High)[] Palettes =
        [(new(90, 255, 190), new(70, 110, 255)), (new(80, 220, 255), new(180, 80, 255)), (new(150, 255, 150), new(230, 90, 200))];

    private Ribbon[] _ribbons = [];

    protected override void Reset()
    {
        int offset = Rng.Next(Palettes.Length);
        _ribbons = [.. Enumerable.Range(0, 3).Select(i => new Ribbon(
            new Wander(Rng, Area, 230 * U, 0.8f), Range(0, 100), Range(0.5f, 0.72f) * Area.Width, Palettes[(i + offset) % Palettes.Length]))];
    }

    protected override void Step(float dt)
    {
        // The curtains are pure functions of time.
    }

    public override void Draw(Scene scene)
    {
        foreach (Ribbon r in _ribbons)
        {
            Vector2 center = r.Path.At(Time);
            float t = Time * 0.35f;
            Vector2 last = default;
            for (int i = 0; i < Columns; i++)
            {
                float u = i / (Columns - 1f);
                float x = u * 7 + r.Seed;
                // Horizontal folding bunches rays together like cloth seen edge-on.
                float fold = 0.075f * MathF.Sin(x * 1.3f + t * 1.1f) + 0.04f * MathF.Sin(x * 2.9f - t * 1.7f);
                float lift = 46 * MathF.Sin(x * 0.8f + t) + 24 * MathF.Sin(x * 1.9f - t * 1.4f) + 10 * MathF.Sin(x * 4.3f + t * 2.1f);
                Vector2 p = center + new Vector2((u - 0.5f + fold) * r.Width, lift * U);
                float ends = MathUtil.Smooth(Math.Min(u, 1 - u) * 5);
                float curtain = 0.5f + 0.5f * MathF.Sin(x * 1.7f - t * 2.3f) * MathF.Sin(x * 0.6f + t * 1.3f);
                float ray = 0.55f + 0.45f * MathF.Sin(i * 2.4f + MathF.Sin(t * 2 + i * 0.37f) * 2);
                float light = ends * (0.12f + 0.88f * curtain);

                if (i > 0)
                {
                    scene.Line(last, p, 1.8f * U, r.Palette.Low, 0.68f * light);
                }

                last = p;
                float height = (40 + 115 * curtain * ray) * U;
                Vector2 from = p;
                for (int k = 1; k <= RaySegments; k++)
                {
                    float h = (float)k / RaySegments;
                    Vector2 to = p + new Vector2(8 * U * h * MathF.Sin(x + t), -height * h);
                    scene.Line(from, to, 1.1f * U, Rgb.Lerp(r.Palette.Low, r.Palette.High, h), 0.48f * light * ray * (1 - h + 0.12f));
                    from = to;
                }
            }
        }
    }

    private sealed record Ribbon(Wander Path, float Seed, float Width, (Rgb Low, Rgb High) Palette);
}
