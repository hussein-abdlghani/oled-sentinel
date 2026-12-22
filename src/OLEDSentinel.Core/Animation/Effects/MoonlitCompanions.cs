using OledSentinel.Core.Animation.Feline;

namespace OledSentinel.Core.Animation.Effects;

/// <summary>Two cats meet, touch noses, circle each other, rest side by side and part again.</summary>
public sealed class MoonlitCompanions : Effect
{
    internal enum Act
    {
        Approach,
        Greet,
        Circle,
        Rest,
        Part,
    }

    private const float Leave = 5.5f;
    private const float Dark = 1.4f;

    private Cat _gold = null!;
    private Cat _cool = null!;
    private Vector2 _middle;
    private Vector2 _drift;
    private float _age;
    private float _orbit;
    private float _turning;
    private float _glimmer;
    private bool _blinked;
    private bool _goldThere;
    private bool _coolThere;
    private float _side;

    internal Act Now { get; private set; }

    /// <summary>Distance between the bodies in body units, measured on the ground.</summary>
    internal float Separation
    {
        get
        {
            Vector2 d = _gold.Position - _cool.Position;
            d.Y /= MathF.Sin(_gold.Pitch);
            return d.Length() / Math.Max(_gold.Size, 1e-6f);
        }
    }

    protected override void Reset() => Begin();

    private void Begin()
    {
        Coat second = Rng.Next(3) switch { 0 => Coat.Jade, 1 => Coat.Moon, _ => Coat.Lavender };
        // The bold one is a little larger, quicker and holds its tail high; the other is shy.
        _gold = new Cat(Rng, Coat.Caramel, 205 * U, CatPose.Stand) { Pitch = 0.36f, TailSpeed = 2.1f, TailEnergy = 0.35f };
        _cool = new Cat(Rng, second, 186 * U, CatPose.Stand) { Pitch = 0.36f, TailSpeed = 1.4f, TailEnergy = 0.22f };
        _middle = RandomPoint(520 * U);
        _middle.Y = Math.Clamp(_middle.Y, Math.Min(320 * U, Area.Height * 0.5f), Area.Height - 130 * U);
        _drift = MathUtil.Polar(Angle(), 5 * U);
        float apart = Math.Min(2.3f * _gold.Size, Area.Width * 0.42f);
        _gold.Position = _middle + new Vector2(-apart, Range(-50, 60) * U);
        _cool.Position = _middle + new Vector2(apart, Range(-50, 60) * U);
        (_gold.Yaw, _cool.Yaw) = (0.2f, MathF.PI - 0.25f);
        _turning = Chance(0.5f) ? 1 : -1;
        _glimmer = 0;
        Enter(Act.Approach);
    }

    private void Enter(Act act)
    {
        (Now, _age, _blinked, _goldThere, _coolThere) = (act, 0, false, false, false);
        _side = _gold.Position.X <= _cool.Position.X ? 1 : -1;
        if (act == Act.Circle)
        {
            _orbit = 0;
        }
    }

    protected override void Step(float dt)
    {
        _age += dt;
        _middle += _drift * dt;
        (_gold.Haste, _cool.Haste) = (3.2f, 2.4f);
        (_gold.Interest, _cool.Interest) = (_cool.HeadPosition, _gold.HeadPosition);
        _gold.EyesOpen = _cool.EyesOpen = 1;
        float unit = _gold.Size;
        switch (Now)
        {
            case Act.Approach:
                (_gold.Target, _cool.Target) = (CatPose.Stand, CatPose.Stand);
                // Muzzles are about 0.72 units ahead of the body, so this is nose to nose.
                bool here = Come(_gold, ref _goldThere, _middle - new Vector2(0.79f * _gold.Size, 0), 0, 0.55f, dt);
                bool there = Come(_cool, ref _coolThere, _middle + new Vector2(0.79f * _cool.Size, 0), MathF.PI, _age < 1.2f ? 0.1f : 0.42f, dt);
                if ((here && there) || _age > 14)
                {
                    Enter(Act.Greet);
                }

                break;
            case Act.Greet:
                Stop(dt);
                float lean = MathUtil.Envelope(_age, 4.2f, 1.2f, 1);
                _gold.Target = Lean(lean, 0.055f);
                _cool.Target = Lean(lean, 0.035f);
                _gold.Turn(0, 2, dt);
                _cool.Turn(MathF.PI, 2, dt);
                if (_age > 1.6f && !_blinked)
                {
                    _blinked = true;
                    _gold.SlowBlink();
                    _cool.SlowBlink();
                }

                if (_age > 4.4f)
                {
                    Enter(Act.Circle);
                }

                break;
            case Act.Circle:
                (_gold.Target, _cool.Target) = (CatPose.Stand, CatPose.Stand);
                _orbit += 0.60f * MathUtil.Smooth(_age / 1.5f) * dt;
                Orbit(_gold, MathF.PI, dt);
                Orbit(_cool, 0, dt);
                if (_orbit > MathF.Tau * 0.92f)
                {
                    Enter(Act.Rest);
                }

                break;
            case Act.Rest:
                Rest(unit, dt);
                break;
            default:
                (_gold.Target, _cool.Target) = (CatPose.Stand, CatPose.Stand);
                (_gold.Interest, _cool.Interest) = (null, _age < 1.6f ? _gold.HeadPosition : null);
                _gold.WalkTo(_gold.Position + new Vector2(-300, 40) * U, 0.6f, dt);
                _cool.WalkTo(_cool.Position + new Vector2(300, -30) * U, _age < 1 ? 0.05f : 0.5f, dt);
                if (_age > Leave + Dark)
                {
                    Begin();
                }

                break;
        }

        KeepApart(dt);
        _glimmer += ((Now == Act.Rest && _age < 8 ? 1 : 0) - _glimmer) * (1 - MathF.Exp(-0.7f * dt));
        _gold.Step(dt);
        _cool.Step(dt);
    }

