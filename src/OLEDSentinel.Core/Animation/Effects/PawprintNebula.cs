using OledSentinel.Core.Animation.Feline;

namespace OledSentinel.Core.Animation.Effects;

/// <summary>Seen from above, a small cat explores the void; its pawprints dissolve into drifting constellations.</summary>
public sealed class PawprintNebula : Effect
{
    internal const int MaxPrints = 34;
    internal const float PrintLife = 10.5f;

    private const int Motes = 13;
    private const float Crisp = 2.6f;

    /// <summary>Four toes, then the three-lobed main pad, in units of the print (Y towards the toes).</summary>
    private static readonly (Vector2 At, float Radius)[] Pads = BuildPads();

    private readonly Print[] _prints = new Print[MaxPrints];
    private Cat _cat = null!;
    private Vector2 _goal;
    private float _rest;
    private float _hue;
    private int _next;

    /// <summary>Prints that are still visible.</summary>
    internal int Visible => _prints.Count(p => p.Born > 0 && Time - p.Born < PrintLife);

    protected override void Reset()
    {
        Array.Clear(_prints);
        _next = 0;
        _hue = Range(0, 1);
        _cat = new Cat(Rng, Cat.AnyCoat(Rng), Range(170, 190) * U, CatPose.Stand) { Pitch = 0.72f, Yaw = Angle() };
        _cat.Position = RandomPoint(260 * U);
        _rest = 0;
        ChooseGoal();
    }

    private void ChooseGoal()
    {
        // Far enough for a proper walk, and not straight back.
        _goal = RandomPoint(200 * U);
        for (int i = 0; i < 8; i++)
        {
            Vector2 d = _goal - _cat.Position;
            if (d.Length() > 420 * U && MathF.Abs(MathUtil.AngleDelta(_cat.Yaw, MathF.Atan2(d.Y, d.X))) < 2.2f)
            {
                break;
            }

            _goal = RandomPoint(200 * U);
        }
    }

    protected override void Step(float dt)
    {
        float before = _cat.Cycle;
        if (_rest > 0)
        {
            _rest -= dt;
            _cat.Walk(0, dt);
            // Looks back at what is left of its own path.
            Print last = _prints[(_next + MaxPrints - 5) % MaxPrints];
            _cat.Interest = last.Born > 0 ? last.At : _goal;
            if (_rest <= 0)
            {
                ChooseGoal();
            }
        }
        else
        {
            _cat.Interest = null;
            // A gently weaving line instead of a ruler.
            Vector2 weave = MathUtil.Polar(Time * 0.5f, 90 * U);
            Vector2 d = _goal - _cat.Position;
            if (_cat.WalkTo(d.Length() > 220 * U ? _goal + weave : _goal, 0.62f, dt))
            {
                _rest = Range(2, 3.6f);
            }
        }

        _cat.Step(dt);
        foreach (CatGait.Paw paw in (ReadOnlySpan<CatGait.Paw>)[CatGait.Paw.HindRight, CatGait.Paw.FrontRight, CatGait.Paw.HindLeft, CatGait.Paw.FrontLeft])
        {
            if (_cat.Speed > 0.1f && !CatGait.IsPlanted(before, paw) && CatGait.IsPlanted(_cat.Cycle, paw))
            {
                Leave(paw);
            }
        }
    }

    private void Leave(CatGait.Paw paw)
    {
        bool front = paw is CatGait.Paw.FrontLeft or CatGait.Paw.FrontRight;
        float side = paw is CatGait.Paw.FrontRight or CatGait.Paw.HindRight ? 0.085f : -0.085f;
        float ahead = (front ? 0.30f : -0.36f) + CatGait.Stride * CatGait.Contact / 2;
        Vector2 at = _cat.Position + _cat.GroundStep(_cat.Yaw, ahead) + _cat.GroundStep(_cat.Yaw + MathF.PI / 2, side);
        // Cats place the hind paw in the print of the front paw, so that print is already there.
        foreach (Print p in _prints)
        {
            if (p.Born > 0 && Time - p.Born < 3 && Vector2.Distance(p.At, at) < 26 * U)
            {
                return;
            }
        }

        _prints[_next] = new Print(at, _cat.Yaw, Time, Angle(), _hue + Time * 0.012f);
        _next = (_next + 1) % MaxPrints;
    }

