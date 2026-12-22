using OledSentinel.Core.Animation.Feline;

namespace OledSentinel.Core.Animation.Effects;

/// <summary>A kitten bats a ball of yarn, chases it and bats it again. The strand it leaves behind fades.</summary>
public sealed class KittyAndYarn : Effect
{
    internal enum Mood
    {
        Watch,
        Chase,
        Bat,
        Flop,
    }

    private const float BallSize = 0.125f;
    private const float Reach = 0.60f;
    private const float Contact = 0.42f;
    private const int StrandPoints = 130;

    private static readonly Rgb[] Wools = [new(255, 150, 170), new(130, 214, 235), new(206, 170, 255), new(255, 176, 120)];

    private readonly Trail _strand = new(StrandPoints, 0.045f);
    private Cat _cat = null!;
    private Rgb _wool;
    private Vector2 _ball;
    private float _velocity;
    private Quaternion _spin = Quaternion.Identity;
    private float _drift;
    private float _moodAge;
    private float _patience;
    private float _curl;

    internal Mood Now { get; private set; }

    internal Vector2 Ball => _ball;

    internal float BallVelocity => _velocity;

    internal int Taps { get; private set; }

    /// <summary>Distance between the striking paw and the surface of the ball at the last tap, in body units.</summary>
    internal float LastTapGap { get; private set; }

    protected override void Reset()
    {
        _strand.Clear();
        Coat coat = Chance(0.6f) ? Coat.Caramel : Cat.AnyCoat(Rng);
        _cat = new Cat(Rng, coat, Range(215, 240) * U, CatPose.Sit) { Pitch = 0.20f, TailEnergy = 0.45f };
        _cat.Rig.HeadScale = 1.2f;
        _wool = Wools[Rng.Next(Wools.Length)];
        float ground = Math.Clamp(Area.Height * Range(0.4f, 0.85f), Math.Min(1.2f * _cat.Size, Area.Height * 0.7f), Area.Height - 0.2f * _cat.Size);
        bool right = Chance(0.5f);
        _cat.Position = new(Area.Width * (right ? 0.35f : 0.65f), ground);
        _cat.Yaw = right ? 0 : MathF.PI;
        _ball = _cat.Position + new Vector2((right ? 1 : -1) * 1.2f * _cat.Size, 0);
        _velocity = 0;
        _drift = Angle();
        _curl = Angle();
        Taps = 0;
        Enter(Mood.Watch, Range(1.4f, 2.4f));
    }

    private void Enter(Mood mood, float patience)
    {
        (Now, _moodAge, _patience) = (mood, 0, patience);
    }

    protected override void Step(float dt)
    {
        _moodAge += dt;
        float size = Math.Max(_cat.Size, 1e-6f);
        float side = _ball.X >= _cat.Position.X ? 1 : -1;
        MoveBall(dt, size);
        _cat.Interest = _ball - new Vector2(0, BallSize * size);
        float gap = MathF.Abs(_ball.X - _cat.Position.X) / size;
        switch (Now)
        {
            case Mood.Watch:
                (_cat.Target, _cat.Haste, _cat.TailSpeed) = (CatPose.Sit, 3, 2);
                Face(side, dt);
                _cat.Walk(0, dt);
                if (_moodAge > _patience)
                {
                    Enter(Mood.Chase, 0);
                }

                break;
            case Mood.Chase:
                (_cat.Target, _cat.Haste, _cat.TailSpeed) = (CatPose.Stand, 4.5f, 2.4f);
                bool facing = Face(side, dt);
                // Walks up to within reach, or backs away by turning if the ball rolled underneath.
                _cat.Walk(facing && gap > Reach ? Math.Clamp((gap - Reach) * 1.8f, 0.12f, 0.95f) : 0, dt);
                if (facing && gap <= Reach + 0.03f && MathF.Abs(_velocity) < 0.12f * size)
                {
                    Enter(Mood.Bat, 1.15f);
                }

                break;
            case Mood.Bat:
                Bat(side, dt, size);
                break;
            default:
                (_cat.Target, _cat.Haste, _cat.TailSpeed) = (CatPose.Flop, 3.2f, 3);
                _cat.Walk(0, dt);
                if (_moodAge > _patience)
                {
                    Enter(Mood.Watch, Range(0.8f, 1.6f));
                }

                break;
        }

        // The whole scene also drifts very slowly up or down.
        float rise = 5 * MathF.Sin(Time * 0.11f + _drift) * U * dt;
        float y = Math.Clamp(_cat.Position.Y + rise, Math.Min(1.2f * size, Area.Height * 0.7f), Area.Height - 0.12f * size);
        _ball.Y += y - _cat.Position.Y;
        _cat.Position = new(_cat.Position.X, y);
        _cat.Step(dt);
        _strand.Push(_ball, dt);
    }

    private bool Face(float side, float dt)
    {
        float heading = side > 0 ? 0 : MathF.PI;
        float next = _cat.Yaw + Math.Clamp((heading - _cat.Yaw) * 3.2f, -3, 3) * dt;
        _cat.Turn(next, 3, dt);
        _cat.Yaw = Math.Clamp(next, 0, MathF.PI);
        return MathF.Abs(heading - _cat.Yaw) < 0.12f;
    }