    private void Stop(float dt)
    {
        _gold.Walk(0, dt);
        _cool.Walk(0, dt);
    }

    private static CatPose Lean(float amount, float reach) => CatPose.Stand with
    {
        Head = CatPose.Stand.Head + amount * new Vector3(reach, -0.03f, 0),
        Chest = CatPose.Stand.Chest + amount * new Vector3(0.4f * reach, -0.01f, 0),
        Tail = new(0.55f + 0.7f * amount, 1.7f, 0),
    };

    private void Orbit(Cat cat, float phase, float dt)
    {
        // Follows a point that leads by about a quarter turn, which bends the path into a circle.
        float radius = 0.86f * _gold.Size;
        Vector2 e = MathUtil.Polar(phase + _turning * (_orbit + 0.55f), radius);
        cat.WalkTo(_middle + new Vector2(e.X, e.Y * MathF.Sin(cat.Pitch)), 0.72f, dt);
    }

    private void Rest(float unit, float dt)
    {
        // Side by side, facing the viewer, each at its own angle.
        float side = _side;
        bool a = Come(_gold, ref _goldThere, _middle - new Vector2(side * 0.36f * unit, 0), MathF.PI / 2 - side * 0.30f, 0.6f, dt);
        bool b = Come(_cool, ref _coolThere, _middle + new Vector2(side * 0.36f * unit, 0.03f * unit), MathF.PI / 2 - side * 0.05f, 0.6f, dt);
        if (a)
        {
            _gold.Target = CatPose.Sit;
        }

        if (b)
        {
            _cool.Target = CatPose.Sit;
        }

        if (a && b)
        {
            bool dozing = _age is > 6 and < 9;
            _cool.EyesOpen = dozing ? 0.1f : 1;
            _cool.Target = CatPose.Sit with { Head = CatPose.Sit.Head + new Vector3(0, -0.015f, dozing ? side * 0.05f : 0) };
            (_gold.Interest, _cool.Interest) = (_age % 7 < 2.6f ? _cool.HeadPosition : null, null);
        }

        if (_age > 5 && !_blinked)
        {
            _blinked = true;
            _gold.SlowBlink();
        }

        if (_age > 12.5f)
        {
            Enter(Act.Part);
        }
    }

    /// <summary>Walks to a place and turns to a heading there. Returns true when both are done.</summary>
    private static bool Come(Cat cat, ref bool there, Vector2 place, float heading, float speed, float dt)
    {
        there = there || cat.WalkTo(place, speed, dt);
        if (!there)
        {
            return false;
        }

        cat.Settle(place, dt);
        return cat.Turn(heading, 2.2f, dt);
    }

    /// <summary>Neither cat ever walks through the other.</summary>
    private void KeepApart(float dt)
    {
        float wanted = Now is Act.Circle or Act.Part ? 0.95f : 0.62f;
        float overlap = wanted - Separation;
        if (overlap > 0)
        {
            Vector2 d = _gold.Position - _cool.Position;
            d = d.LengthSquared() < 1e-9f ? Vector2.UnitX : Vector2.Normalize(d);
            Vector2 push = d * overlap * _gold.Size * Math.Min(1, 3 * dt);
            _gold.Position += push;
            _cool.Position -= push;
        }
    }

    public override void Draw(Scene scene)
    {
        float alpha = 0.92f * (Now switch
        {
            Act.Approach => MathUtil.Smooth(_age / 2),
            Act.Part => MathUtil.Smooth((Leave - _age) / 2.5f),
            _ => 1,
        });
        _gold.Solve();
        _cool.Solve();
        // The one further down the screen stands in front.
        bool goldInFront = _gold.Position.Y >= _cool.Position.Y;
        (Cat back, Cat front) = goldInFront ? (_cool, _gold) : (_gold, _cool);
        back.Rig.Draw(scene, U, back.Coat, back.Face, alpha, 0.8f, front.Rig);
        front.Rig.Draw(scene, U, front.Coat, front.Face, alpha, 0.8f);
        DrawGlimmer(scene, 0.55f * _glimmer);
    }

    /// <summary>A thin crescent that keeps them company while they rest.</summary>
    private void DrawGlimmer(Scene scene, float alpha)
    {
        Vector2 at = _middle + new Vector2(60 * MathF.Sin(Time * 0.13f), -1.62f * _gold.Size / Math.Max(U, 1e-6f) + 14 * MathF.Sin(Time * 0.21f)) * U;
        Rgb moon = new(206, 220, 255);
        const int Steps = 16;
        Vector2 lastOut = default, lastIn = default;
        for (int i = 0; i <= Steps; i++)
        {
            float a = -0.42f + (MathF.PI * 0.5f + 0.84f) * i / Steps * 1.05f;
            float t = (float)i / Steps;
            Vector2 outer = at + MathUtil.Polar(a, 21 * U);
            Vector2 inner = at + MathUtil.Polar(a, (21 - 8 * MathF.Sin(MathF.PI * t)) * U);
            if (i > 0)
            {
                scene.Line(lastOut, outer, 1.3f * U, moon, 0.8f * alpha);
                scene.Line(lastIn, inner, U, moon, 0.45f * alpha);
            }

            (lastOut, lastIn) = (outer, inner);
        }

        scene.Glow(at + MathUtil.Polar(0.45f, 14 * U), 34 * U, moon, 0.14f * alpha);
    }
}
