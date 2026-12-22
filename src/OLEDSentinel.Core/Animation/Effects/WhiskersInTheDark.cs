using OledSentinel.Core.Animation.Feline;

namespace OledSentinel.Core.Animation.Effects;

/// <summary>Only a face: eyes open in the dark, follow a mote, blink slowly and are gone.</summary>
public sealed class WhiskersInTheDark : Effect
{
    private const float Life = 17;
    private const float Dark = 1.6f;

    private static readonly Coat[] Coats =
    [
        new(new(150, 226, 240), new(48, 110, 150), new(80, 160, 190), new(120, 232, 220)),
        new(new(198, 176, 255), new(88, 70, 170), new(130, 110, 220), new(236, 190, 120)),
        new(new(255, 196, 124), new(170, 88, 44), new(220, 130, 60), new(170, 224, 130)),
    ];

    private readonly CatRig _rig = new(0.011f);
    private CatFace _face;
    private Coat _coat;
    private Vector2 _center;
    private Vector2 _drift;
    private Vector2 _gaze;
    private float _age;
    private float _turn;
    private float _tilt;
    private float _blinkAt;
    private float _moteSide;
    private int _coatIndex;

    /// <summary>How far the eyes are open, for tests.</summary>
    internal float Eyes => _face.Eyes;

    protected override void Reset()
    {
        _coatIndex = Rng.Next(Coats.Length);
        Emerge();
    }

    private void Emerge()
    {
        Vector2 previous = _center;
        float margin = 210 * U;
        _center = RandomPoint(margin);
        for (int i = 0; i < 6 && Vector2.Distance(previous, _center) < 420 * U; i++)
        {
            _center = RandomPoint(margin);
        }

        _coat = Coats[_coatIndex++ % Coats.Length];
        _drift = MathUtil.Polar(Angle(), Range(5, 9) * U);
        _rig.Size = Range(600, 720) * U;
        _rig.HeadScale = 1;
        _turn = Range(-0.45f, 0.45f);
        _tilt = (Chance(0.5f) ? 1 : -1) * Range(0.18f, 0.34f);
        _blinkAt = Range(5.4f, 6.6f);
        _moteSide = Chance(0.5f) ? 1 : -1;
        _age = 0;
        _face = default;
        _gaze = default;
    }

    private Vector2 Mote()
    {
        // Drifts across in front of the face, from one side to the other.
        float t = _age / Life;
        return _center + new Vector2(_moteSide * (1.9f - 3.8f * t) * 125, -70 * MathF.Sin(MathF.PI * t * 1.6f) + 26 * MathF.Sin(_age * 1.3f)) * U;
    }

    protected override void Step(float dt)
    {
        _age += dt;
        if (_age > Life + Dark)
        {
            Emerge();
        }

        _center += _drift * dt;
        Vector2 to = (Mote() - _center) / Math.Max(170 * U, 1e-6f);
        _gaze += (Vector2.Clamp(new(to.X, -to.Y), -Vector2.One, Vector2.One) - _gaze) * (1 - MathF.Exp(-5 * dt));

        // Opens slowly, two unhurried blinks, then closes for good.
        float open = MathUtil.Smooth((_age - 1.0f) / 1.8f) * MathUtil.Smooth((Life - 1.2f - _age) / 1.5f);
        open *= 1 - MathUtil.Envelope(_age - _blinkAt, 1.7f, 0.75f, 0.8f);
        open *= 1 - MathUtil.Envelope(_age - _blinkAt - 3.6f, 0.34f, 0.15f, 0.17f);
        _face.Eyes = open;
        // From the front, the cat's right is the viewer's left.
        _face.Gaze = new(-_gaze.X, _gaze.Y);
        float listen = MathUtil.Envelope(_age - 3.6f, 1.6f, 0.35f, 0.5f), other = MathUtil.Envelope(_age - 9.4f, 1.1f, 0.25f, 0.4f);
        _face.Ears = new(0.75f * listen, 0.65f * other);
        _face.Whiskers = 0.5f * MathF.Sin(_age * 0.9f) + 0.5f * MathUtil.Envelope(_age - 4.6f, 0.9f, 0.2f, 0.3f) * MathF.Sin(_age * 22);
    }

    public override void Draw(Scene scene)
    {
        float alpha = MathUtil.Envelope(_age, Life, 2, 1.6f);
        if (alpha <= 0)
        {
            return;
        }

        float tilt = _tilt * MathUtil.Smooth((_age - 6.8f) / 1.8f) * MathUtil.Smooth((Life - _age) / 3);
        float sniff = 0.05f * MathUtil.Envelope(_age - 4.6f, 0.9f, 0.2f, 0.3f) * MathF.Sin(_age * 15);
        _rig.Position = _center;
        _rig.Roll = tilt;
        _rig.SolveFace(new(_turn - 0.22f * _gaze.X, 0.05f + 0.14f * _gaze.Y + sniff, 0), _face, MathF.PI / 2, 0);
        _rig.Outline.Trace();

        // The ears are edged with light; the rest of the head is only hinted at.
        int start = 0;
        float flick = 0.94f + 0.06f * MathF.Sin(Time * 0.7f);
        foreach (int end in _rig.Outline.CurveEnds)
        {
            for (int i = start + 1; i < end; i++)
            {
                (Vector2 a, Vector2 b) = (_rig.Outline.Points[i - 1], _rig.Outline.Points[i]);
                float height = (a.Y + b.Y) / 2;
                float edge = 0.10f + 0.90f * MathUtil.Smooth((height - 0.05f) / 0.12f);
                Rgb color = Rgb.Lerp(_coat.Shade, _coat.Light, edge);
                (Vector2 p, Vector2 q) = (_rig.ToScreen(a), _rig.ToScreen(b));
                scene.Line(p, q, 7 * U, color, 0.06f * edge * alpha);
                scene.Line(p, q, 1.8f * U, color, 0.72f * edge * alpha * flick);
            }

            start = end;
        }

        _rig.DrawFace(scene, 1.25f * U, _coat, _face, alpha);
        Vector2 mote = Mote();
        float seen = MathUtil.Envelope(_age - 1.6f, Life - 3.4f, 1.5f, 1.5f);
        scene.Glow(mote, 15 * U, _coat.Eye, 0.42f * seen);
        scene.Disc(mote, 1.7f * U, _coat.Light, 0.75f * seen);
    }
}
