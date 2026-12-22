namespace OledSentinel.Core.Animation.Feline;

/// <summary>
/// One living cat: a rig plus the things every cat does by itself (breathing, blinking, ear and tail
/// movement, looking at something) and a walk whose paws stay where they are put down. What the cat
/// does, and why, is up to each effect.
/// </summary>
internal sealed class Cat
{
    private readonly Random _rng;
    private CatPose _towards;
    private CatFace _face;
    private Vector2 _look;
    private Vector2 _earTarget;
    private float _nextBlink;
    private float _blinkAge = 10;
    private float _blinkLife = 0.24f;
    private float _nextEar;
    private float _earAge = 10;
    private float _breathPhase;
    private float _tailPhase;
    private float _walk;
    private float _eyes = 1;

    public Cat(Random rng, Coat coat, float size, CatPose pose, float detail = 0.021f)
    {
        Rig = new CatRig(detail);
        _rng = rng;
        Coat = coat;
        Size = size;
        Target = Pose = _towards = pose;
        _nextBlink = 1 + 3 * rng.NextSingle();
        _nextEar = 1 + 4 * rng.NextSingle();
        _breathPhase = rng.NextSingle() * MathF.Tau;
        _tailPhase = rng.NextSingle() * MathF.Tau;
        Cycle = rng.NextSingle();
        Rig.HeadScale = 1.04f + 0.07f * rng.NextSingle();
    }

    public CatRig Rig { get; }

    public Coat Coat { get; }

    /// <summary>Screen position of the ground below the body.</summary>
    public Vector2 Position { get; set; }

    public float Size { get; }

    public float Yaw { get; set; }

    public float Pitch { get; set; } = 0.12f;

    public float Roll { get; set; }

    public CatPose Pose { get; private set; }

    /// <summary>The posture the cat is moving into.</summary>
    public CatPose Target { get; set; }

    /// <summary>How quickly it gets there; about 1 is languid and 10 is a pounce.</summary>
    public float Haste { get; set; } = 3;

    /// <summary>Position in the walking cycle.</summary>
    public float Cycle { get; private set; }

    /// <summary>Current walking speed in body units per second.</summary>
    public float Speed { get; private set; }

    public float EyesOpen { get; set; } = 1;

    public float TailEnergy { get; set; } = 0.28f;

    public float TailSpeed { get; set; } = 1.7f;

    public float BreathDepth { get; set; } = 0.018f;

    public float BreathRate { get; set; } = 0.35f;

    /// <summary>Screen position that has the cat's attention, if any.</summary>
    public Vector2? Interest { get; set; }

    /// <summary>1 while awake; lower values keep the head where the posture puts it.</summary>
    public float Attention { get; set; } = 1;

    public ref CatFace Face => ref _face;

    public bool Blinking => _blinkAge < _blinkLife;

    /// <summary>Approximate screen position of the head.</summary>
    public Vector2 HeadPosition => Position + new Vector2(MathF.Cos(Yaw) * Pose.Head.X, -Pose.Head.Y) * Size;

    /// <summary>The long, trusting blink cats give to those they like.</summary>
    public void SlowBlink()
    {
        _blinkAge = 0;
        _blinkLife = 1.7f;
    }

    /// <summary>Moves along the current heading. Call every step; a speed of 0 lets the cat come to a halt.</summary>
    public void Walk(float speed, float dt)
    {
        Speed += (speed - Speed) * (1 - MathF.Exp(-4 * dt));
        float distance = Speed * dt;
        Cycle += distance / CatGait.Stride;
        Position += GroundStep(Yaw, distance);
        float wanted = MathUtil.Smooth(Speed / 0.22f);
        _walk += Math.Clamp(wanted - _walk, -2.6f * dt, 2.6f * dt);
    }

    /// <summary>Turns towards a heading, stepping on the spot. Returns true once it faces that way.</summary>
    public bool Turn(float heading, float rate, float dt)
    {
        float delta = MathUtil.AngleDelta(Yaw, heading);
        float step = Math.Clamp(delta * 3, -rate, rate) * dt;
        Yaw = MathF.IEEERemainder(Yaw + step, MathF.Tau);
        if (Speed < 0.2f && MathF.Abs(step) > 0.3f * dt)
        {
            Cycle += 0.75f * dt * Math.Min(1, MathF.Abs(step / dt));
            _walk = Math.Min(0.5f, _walk + 3.6f * dt);
        }

        return MathF.Abs(delta) < 0.06f;
    }

