using OledSentinel.Core.Animation.Feline;

namespace OledSentinel.Core.Animation.Effects;

/// <summary>A cat hunts one small star: look, stalk, crouch, wiggle, leap, land. The star usually gets away.</summary>
public sealed class StarlightPounce : Effect
{
    internal enum Stage
    {
        Look,
        Stalk,
        Crouch,
        Wiggle,
        Leap,
        Land,
    }

    private const float LeapSeconds = 0.82f;
    private const int MaxSparks = 14;

    private static readonly Rgb Star = new(200, 230, 255);
    private static readonly CatPose Prowl = CatPose.Stand with
    {
        Pelvis = new(-0.31f, 0.41f, 0), Loin = new(-0.02f, 0.40f, 0), Chest = new(0.28f, 0.37f, 0), Head = new(0.56f, 0.47f, 0),
        Seated = 0.2f, Tail = new(-0.15f, 0.8f, 0),
    };

    private readonly Spark[] _sparks = new Spark[MaxSparks];
    private readonly Trail _trail = new(36, 0.035f);
    private Cat _cat = null!;
    private Vector2 _star;
    private Vector2 _home;
    private Vector2 _from;
    private Vector2 _to;
    private float _stageAge;
    private float _shine;
    private float _height;
    private bool _escapes;

    /// <summary>What the cat is doing, for tests.</summary>
    internal Stage Now { get; private set; }

    /// <summary>Height of the current leap above the ground, in body units.</summary>
    internal float Airborne { get; private set; }

    internal Vector2 CatPosition => _cat.Position;

    protected override void Reset()
    {
        Array.Clear(_sparks);
        _trail.Clear();
        _cat = new Cat(Rng, Cat.AnyCoat(Rng), Range(215, 240) * U, CatPose.Stand);
        _cat.Position = new(Area.Width * Range(0.3f, 0.7f), Area.Height * Range(0.5f, 0.85f));
        _cat.Yaw = Chance(0.5f) ? 0 : MathF.PI;
        _shine = 0;
        NewStar();
        _star = _home;
        Enter(Stage.Look);
    }

    private void Enter(Stage stage)
    {
        Now = stage;
        _stageAge = 0;
    }

    /// <summary>Puts the next star within reach of a short stalk, on the side with more room.</summary>
    private void NewStar()
    {
        float size = _cat.Size;
        float side = Chance(Math.Clamp(1 - _cat.Position.X / Area.Width, 0.15f, 0.85f)) ? 1 : -1;
        float margin = Math.Min(0.7f * size, Area.Width * 0.25f);
        float x = Math.Clamp(_cat.Position.X + side * Range(2.2f, 3.4f) * size, margin, Area.Width - margin);
        float ground = Math.Clamp(_cat.Position.Y + Range(-0.9f, 0.9f) * size, Math.Min(1.5f * size, Area.Height * 0.6f), Area.Height - 0.3f * size);
        _home = new(x, ground - Range(0.45f, 0.8f) * size);
    }

    protected override void Step(float dt)
    {
        _stageAge += dt;
        float size = Math.Max(_cat.Size, 1e-6f);
        Vector2 hover = _home + new Vector2(0.10f * MathF.Sin(Time * 1.3f), 0.08f * MathF.Sin(Time * 1.9f + 1)) * size;
        _star += (hover - _star) * (1 - MathF.Exp(-2.6f * dt));
        _trail.Push(_star, dt);
        _cat.Interest = _star;
        float side = _star.X >= _cat.Position.X ? 1 : -1;
        float heading = side > 0 ? 0 : MathF.PI;
        float gap = MathF.Abs(_star.X - _cat.Position.X) / size;
        _cat.Roll += (0 - _cat.Roll) * (Now == Stage.Leap ? 0 : 1 - MathF.Exp(-9 * dt));
        switch (Now)
        {
            case Stage.Look:
                (_cat.Target, _cat.Haste, _cat.TailEnergy, _cat.TailSpeed) = (CatPose.Stand, 3.5f, 0.4f, 2);
                _shine = Math.Min(1, _shine + 0.7f * dt);
                _cat.Walk(0, dt);
                if (TurnTo(heading, dt) && _stageAge > 2)
                {
                    Enter(Stage.Stalk);
                }

                break;
            case Stage.Stalk:
                (_cat.Target, _cat.TailEnergy, _cat.TailSpeed) = (Prowl, 0.16f, 3);
                TurnTo(heading, dt);
                // Slowly, with freezes. Heading for the star's ground level as well.
                float creep = 0.34f * MathUtil.Smooth(0.75f + 1.3f * MathF.Sin(_stageAge * 2.1f));
                _cat.Walk(gap > 1.45f ? creep : 0, dt);
                float drop = Math.Clamp((_home.Y + 0.6f * size - _cat.Position.Y) / size, -1, 1);
                _cat.Position += new Vector2(0, drop * 0.35f * _cat.Speed * dt * size);
                if ((gap <= 1.5f && _stageAge > 1.2f) || _stageAge > 9)
                {
                    Enter(Stage.Crouch);
                }

                break;
            case Stage.Crouch:
                (_cat.Target, _cat.Haste, _cat.TailEnergy) = (CatPose.Crouch, 5, 0.2f);
                _cat.Walk(0, dt);
                if (_stageAge > 0.9f)
                {
                    Enter(Stage.Wiggle);
                }

                break;
            case Stage.Wiggle:
                float shake = MathF.Sin(_stageAge * 17) * MathUtil.Envelope(_stageAge, 1.25f, 0.3f, 0.2f);
                (_cat.Haste, _cat.TailEnergy, _cat.TailSpeed) = (22, 0.45f, 9);
                _cat.Walk(0, dt);
                _cat.Target = CatPose.Crouch with
                {
                    Pelvis = CatPose.Crouch.Pelvis + new Vector3(-0.02f + 0.012f * shake, 0.045f + 0.014f * shake, 0.05f * shake),
                    Loin = CatPose.Crouch.Loin + new Vector3(0, 0.01f, 0.02f * shake),
                };
                if (_stageAge > 1.25f)
                {
                    _from = _cat.Position;
                    float reach = Math.Clamp(gap - 0.25f, 0.5f, 1.7f);
                    _to = new(_cat.Position.X + side * reach * size, _cat.Position.Y + Math.Clamp((_home.Y + 0.62f * size - _cat.Position.Y) / size, -0.5f, 0.5f) * size);
                    _height = Range(0.42f, 0.62f);
                    _escapes = Chance(0.6f);
                    Enter(Stage.Leap);
                }

                break;
            case Stage.Leap:
                Leap(dt, size);
                break;
            default:
                (_cat.Target, _cat.Haste, _cat.TailEnergy, _cat.TailSpeed) = (_stageAge < 0.35f ? CatPose.Crouch : CatPose.Stand, 9, 0.4f, 2);
                _cat.Walk(0, dt);
                if (_stageAge > 1.4f)
                {
                    if (!_escapes)
                    {
                        NewStar();
                        _star = _home;
                        _trail.Clear();
                    }

                    Enter(Stage.Look);
                }

                break;
        }

        _cat.Step(dt);
    }