    public override void Draw(Scene scene)
    {
        float flat = MathF.Sin(_cat.Pitch);
        _cat.Solve();
        foreach (Print p in _prints)
        {
            float age = Time - p.Born;
            if (p.Born > 0 && age < PrintLife)
            {
                DrawPrint(scene, p, age, flat);
            }
        }

        _cat.Rig.Draw(scene, U, _cat.Coat, _cat.Face, Math.Min(1, Time / 1.5f));
    }

    private void DrawPrint(Scene scene, in Print print, float age, float flat)
    {
        float loose = MathUtil.Smooth((age - Crisp) / 4.5f);
        float fade = MathUtil.Smooth(age / 0.25f) * MathF.Pow(1 - age / PrintLife, 1.4f);
        Vector2 forward = MathUtil.Polar(print.Heading), right = forward.Perpendicular();
        // A fresh print is still under the cat.
        bool close = Vector2.Distance(print.At, _cat.Position) < 1.3f * _cat.Size;
        Rgb young = _cat.Coat.Light, old = Rgb.Hue(print.Hue);
        Vector2 lastToe = default;
        for (int i = 0; i < Pads.Length; i++)
        {
            (Vector2 pad, float radius) = Pads[i];
            Vector2 g = (forward * pad.Y + right * pad.X) * 15 * U;
            // Each mote leaves on its own curl; together they turn into a small slow whirl.
            float angle = print.Seed + i * 2.399f;
            Vector2 drift = MathUtil.Polar(angle + 1.1f * loose, (24 + 11 * (i % 4)) * U) * loose
                + MathUtil.Polar(print.Seed + 0.5f * age, 14 * U) * loose;
            Vector2 at = print.At + new Vector2(g.X, g.Y * flat) + drift;
            float free = close ? MathUtil.Smooth((_cat.Rig.Distance(at) + 0.01f) / 0.04f) : 1;
            float twinkle = free * (1 - loose * (0.35f + 0.35f * MathF.Sin(age * 2.7f + i * 1.9f)));
            Rgb color = Rgb.Lerp(young, old, loose);
            float r = float.Lerp(radius * 15, 1.5f, loose) * U;
            scene.Disc(at, r, color, 0.52f * fade * twinkle);
            if (i % 3 == 0)
            {
                scene.Glow(at, (9 + 7 * loose) * U, color, 0.22f * fade * twinkle);
            }

            if (i is > 0 and < 5)
            {
                // Toes stay linked for a while: the constellation of a paw.
                scene.Line(lastToe, at, 0.9f * U, old, 0.34f * fade * loose * (1 - loose) * 4);
            }

            lastToe = at;
        }
    }

    private static (Vector2, float)[] BuildPads()
    {
        List<(Vector2, float)> pads =
        [
            (new(-0.62f, 0.32f), 0.21f), (new(-0.24f, 0.78f), 0.23f), (new(0.24f, 0.78f), 0.23f), (new(0.62f, 0.32f), 0.21f),
        ];
        foreach ((float x, float y, float r) in (ReadOnlySpan<(float, float, float)>)
                 [(0, 0, 0.24f), (-0.18f, -0.14f, 0.22f), (0.18f, -0.14f, 0.22f), (0, -0.20f, 0.24f), (-0.32f, -0.30f, 0.17f), (0.32f, -0.30f, 0.17f), (0, -0.34f, 0.17f), (-0.14f, 0.02f, 0.16f), (0.14f, 0.02f, 0.16f)])
        {
            pads.Add((new(x, y), r));
        }

        System.Diagnostics.Debug.Assert(pads.Count == Motes);
        return [.. pads];
    }

    private readonly record struct Print(Vector2 At, float Heading, float Born, float Seed, float Hue);
}
