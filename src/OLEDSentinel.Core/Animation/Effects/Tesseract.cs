namespace OledSentinel.Core.Animation.Effects;

/// <summary>A hypercube rotated in 4D planes, projected 4D → 3D → 2D.</summary>
public sealed class Tesseract : Effect
{
    private const int EdgeSegments = 4;
    private const float ViewDistance4 = 3.1f;
    private const float ViewDistance3 = 4.2f;

    /// <summary>All 16 combinations of ±1/2 in four dimensions, normalised so each vertex has length 1.</summary>
    public static IReadOnlyList<Vector4> Vertices { get; } =
        [.. Enumerable.Range(0, 16).Select(i => new Vector4(Sign(i, 0), Sign(i, 1), Sign(i, 2), Sign(i, 3)) / 2)];

    /// <summary>The 32 pairs of vertices that differ in exactly one coordinate.</summary>
    public static IReadOnlyList<(int A, int B)> Edges { get; } =
        [.. from a in Enumerable.Range(0, 16) from bit in Enumerable.Range(0, 4) let b = a ^ (1 << bit) where a < b select (a, b)];

    private static readonly Rgb Outer = new(80, 220, 255);
    private static readonly Rgb Inner = new(190, 100, 255);

    private readonly Vector2[] _points = new Vector2[16];
    private readonly float[] _w = new float[16];
    private readonly float[] _z = new float[16];
    private Wander _path = null!;
    private float _xw;
    private float _yz;
    private float _zw;
    private float _xy;

    private static int Sign(int index, int bit) => ((index >> bit) & 1) * 2 - 1;

    protected override void Reset()
    {
        _path = new Wander(Rng, Area, 230 * U, 1.1f);
        (_xw, _yz, _zw, _xy) = (Angle(), Angle(), Angle(), Angle());
    }

    protected override void Step(float dt)
    {
        _xw += dt * (0.34f + 0.12f * MathF.Sin(Time * 0.11f));
        _zw += dt * (0.21f + 0.10f * MathF.Sin(Time * 0.07f + 2));
        _yz += dt * 0.17f;
        _xy += dt * 0.09f;
    }

    /// <summary>Rotates in the plane spanned by two of the four axes. Preserves length.</summary>
    internal static Vector4 Rotate(Vector4 v, int i, int j, float angle)
    {
        (float sin, float cos) = MathF.SinCos(angle);
        (float a, float b) = (v[i], v[j]);
        v[i] = a * cos - b * sin;
        v[j] = a * sin + b * cos;
        return v;
    }

    public override void Draw(Scene scene)
    {
        Vector2 center = _path.At(Time);
        for (int i = 0; i < 16; i++)
        {
            Vector4 v = Rotate(Rotate(Rotate(Rotate(Vertices[i], 0, 3, _xw), 2, 3, _zw), 1, 2, _yz), 0, 1, _xy);
            float scale4 = 1.9f / Math.Max(0.5f, ViewDistance4 - 1.9f * v.W);
            Vector3 p = new Vector3(v.X, v.Y, v.Z) * (scale4 * 1.9f);
            _points[i] = center + MathUtil.Project(p, ViewDistance3, out _) * (150 * U);
            _w[i] = 0.5f + 0.5f * v.W;
            _z[i] = Math.Clamp(0.5f + 0.35f * p.Z, 0, 1);
        }

        foreach ((int a, int b) in Edges)
        {
            Vector2 last = _points[a];
            for (int k = 1; k <= EdgeSegments; k++)
            {
                float t = (float)k / EdgeSegments;
                Vector2 next = Vector2.Lerp(_points[a], _points[b], t);
                float w = float.Lerp(_w[a], _w[b], t);
                float z = float.Lerp(_z[a], _z[b], t);
                scene.Line(last, next, (0.9f + 1.5f * w) * U, Rgb.Lerp(Inner, Outer, w), 0.10f + 0.60f * z * (0.35f + 0.65f * w));
                last = next;
            }
        }

        for (int i = 0; i < 16; i++)
        {
            Rgb color = Rgb.Lerp(Inner, Outer, _w[i]);
            scene.Glow(_points[i], 11 * U, color, 0.32f * _z[i]);
            scene.Disc(_points[i], (1.4f + 1.4f * _w[i]) * U, new(230, 240, 255), 0.25f + 0.55f * _z[i]);
        }
    }
}
