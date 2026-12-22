using OledSentinel.Core.Animation.Feline;

namespace OledSentinel.Core.Animation.Effects;

/// <summary>A tabby strolls through the dark, stops to look at a drifting light, turns and wanders on.</summary>
public sealed class CaramelWanderer : Effect
{
    private enum Mood
    {
        Stroll,
        Look,
        Sit,
        Turn,
    }

    private Cat _cat = null!;
    private Wander _path = null!;
    private Mood _mood;
    private float _left;
    private float _light;
    private float _lightPhase;
    private float _bearing;

    protected override void Reset()
    {
        Coat coat = Chance(0.8f) ? Coat.Caramel : Coat.Rose;
        _cat = new Cat(Rng, coat, Range(230, 260) * U, CatPose.Stand);
        _path = new Wander(Rng, Area, 0, 1.4f);
        bool right = Chance(0.5f);
        _cat.Yaw = _bearing = right ? 0 : MathF.PI;
        _cat.Position = new(Area.Width * Range(right ? 0.25f : 0.45f, right ? 0.55f : 0.75f), Level());
        _mood = Mood.Stroll;
        _left = Range(5, 9);
        _light = 0;
        _lightPhase = Angle();
    }

    /// <summary>The height at which the cat would like to walk; it changes slowly.</summary>
    private float Level()
    {
        float top = Math.Min(1.15f * _cat.Size, Area.Height * 0.6f), bottom = Area.Height - 0.15f * _cat.Size;
        return top + (bottom - top) * Math.Clamp(_path.At(Time).Y / Area.Height, 0, 1);
    }

    protected override void Step(float dt)
    {
        _left -= dt;
        float margin = Math.Min(0.85f * _cat.Size, Area.Width * 0.3f);
        bool right = MathF.Cos(_bearing) > 0;
        bool atEdge = right ? _cat.Position.X > Area.Width - margin : _cat.Position.X < margin;
        switch (_mood)
        {
            case Mood.Stroll:
                float slope = Math.Clamp((Level() - _cat.Position.Y) / Math.Max(500 * U, 1e-6f), -0.13f, 0.13f);
                _cat.Roll += (slope * MathF.Cos(_cat.Yaw) - _cat.Roll) * Math.Min(1, 1.2f * dt);
                _cat.Walk(0.56f, dt);
                if (atEdge)
                {
                    (_mood, _bearing) = (Mood.Turn, right ? MathF.PI : 0);
                }
                else if (_left <= 0)
                {
                    (_mood, _left) = Chance(0.3f) ? (Mood.Sit, Range(4.5f, 6)) : (Mood.Look, Range(3, 4.5f));
                }

                break;
            case Mood.Look or Mood.Sit:
                _cat.Walk(0, dt);
                _cat.Target = _mood == Mood.Sit && _left > 1.2f ? CatPose.Sit : CatPose.Stand;
                if (_left <= 0)
                {
                    bool turn = Chance(0.45f);
                    _bearing = turn ? (right ? MathF.PI : 0) : _bearing;
                    (_mood, _left) = (turn ? Mood.Turn : Mood.Stroll, Range(5, 10));
                }

                break;
            default:
                // Always by way of the viewer, so its face is seen.
                float next = _cat.Yaw + Math.Clamp((_bearing - _cat.Yaw) * 2.4f, -1.9f, 1.9f) * dt;
                _cat.Walk(0.12f, dt);
                _cat.Turn(next, 1.9f, dt);
                _cat.Yaw = Math.Clamp(next, 0, MathF.PI);
                if (MathF.Abs(_bearing - _cat.Yaw) < 0.05f)
                {
                    (_mood, _left) = (Mood.Stroll, Range(6, 11));
                }

                break;
        }

        bool curious = _mood is Mood.Look or Mood.Sit;
        _light += ((curious && _left > 0.8f ? 1 : 0) - _light) * (1 - MathF.Exp(-1.8f * dt));
        _lightPhase += dt;
        _cat.Interest = curious ? LightPosition() : null;
        _cat.TailEnergy = curious ? 0.5f : 0.3f;
        _cat.Step(dt);
    }

    private Vector2 LightPosition()
    {
        float side = MathF.Cos(_bearing) > 0 ? 1 : -1;
        return _cat.Position + _cat.Size * new Vector2(
            side * (1.22f + 0.24f * MathF.Sin(_lightPhase * 0.7f)), -0.95f - 0.24f * MathF.Sin(_lightPhase * 0.93f + 1));
    }

    public override void Draw(Scene scene)
    {
        _cat.Solve();
        _cat.Rig.Draw(scene, U, _cat.Coat, _cat.Face, Math.Min(1, Time / 1.5f));
        Vector2 light = LightPosition();
        float shimmer = 0.75f + 0.25f * MathF.Sin(_lightPhase * 2.3f);
        scene.Glow(light, 17 * U, new(255, 226, 170), 0.42f * _light * shimmer);
        scene.Disc(light, 1.7f * U, new(255, 240, 214), 0.8f * _light);
    }
}