    /// <summary>Walks to a place on the ground plane, slowing down on arrival. Returns true when there.</summary>
    public bool WalkTo(Vector2 place, float speed, float dt)
    {
        Vector2 d = place - Position;
        d.Y /= Math.Max(MathF.Sin(Pitch), 0.1f);
        float distance = d.Length() / Math.Max(Size, 1e-6f);
        if (distance < 0.13f)
        {
            Walk(0, dt);
            return true;
        }

        float heading = MathF.Atan2(d.Y, d.X);
        Turn(heading, 2.4f, dt);
        float ahead = Math.Max(0, MathF.Cos(MathUtil.AngleDelta(Yaw, heading)));
        Walk(speed * ahead * ahead * Math.Clamp(distance / 0.35f, 0.25f, 1), dt);
        return false;
    }

    /// <summary>Comes to rest exactly at a place it has almost reached.</summary>
    public void Settle(Vector2 place, float dt)
    {
        Position += (place - Position) * (1 - MathF.Exp(-1.8f * dt));
        Walk(0, dt);
    }

    public void Step(float dt)
    {
        // Two smoothing stages give every change of posture a soft start as well as a soft end.
        float blend = 1 - MathF.Exp(-Haste * dt);
        _towards = CatPose.Lerp(_towards, Target, blend);
        Pose = CatPose.Lerp(Pose, _towards, blend);
        _breathPhase += dt * BreathRate * MathF.Tau;
        _tailPhase += dt * TailSpeed;

        _blinkAge += dt;
        _nextBlink -= dt;
        if (_nextBlink <= 0)
        {
            (_blinkAge, _blinkLife, _nextBlink) = (0, 0.24f, 2.5f + 4.5f * _rng.NextSingle());
        }

        _eyes += (EyesOpen - _eyes) * (1 - MathF.Exp(-4 * dt));
        float shut = Blinking ? MathF.Pow(Math.Max(0, MathF.Sin(MathF.PI * _blinkAge / _blinkLife)), 0.6f) : 0;
        _face.Eyes = _eyes * (1 - shut);

        _earAge += dt;
        _nextEar -= dt;
        if (_nextEar <= 0)
        {
            float turn = 0.25f + 0.55f * _rng.NextSingle();
            _earTarget = _rng.Next(3) switch { 0 => new(turn, 0), 1 => new(0, turn), _ => new(0.6f * turn) };
            (_earAge, _nextEar) = (0, 2 + 5 * _rng.NextSingle());
        }

        Vector2 ears = _earAge < 0.45f ? _earTarget : Vector2.Zero;
        _face.Ears += (ears - _face.Ears) * (1 - MathF.Exp(-14 * dt));
        _face.Whiskers = MathF.Sin(_breathPhase * 0.5f) * 0.4f;
        Look(dt);
    }

    /// <summary>Updates the rig. Must follow <see cref="Step"/> before drawing or measuring.</summary>
    public void Solve()
    {
        CatPose pose = CatGait.Walk(Pose, Cycle, _walk);
        pose = pose with { HeadTurn = pose.HeadTurn + new Vector3(_look, 0) };
        (Rig.Position, Rig.Size, Rig.Roll) = (Position, Size, Roll);
        Rig.Solve(pose, _face, Yaw, Pitch, _tailPhase, TailEnergy, 1 + BreathDepth * MathF.Sin(_breathPhase));
    }

    /// <summary>Screen movement for a step on the ground plane.</summary>
    public Vector2 GroundStep(float heading, float units)
    {
        Vector2 v = new Vector2(MathF.Cos(heading), MathF.Sin(heading) * MathF.Sin(Pitch)) * units * Size;
        return Vector2.Transform(v, Matrix3x2.CreateRotation(Roll));
    }

    private void Look(float dt)
    {
        // Unless something is interesting, the face is turned slightly towards the viewer.
        Vector2 wanted = new(0.32f * MathF.Cos(Yaw), 0);
        Vector2 gaze = Vector2.Zero;
        if (Interest is { } at)
        {
            Vector2 d = at - HeadPosition;
            float length = Math.Max(d.Length(), 1e-6f);
            float yaw = MathUtil.AngleDelta(Yaw, MathF.Atan2(0.45f * length, d.X));
            float pitch = MathF.Atan2(-d.Y, MathF.Sqrt(d.X * d.X + 0.2f * length * length));
            wanted = new(Math.Clamp(yaw, -1.25f, 1.25f), Math.Clamp(pitch, -0.55f, 0.55f));
            gaze = new(Math.Clamp(yaw - _look.X, -1, 1), Math.Clamp(pitch - _look.Y, -1, 1));
        }

        _look += (wanted * Attention - _look) * (1 - MathF.Exp(-3.5f * dt));
        _face.Gaze += (gaze - _face.Gaze) * (1 - MathF.Exp(-9 * dt));
    }

    public static Coat AnyCoat(Random rng) => rng.Next(6) switch
    {
        0 => Coat.Lavender,
        1 => Coat.Jade,
        2 => Coat.Moon,
        3 => Coat.Rose,
        _ => Coat.Caramel,
    };
}
