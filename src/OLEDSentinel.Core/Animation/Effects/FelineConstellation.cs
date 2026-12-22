using OledSentinel.Core.Animation.Feline;

namespace OledSentinel.Core.Animation.Effects;

/// <summary>Drifting stars gather into the outline of a cat, which stretches, looks round and scatters again.</summary>
public sealed class FelineConstellation : Effect
{
    internal const int Stars = 92;

    private const float Gather = 5.5f;
    private const float Alive = 11;
    private const float Scatter = 5;
    private const float Cycle = Gather + Alive + Scatter;

    private static readonly CatPose[] Shapes = [CatPose.Sit, CatPose.Bow, CatPose.Arch, CatPose.Stand, CatPose.Reach];

    private readonly Vector2[] _position = new Vector2[Stars];
    private readonly Vector2[] _velocity = new Vector2[Stars];
    private readonly Vector2[] _target = new Vector2[Stars];
    private readonly Vector2[] _loose = new Vector2[Stars];
    private readonly float[] _size = new float[Stars];
    private Cat _cat = null!;
    private Vector2 _drift;
    private float _age;
    private float _hue;
    private int _shape;

    /// <summary>0 while the stars drift freely, 1 while they form a cat.</summary>
    internal float Formed => MathUtil.Smooth(_age / (Gather * 0.75f)) * MathUtil.Smooth((Gather + Alive + 1.5f - _age) / 1.5f);

    /// <summary>Mean distance of the stars from their places in the figure, in body units.</summary>
    internal float Error
    {
        get
        {
            float sum = 0;
            for (int i = 0; i < Stars; i++)
            {
                sum += Vector2.Distance(_position[i], _target[i]);
            }

            return sum / Stars / Math.Max(_cat.Size, 1e-6f);
        }
    }

    protected override void Reset()
    {
        _shape = Rng.Next(Shapes.Length);
        _hue = Range(0, 1);
        _age = 0;
        Place(RandomPoint(360 * U));
        for (int i = 0; i < Stars; i++)
        {
            _position[i] = _cat.Position + _loose[i];
            _velocity[i] = default;
            _size[i] = Range(1.1f, 2.3f);
        }
    }

    private void Place(Vector2 at)
    {
        _cat = new Cat(Rng, Coat.Moon, Range(290, 325) * U, Shapes[_shape], 0.032f)
        {
            Yaw = Chance(0.5f) ? 0.25f : MathF.PI - 0.25f, Pitch = 0.1f, Haste = 1.5f, TailEnergy = 0.3f, TailSpeed = 1.2f, Attention = 0.8f,
        };
        _cat.Rig.Merged = true;
        _cat.Position = at + new Vector2(0, 0.42f * _cat.Size);
        _drift = MathUtil.Polar(Angle(), Range(6, 11) * U);
        for (int i = 0; i < Stars; i++)
        {
            _loose[i] = MathUtil.Polar(Angle(), MathF.Sqrt(Rng.NextSingle()) * 520 * U) - new Vector2(0, 0.42f * _cat.Size);
        }
    }

    protected override void Step(float dt)
    {
        _age += dt;
        if (_age > Cycle)
        {
            _age = 0;
            _shape = (_shape + Rng.Next(1, Shapes.Length)) % Shapes.Length;
            Place(RandomPoint(360 * U));
        }
        else if (_age - dt < Gather + 0.45f * Alive && _age >= Gather + 0.45f * Alive)
        {
            // Halfway through its life the figure moves into another posture.
            _cat.Target = Shapes[(_shape + 3) % Shapes.Length];
        }

        _cat.Position += _drift * dt;
        _cat.Step(dt);
        _cat.Solve();
        Aim();

        float formed = Formed;
        float stiffness = float.Lerp(0.5f, 16, formed), damping = 2 * MathF.Sqrt(stiffness);
        float limit = float.Lerp(110, 420, formed) * U;
        for (int i = 0; i < Stars; i++)
        {
            Vector2 float2 = _cat.Position + _loose[i] + MathUtil.Polar(Time * 0.23f + i * 1.7f, 34 * U);
            Vector2 goal = Vector2.Lerp(float2, _target[i], formed);
            _velocity[i] += ((goal - _position[i]) * stiffness - _velocity[i] * damping) * dt;
            float speed = _velocity[i].Length();
            if (speed > limit)
            {
                _velocity[i] *= limit / speed;
            }

            _position[i] += _velocity[i] * dt;
        }
    }

