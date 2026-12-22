namespace OledSentinel.Core.Animation.Effects;

/// <summary>
/// Planets on Keplerian ellipses around a dim sun. Positions come from Kepler's equation instead of
/// numerical integration, so orbits are exact and can never decay or escape.
/// </summary>
public sealed class Orbital : Effect
{
    private const int TracePoints = 46;

    private static readonly Rgb[] Colors =
        [new(255, 170, 110), new(110, 215, 255), new(190, 150, 255), new(130, 255, 200), new(255, 130, 170)];

    private Body[] _bodies = [];
    private Wander _path = null!;
    private float _yaw;

    protected override void Reset()
    {
        _path = new Wander(Rng, Area, 330 * U, 0.8f);
        _yaw = Angle();
        _bodies = new Body[Colors.Length];
        float axis = Range(70, 82);
        for (int i = 0; i < _bodies.Length; i++)
        {
            // Kepler's third law: period grows with the 3/2 power of the semi-major axis.
            float period = 5.2f * MathF.Pow(axis / 76, 1.5f);
            _bodies[i] = new Body(axis * U, Range(0.04f, 0.3f), period, Angle(), Angle(), Range(-0.28f, 0.28f),
                Range(2.6f, 5), Colors[i], i is 1 or 3);
            axis *= Range(1.38f, 1.5f);
        }
    }

    protected override void Step(float dt) => _yaw += dt * 0.035f;

    /// <summary>Solves E - e·sin(E) = M by Newton's method; converges quickly for moderate eccentricity.</summary>
    internal static float EccentricAnomaly(float meanAnomaly, float eccentricity)
    {
        float m = MathF.IEEERemainder(meanAnomaly, MathF.Tau);
        float e = m;
        for (int i = 0; i < 6; i++)
        {
            e -= (e - eccentricity * MathF.Sin(e) - m) / (1 - eccentricity * MathF.Cos(e));
        }

        return e;
    }

    private Vector3 Position(in Body b, float time)
    {
        float e = EccentricAnomaly(b.Phase + time * MathF.Tau / b.Period, b.Eccentricity);
        float x = b.Axis * (MathF.Cos(e) - b.Eccentricity);
        float y = b.Axis * MathF.Sqrt(1 - b.Eccentricity * b.Eccentricity) * MathF.Sin(e);
        Vector3 p = Vector3.Transform(new(x, y, 0), Matrix4x4.CreateRotationZ(b.Periapsis + time * 0.02f) * Matrix4x4.CreateRotationX(b.Inclination));
        float pitch = 1.02f + 0.25f * MathF.Sin(Time * 0.05f);
        return Vector3.Transform(p, Matrix4x4.CreateRotationZ(_yaw) * Matrix4x4.CreateRotationX(pitch));
    }

    private Vector2 OnScreen(Vector2 center, Vector3 p, out float near)
    {
        Vector2 v = MathUtil.Project(p, 1200 * U, out _);
        near = Math.Clamp(0.5f + p.Z / (600 * U), 0, 1);
        return center + v;
    }

    public override void Draw(Scene scene)
    {
        Vector2 center = _path.At(Time);
        float breath = 0.5f + 0.5f * MathF.Sin(Time * 0.8f);
        scene.Glow(center, 34 * U, new(255, 190, 110), 0.30f + 0.10f * breath);
        scene.Glow(center, 13 * U, new(255, 226, 170), 0.65f);
        scene.Disc(center, 4 * U, new(255, 244, 220), 0.8f);

        foreach (Body b in _bodies)
        {
            float span = Math.Min(b.Period * 0.7f, 14);
            Vector2 last = OnScreen(center, Position(b, Time), out float near);
            Vector2 planet = last;
            float planetNear = near;
            for (int i = 1; i <= TracePoints; i++)
            {
                float rest = 1 - (float)i / TracePoints;
                Vector2 p = OnScreen(center, Position(b, Time - span * i / TracePoints), out near);
                scene.Line(last, p, (0.8f + 0.9f * rest) * U, b.Color, 0.75f * rest * rest * (0.4f + 0.6f * near));
                last = p;
            }

            float size = b.Size * (0.75f + 0.5f * planetNear) * U;
            scene.Glow(planet, size * 4.5f, b.Color, 0.32f);
            scene.Disc(planet, size, b.Color, 0.55f + 0.4f * planetNear);
            if (b.HasMoon)
            {
                Vector2 moon = MathUtil.Polar(Time * 2.1f + b.Phase, size * 3.4f);
                scene.Disc(planet + moon * new Vector2(1, 0.55f), 1.3f * U, new(225, 230, 245), 0.7f);
            }
        }
    }

    private readonly record struct Body(
        float Axis, float Eccentricity, float Period, float Phase, float Periapsis, float Inclination, float Size, Rgb Color, bool HasMoon);
}