    private void Bat(float side, float dt, float size)
    {
        _cat.Walk(0, dt);
        (_cat.Haste, _cat.TailSpeed) = (13, 5);
        // Lifts the near paw, holds it for a moment, taps.
        float lift = MathUtil.Smooth(_moodAge / 0.26f) * MathUtil.Smooth((Contact + 0.02f - _moodAge) / 0.14f);
        float follow = MathUtil.Envelope(_moodAge - Contact + 0.12f, 0.5f, 0.12f, 0.3f);
        Vector3 paw = new(0.40f - 0.04f * lift + 0.08f * follow, 0.035f + 0.27f * lift + 0.08f * follow, 0.08f);
        CatPose rest = CatPose.Knead with { Pelvis = new(-0.24f, 0.22f, 0), Loin = new(-0.05f, 0.33f, 0), Chest = new(0.17f, 0.35f, 0), Head = new(0.33f, 0.60f, 0) };
        _cat.Target = side > 0 ? rest with { FrontRight = paw } : rest with { FrontLeft = paw with { Z = -0.08f } };
        if (_moodAge >= Contact && _moodAge - dt < Contact)
        {
            // Away from the cat, or a hook back past it when the edge is near.
            float margin = Math.Min(1.1f * size, Area.Width * 0.3f);
            bool cornered = side > 0 ? _ball.X > Area.Width - margin : _ball.X < margin;
            float strength = Range(1.7f, 2.9f) * size;
            _velocity = (cornered ? -side : side) * strength;
            Taps++;
            LastTapGap = Math.Max(0, MathF.Abs(_ball.X - _cat.Position.X) / size - BallSize - 0.48f);
        }

        if (_moodAge > _patience)
        {
            float choice = Rng.NextSingle();
            Enter(choice < 0.3f ? Mood.Flop : choice < 0.55f ? Mood.Watch : Mood.Chase, choice < 0.3f ? Range(3, 4.5f) : Range(1, 2));
        }
    }

    private void MoveBall(float dt, float size)
    {
        _velocity *= MathF.Exp(-1.25f * dt);
        if (MathF.Abs(_velocity) < 0.03f * size)
        {
            _velocity = 0;
        }

        float margin = Math.Min(0.45f * size, Area.Width * 0.12f);
        float x = _ball.X + _velocity * dt;
        if (x < margin || x > Area.Width - margin)
        {
            _velocity *= -0.5f;
            x = Math.Clamp(x, margin, Area.Width - margin);
        }

        // Rolls without slipping, with a slight wobble of the axis.
        float angle = (x - _ball.X) / (BallSize * size);
        _spin = Quaternion.Normalize(Quaternion.CreateFromAxisAngle(Vector3.Normalize(new(0.18f, 0.1f, 1)), angle) * _spin);
        _ball.X = x;
    }

    public override void Draw(Scene scene)
    {
        float alpha = Math.Min(1, Time / 1.5f);
        float size = _cat.Size;
        _cat.Solve();
        DrawStrand(scene, alpha);
        _cat.Rig.Draw(scene, U, _cat.Coat, _cat.Face, alpha);

        // The ball: windings are tilted circles on a sphere, brighter in front.
        Vector2 center = _ball - new Vector2(0, BallSize * size);
        float r = BallSize * size;
        scene.Glow(center, 1.7f * r, _wool, 0.10f * alpha);
        const int Steps = 18;
        for (int w = 0; w < 7; w++)
        {
            float offset = (w % 3 - 1) * 0.36f, ring = MathF.Sqrt(1 - offset * offset);
            Quaternion tilt = _spin * Quaternion.CreateFromYawPitchRoll(w * 0.9f, w * 1.37f, 0);
            Vector3 last = default;
            for (int i = 0; i <= Steps; i++)
            {
                (float s, float c) = MathF.SinCos(i * MathF.Tau / Steps);
                Vector3 p = Vector3.Transform(new(c * ring, s * ring, offset), tilt);
                if (i > 0)
                {
                    float near = Math.Clamp(0.5f + 0.5f * p.Z, 0, 1);
                    scene.Line(center + new Vector2(last.X, last.Y) * r, center + new Vector2(p.X, p.Y) * r, 1.2f * U, _wool, (0.04f + 0.52f * near * near) * alpha);
                }

                last = p;
            }
        }

        scene.Ring(center, r, 1.3f * U, _wool, 0.40f * alpha);
    }

    private void DrawStrand(Scene scene, float alpha)
    {
        // Loose wool never lies straight: away from the ball it settles into shallow loops.
        float travelled = 0;
        Vector2 from = _strand.Count > 0 ? _strand[0] : default, last = from;
        for (int i = 1; i < _strand.Count; i++)
        {
            Vector2 to = _strand[i];
            float step = Vector2.Distance(from, to);
            if (step < 0.5f * U)
            {
                continue;
            }

            travelled += step;
            from = to;
            float phase = to.X / Math.Max(24 * U, 1e-6f) + _curl;
            float loose = MathUtil.Smooth(travelled / Math.Max(90 * U, 1e-6f));
            Vector2 next = to + new Vector2(13 * MathF.Cos(phase * 1.3f), -9 + 11 * MathF.Sin(phase) + 7 * MathF.Sin(phase * 0.43f)) * loose * U;
            float free = MathUtil.Smooth((_cat.Rig.Distance(next) + 0.005f) / 0.03f);
            scene.Line(last, next, 1.4f * U, _wool, 0.62f * (1 - _strand.Fade(i)) * alpha * free);
            last = next;
        }
    }
}