    /// <summary>Spreads the stars along the outline, starting at the nose and denser where it bends.</summary>
    private void Aim()
    {
        Silhouette outline = _cat.Rig.Outline;
        outline.Trace();
        int start = 0, first = 0, count = 0;
        foreach (int end in outline.CurveEnds)
        {
            if (end - start > count)
            {
                (first, count) = (start, end - start);
            }

            start = end;
        }

        if (count < 8)
        {
            return;
        }

        // The last point repeats the first.
        int n = count - 1;
        Vector2 nose = _cat.Rig.Flatten(_cat.Rig.OnHead(new(0.17f, -0.03f, 0)));
        int origin = 0;
        float total = 0;
        for (int i = 0; i < n; i++)
        {
            total += Weight(i);
            origin = Vector2.DistanceSquared(At(i), nose) < Vector2.DistanceSquared(At(origin), nose) ? i : origin;
        }

        float walked = 0;
        int k = origin;
        float piece = Weight(k);
        for (int s = 0; s < Stars; s++)
        {
            float wanted = total * s / Stars;
            while (walked + piece < wanted)
            {
                walked += piece;
                piece = Weight(++k);
            }

            _target[s] = _cat.Rig.ToScreen(Vector2.Lerp(At(k), At(k + 1), Math.Clamp((wanted - walked) / Math.Max(piece, 1e-6f), 0, 1)));
        }

        Vector2 At(int i) => outline.Points[first + i % n];

        float Weight(int i)
        {
            Vector2 a = At(i) - At(i + n - 1), b = At(i + 1) - At(i);
            float bend = MathF.Abs(MathUtil.AngleDelta(MathF.Atan2(a.Y, a.X), MathF.Atan2(b.Y, b.X)));
            return b.Length() + 0.035f * bend;
        }
    }

    public override void Draw(Scene scene)
    {
        float formed = Formed;
        float seen = MathUtil.Smooth(_age / 1.6f) * MathUtil.Smooth((Cycle - _age) / 2.2f);
        float reach = 0.17f * _cat.Size;
        for (int i = 0; i < Stars; i++)
        {
            int next = (i + 1) % Stars;
            Vector2 a = _position[i], b = _position[next];
            float flow = 0.5f + 0.5f * MathF.Sin(Time * 0.9f - i * MathF.Tau * 2 / Stars);
            Rgb color = Rgb.Lerp(Rgb.Hue(_hue + Time * 0.012f + 0.10f * flow), new(200, 214, 255), 0.35f);
            float near = 1 - MathUtil.Smooth(Vector2.Distance(a, b) / Math.Max(reach, 1e-6f) - 0.35f);
            scene.Line(a, b, 1.1f * U, color, (0.22f + 0.36f * flow) * near * formed * formed * seen);
            float twinkle = 0.7f + 0.3f * MathF.Sin(Time * (1.1f + 0.13f * (i % 7)) + i * 2.1f);
            scene.Disc(a, _size[i] * U, color, (0.45f + 0.40f * formed) * twinkle * seen);
            if (i % 2 == 0)
            {
                scene.Glow(a, _size[i] * 5 * U, color, 0.26f * twinkle * seen);
            }
        }

        // Once the figure holds together it opens its eyes.
        float awake = MathUtil.Smooth((formed - 0.85f) / 0.15f) * MathUtil.Smooth((_age - Gather * 0.8f) / 2) * seen;
        Rgb light = Rgb.Lerp(Rgb.Hue(_hue + Time * 0.012f), new(220, 228, 255), 0.5f);
        _cat.Rig.DrawFace(scene, U, new(light, light, light, light), _cat.Face, 0.85f * awake);
    }
}