    private bool TurnTo(float heading, float dt)
    {
        // Between left and right a cat turns by way of the viewer.
        float current = MathF.Abs(_cat.Yaw);
        float next = current + Math.Clamp((heading - current) * 3, -2.4f, 2.4f) * dt;
        _cat.Turn(next, 2.4f, dt);
        _cat.Yaw = Math.Clamp(next, 0, MathF.PI);
        return MathF.Abs(heading - _cat.Yaw) < 0.08f;
    }

    private void Leap(float dt, float size)
    {
        float t = Math.Min(1, _stageAge / LeapSeconds);
        Airborne = 4 * _height * t * (1 - t);
        _cat.Position = Vector2.Lerp(_from, _to, t) - new Vector2(0, Airborne * size);
        (_cat.Haste, _cat.TailEnergy) = (15, 0.15f);
        _cat.Walk(0, 0);
        _cat.Target = t switch
        {
            < 0.38f => CatPose.Leap,
            < 0.62f => CatPose.Tuck,
            _ => CatPose.Leap with { FrontRight = new(0.52f, 0.12f, 0.07f), FrontLeft = new(0.46f, 0.07f, -0.07f), HindRight = new(-0.30f, 0.20f, 0.08f), HindLeft = new(-0.36f, 0.17f, -0.08f) },
        };
        float side = _to.X >= _from.X ? 1 : -1;
        float climb = MathF.Atan2(4 * _height * (1 - 2 * t), Math.Max(MathF.Abs(_to.X - _from.X) / size, 0.3f));
        _cat.Roll += (-side * 0.42f * climb - _cat.Roll) * (1 - MathF.Exp(-14 * dt));

        if (_escapes && _stageAge > 0.42f && _stageAge - dt <= 0.42f)
        {
            NewStar();
        }

        if (t >= 1)
        {
            Airborne = 0;
            _cat.Position = _to;
            if (!_escapes)
            {
                for (int i = 0; i < MaxSparks; i++)
                {
                    _sparks[i] = new Spark(_star, MathUtil.Polar(Angle(), Range(20, 85) * U), Range(1.2f, 2.4f), Time);
                }

                _shine = 0;
            }

            Enter(Stage.Land);
        }
    }

    public override void Draw(Scene scene)
    {
        float pulse = 0.8f + 0.2f * MathF.Sin(Time * 3.1f);
        for (int i = _trail.Count - 1; i > 0; i--)
        {
            float a = 1 - _trail.Fade(i);
            scene.Line(_trail[i], _trail[i - 1], (0.8f + 1.4f * a) * U, Star, 0.42f * a * a * _shine);
        }

        scene.Glow(_star, 24 * U, Star, 0.50f * _shine * pulse);
        scene.Disc(_star, 2.3f * U, new(240, 248, 255), 0.85f * _shine);
        for (int k = 0; k < 4; k++)
        {
            Vector2 ray = MathUtil.Polar(k * MathF.PI / 2 + 0.25f * MathF.Sin(Time * 0.6f)) * (6 + 3 * pulse) * U;
            scene.Line(_star + ray * 0.4f, _star + ray, 0.9f * U, Star, 0.45f * _shine * pulse);
        }

        foreach (Spark s in _sparks)
        {
            float age = Time - s.Born;
            if (s.Life > 0 && age < s.Life)
            {
                float slow = 1 - MathF.Exp(-2.2f * age);
                float a = MathUtil.Smooth(1 - age / s.Life);
                scene.Glow(s.From + s.Velocity * slow + new Vector2(0, 9 * age * age * U), 6 * U, Star, 0.35f * a);
                scene.Disc(s.From + s.Velocity * slow + new Vector2(0, 9 * age * age * U), 1.2f * U, Star, 0.6f * a);
            }
        }

        _cat.Solve();
        _cat.Rig.Draw(scene, U, _cat.Coat, _cat.Face, Math.Min(1, Time / 1.5f));
    }

    private readonly record struct Spark(Vector2 From, Vector2 Velocity, float Life, float Born);
}
