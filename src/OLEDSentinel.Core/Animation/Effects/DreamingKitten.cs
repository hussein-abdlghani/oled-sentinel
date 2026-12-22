using OledSentinel.Core.Animation.Feline;

namespace OledSentinel.Core.Animation.Effects;

/// <summary>A sleeping kitten breathes, twitches and rearranges itself while small dreams float away.</summary>
public sealed class DreamingKitten : Effect
{
    private const float Nap = 21;
    private const float Quiet = 2;
    private const int MaxDreams = 16;

    private readonly Dream[] _dreams = new Dream[MaxDreams];
    private Cat _cat = null!;
    private Vector2 _drift;
    private float _age;
    private float _change;
    private float _nextTwitch;
    private float _nextDream;
    private int _next;

    protected override void Reset()
    {
        Array.Clear(_dreams);
        LieDown();
    }

    private void LieDown()
    {
        Coat coat = Rng.Next(3) switch { 0 => Coat.Lavender, 1 => Coat.Moon, _ => Coat.Caramel };
        bool curled = Chance(0.7f);
        _cat = new Cat(Rng, coat, Range(255, 290) * U, curled ? CatPose.Curl : CatPose.Doze)
        {
            Pitch = 0.68f, Yaw = Range(-0.35f, 0.45f), EyesOpen = 0, Attention = 0, Haste = 1.1f,
            BreathRate = 0.27f, BreathDepth = 0.045f, TailSpeed = 0.8f, TailEnergy = 0.04f,
        };
        _cat.Rig.HeadScale = 1.2f;
        _cat.Rig.Mirrored = Chance(0.5f);
        _cat.Position = RandomPoint(330 * U) + new Vector2(0, 60 * U);
        _drift = MathUtil.Polar(Angle(), Range(3, 6) * U);
        _age = 0;
        _change = Range(8, 11);
        _nextTwitch = Range(2, 4);
        _nextDream = 1.5f;
        for (int i = 0; i < 40; i++)
        {
            _cat.Step(0.1f);
        }
    }

    protected override void Step(float dt)
    {
        _age += dt;
        if (_age > Nap + Quiet)
        {
            LieDown();
        }

        if (_change > 0 && _age > _change)
        {
            // Uncurls onto its paws, or tucks itself in again.
            _change = 0;
            _cat.Target = _cat.Target.Overlap > 0.95f ? CatPose.Doze : CatPose.Curl;
        }

        _nextTwitch -= dt;
        if (_nextTwitch < 0)
        {
            _nextTwitch = Range(3, 6);
        }

        float twitch = MathUtil.Envelope(_nextTwitch, 1.1f, 0.3f, 0.3f);
        _cat.TailEnergy = 0.04f + 0.42f * twitch;
        _cat.TailSpeed = 0.8f + 5 * twitch;
        _cat.Position += _drift * dt;
        _cat.Step(dt);

        _nextDream -= dt;
        if (_nextDream < 0 && _age < Nap - 3)
        {
            _nextDream = Range(0.5f, 1.3f);
            _cat.Solve();
            _dreams[_next++ % MaxDreams] = new Dream(
                _cat.Rig.ToScreen(_cat.Rig.OnHead(new(0.02f, 0.2f, 0))) + MathUtil.Polar(Angle(), 14 * U), Range(1.2f, 2.6f), Range(4, 6.5f), Angle(), Time);
        }
    }

    public override void Draw(Scene scene)
    {
        float alpha = MathUtil.Envelope(_age, Nap, 2.6f, 2.6f);
        _cat.Solve();
        _cat.Rig.Draw(scene, U, _cat.Coat, _cat.Face, 0.95f * alpha, 0.8f);
        foreach (Dream d in _dreams)
        {
            float age = Time - d.Born;
            if (d.Life <= 0 || age >= d.Life)
            {
                continue;
            }

            float a = MathUtil.Envelope(age, d.Life, 0.9f, 2.5f);
            Vector2 p = d.From + new Vector2(22 * MathF.Sin(age * 0.9f + d.Phase) + 5 * age, -30 * age - 1.6f * age * age) * U;
            Rgb color = Rgb.Lerp(_cat.Coat.Light, new(190, 200, 255), age / d.Life);
            scene.Glow(p, d.Size * 6.5f * U, color, 0.26f * a);
            scene.Disc(p, d.Size * U, color, 0.60f * a);
        }
    }

    private readonly record struct Dream(Vector2 From, float Size, float Life, float Phase, float Born);
}
