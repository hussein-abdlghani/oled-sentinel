using OledSentinel.Core.Animation.Feline;

namespace OledSentinel.Core.Animation.Effects;

/// <summary>A contented kitten kneads a blanket that is not there; each press sends out a soft ripple.</summary>
public sealed class BiscuitMaker : Effect
{
    private const float Session = 22;
    private const float Quiet = 1.6f;
    private const int MaxRipples = 8;

    private static readonly Rgb Gold = new(255, 206, 128);
    private static readonly Rgb Blue = new(120, 176, 255);

    private readonly Ripple[] _ripples = new Ripple[MaxRipples];
    private Cat _cat = null!;
    private Vector2 _drift;
    private float _age;
    private float _tempo;
    private float _phase;
    private float _bliss;
    private int _next;

    protected override void Reset()
    {
        Array.Clear(_ripples);
        Arrive();
    }

    private void Arrive()
    {
        Coat coat = Rng.Next(4) switch { 0 => Coat.Rose, 1 => Coat.Lavender, _ => Coat.Caramel };
        _cat = new Cat(Rng, coat, Range(265, 295) * U, CatPose.Knead)
        {
            Pitch = 0.30f, Yaw = Range(0.55f, 1.05f), Haste = 9, Attention = 0, TailSpeed = 1.1f, TailEnergy = 0.45f, BreathDepth = 0.03f,
        };
        _cat.Rig.HeadScale = 1.2f;
        _cat.Rig.Mirrored = Chance(0.5f);
        _cat.Position = RandomPoint(300 * U) + new Vector2(0, 110 * U);
        _drift = MathUtil.Polar(Angle(), Range(3, 6) * U);
        _tempo = Range(0.62f, 0.8f);
        _phase = Range(0, 1);
        _age = 0;
        _bliss = 0;
    }

    /// <summary>How far a paw is raised (0 pressing, 1 highest). The two paws are half a cycle apart.</summary>
    internal static float Raised(float phase, int side)
    {
        float p = phase + (side > 0 ? 0 : 0.5f);
        p -= MathF.Floor(p);
        return p < 0.55f ? 0 : MathF.Sin(MathF.PI * MathUtil.Smooth((p - 0.55f) / 0.45f));
    }

    /// <summary>True when a paw comes down between two phases.</summary>
    internal static bool Lands(float before, float after, int side)
    {
        float shift = side > 0 ? 0 : 0.5f;
        return MathF.Floor(after + shift) > MathF.Floor(before + shift);
    }

    protected override void Step(float dt)
    {
        _age += dt;
        if (_age > Session + Quiet)
        {
            Arrive();
        }

        // The rhythm breathes: a little faster, a little slower, now and then a pause of pure happiness.
        float before = _phase;
        float pace = _tempo * (1 + 0.22f * MathF.Sin(Time * 0.37f)) * (0.35f + 0.65f * MathUtil.Smooth(0.9f + 1.4f * MathF.Sin(Time * 0.23f + 1)));
        _phase += pace * dt;
        float right = Raised(_phase, 1), left = Raised(_phase, -1);
        float sway = right - left;
        CatPose rest = CatPose.Knead;
        _bliss = 0.5f + 0.5f * MathF.Sin(Time * 0.31f);
        _cat.EyesOpen = _bliss > 0.78f ? 1 : 0;
        _cat.Target = rest with
        {
            FrontRight = rest.FrontRight + new Vector3(-0.05f * right, 0.105f * right, 0),
            FrontLeft = rest.FrontLeft + new Vector3(-0.05f * left, 0.105f * left, 0),
            Chest = rest.Chest + new Vector3(0, 0.012f * MathF.Abs(sway) - 0.01f, -0.030f * sway),
            Loin = rest.Loin + new Vector3(0, 0, 0.018f * sway),
            Head = rest.Head + new Vector3(0, 0.012f * MathF.Sin(Time * 0.8f), -0.038f * sway),
            HeadTurn = rest.HeadTurn + new Vector3(0.10f * MathF.Sin(Time * 0.27f), -0.05f * MathF.Abs(sway), 0.09f * sway + 0.08f * MathF.Sin(Time * 0.41f)),
        };
        _cat.Position += _drift * dt;
        _cat.Step(dt);

        for (int side = -1; side <= 1; side += 2)
        {
            if (Lands(before, _phase, side) && _age < Session - 1)
            {
                _cat.Solve();
                Vector3 paw = side > 0 ? rest.FrontRight : rest.FrontLeft;
                _ripples[_next++ % MaxRipples] = new Ripple(_cat.Rig.ToScreen(paw with { Y = 0 }), Time, side > 0 ? Gold : Blue);
            }
        }
    }

    public override void Draw(Scene scene)
    {
        float alpha = MathUtil.Envelope(_age, Session, 2.2f, 2.2f);
        _cat.Solve();
        const int Segments = 26;
        float flat = MathF.Sin(_cat.Pitch);
        foreach (Ripple r in _ripples)
        {
            float t = (Time - r.Born) / 2.1f;
            if (r.Born <= 0 || t >= 1)
            {
                continue;
            }

            float fade = MathUtil.Smooth(t / 0.12f) * (1 - t) * (1 - t) * alpha;
            float radius = (12 + 78 * MathF.Sqrt(t)) * U;
            Vector2 last = r.At + new Vector2(radius, 0);
            for (int i = 1; i <= Segments; i++)
            {
                Vector2 e = MathUtil.Polar(i * MathF.Tau / Segments);
                Vector2 p = r.At + new Vector2(e.X, e.Y * flat) * radius;
                // The nearer rim is brighter, and the ripple does not show through the kitten.
                float free = MathUtil.Smooth((_cat.Rig.Distance(p) + 0.005f) / 0.03f);
                scene.Line(last, p, 1.3f * U, r.Color, 0.50f * fade * (0.6f + 0.4f * e.Y) * free);
                last = p;
            }

            scene.Glow(r.At, 30 * U, r.Color, 0.20f * fade);
        }

        _cat.Rig.Draw(scene, U, _cat.Coat, _cat.Face, alpha);
    }

    private readonly record struct Ripple(Vector2 At, float Born, Rgb Color);
}
