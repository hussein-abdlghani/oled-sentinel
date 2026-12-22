using OledSentinel.Core.Animation.Feline;

namespace OledSentinel.Core.Animation.Effects;

/// <summary>A cat of fine spectral wire moves through its stretches while turning slowly in space.</summary>
public sealed class FelineBallet : Effect
{
    private const int Around = 10;
    private const int HeadSteps = 16;

    /// <summary>The order gives every change believable weight transfer.</summary>
    private static readonly CatPose[] Programme =
        [CatPose.Stand, CatPose.Bow, CatPose.Reach, CatPose.Arch, CatPose.Stand, CatPose.Sit, CatPose.Lie, CatPose.Curl, CatPose.Lie, CatPose.Sit];

    private Cat _cat = null!;
    private Wander _path = null!;
    private int _figure;
    private float _hold;
    private float _hue;
    private float _spin;

    protected override void Reset()
    {
        _figure = Rng.Next(Programme.Length);
        _cat = new Cat(Rng, Coat.Moon, Range(255, 285) * U, Programme[_figure])
        {
            Pitch = 0.22f, Haste = 1.7f, TailEnergy = 0.35f, TailSpeed = 1.1f, Attention = 0.5f,
        };
        _path = new Wander(Rng, Area, 330 * U, 1.5f);
        _hold = Range(2, 4);
        _hue = Range(0, 1);
        _spin = Chance(0.5f) ? 1 : -1;
        _cat.Rig.Mirrored = Chance(0.5f);
    }

    protected override void Step(float dt)
    {
        _hold -= dt;
        if (_hold <= 0)
        {
            _figure = (_figure + 1) % Programme.Length;
            _hold = Range(3.6f, 5.2f);
        }

        _cat.Target = Programme[_figure];
        // Swings between three-quarter views; profiles show a pose best, so it lingers there.
        float swing = MathF.Sin(Time * 0.21f * _spin + _hue * 6);
        _cat.Yaw = 0.25f + 0.65f * swing;
        // The lower the cat, the higher the viewpoint.
        float low = Math.Clamp((0.45f - _cat.Pose.Head.Y) / 0.3f, 0, 1);
        _cat.Pitch = 0.22f + 0.10f * MathF.Sin(Time * 0.17f) + 0.38f * MathUtil.Smooth(low);
        _cat.Position = _path.At(Time) + new Vector2(0, 0.42f * _cat.Size);
        _cat.EyesOpen = _figure is 3 or 7 ? 0 : 0.8f;
        _cat.Step(dt);
    }

    public override void Draw(Scene scene)
    {
        float alpha = Math.Min(1, Time / 2);
        _cat.Solve();
        CatRig rig = _cat.Rig;
        ReadOnlySpan<Vector3> spine = rig.Spine;
        float plump = 1 + _cat.Pose.Plump;
        Span<Vector2> ring = stackalloc Vector2[Around + 1];
        Span<Vector2> previous = stackalloc Vector2[Around + 1];
        Span<float> near = stackalloc float[Around + 1];
        for (int s = 0; s < spine.Length; s++)
        {
            Vector3 tangent = Vector3.Normalize(spine[Math.Min(s + 1, spine.Length - 1)] - spine[Math.Max(s - 1, 0)]);
            Vector3 side = Vector3.Normalize(new(-tangent.Z, 0, tangent.X + 1e-4f));
            Vector3 up = Vector3.Cross(side, tangent);
            float r = CatRig.SpineRadius(s) * plump * 0.94f;
            for (int k = 0; k <= Around; k++)
            {
                (float sin, float cos) = MathF.SinCos(k * MathF.Tau / Around);
                Vector3 n = up * cos + side * sin;
                ring[k] = rig.ToScreen(spine[s] + n * r);
                near[k] = 0.5f + 0.5f * rig.Facing(n);
            }

            for (int k = 1; k <= Around; k++)
            {
                Rgb color = Hue(s * 0.045f + k * 0.03f);
                float depth = near[k] * near[k];
                scene.Line(ring[k - 1], ring[k], (0.8f + 0.5f * near[k]) * U, color, (0.03f + 0.26f * depth) * alpha);
                if (s > 0 && k % 2 == 0)
                {
                    scene.Line(previous[k], ring[k], (0.8f + 0.5f * near[k]) * U, color, (0.03f + 0.20f * depth) * alpha);
                }
            }

            ring.CopyTo(previous);
        }

        DrawHead(scene, rig, alpha);
        DrawBones(scene, rig, alpha);

        // The outline keeps every intermediate shape recognisable as a cat.
        Coat light = new(Hue(0.08f), Hue(0.42f), Hue(0.25f), Rgb.Lerp(Hue(0.6f), new(255, 255, 255), 0.3f));
        rig.Draw(scene, U, light, _cat.Face, 0.80f * alpha, 0);
    }

    private Rgb Hue(float offset) => Rgb.Hue(_hue + Time * 0.017f + offset);

    private void DrawHead(Scene scene, CatRig rig, float alpha)
    {
        // Three great circles through the skull.
        for (int plane = 0; plane < 3; plane++)
        {
            Vector2 last = default;
            for (int i = 0; i <= HeadSteps; i++)
            {
                (float sin, float cos) = MathF.SinCos(i * MathF.Tau / HeadSteps);
                Vector3 n = plane switch
                {
                    0 => new(cos, sin, 0),
                    1 => new(0.35f * sin, sin * 0.94f, cos),
                    _ => new(cos, 0.15f, sin),
                };
                Vector2 p = rig.ToScreen(rig.OnHead(n * CatRig.SkullRadius * 0.95f));
                float near = 0.5f + 0.5f * rig.HeadFacing(n);
                if (i > 0)
                {
                    scene.Line(last, p, 0.9f * U, Hue(0.5f + plane * 0.08f), (0.02f + 0.20f * near * near) * alpha);
                }

                last = p;
            }
        }
    }

    private void DrawBones(Scene scene, CatRig rig, float alpha)
    {
        ReadOnlySpan<Vector3> legs = rig.Legs;
        for (int leg = 0; leg < 4; leg++)
        {
            for (int j = 0; j < 4; j++)
            {
                Vector2 p = rig.ToScreen(legs[leg * 4 + j]);
                Rgb color = Hue(0.15f + 0.12f * j + 0.05f * leg);
                if (j > 0)
                {
                    scene.Line(rig.ToScreen(legs[leg * 4 + j - 1]), p, U, color, 0.32f * alpha);
                }

                float glint = MathF.Pow(0.5f + 0.5f * MathF.Sin(Time * 1.1f + leg * 1.7f + j * 2.3f), 8);
                scene.Glow(p, (5 + 9 * glint) * U, color, (0.14f + 0.36f * glint) * alpha);
            }
        }

        ReadOnlySpan<Vector3> tail = rig.TailPoints;
        for (int i = 1; i < tail.Length; i++)
        {
            scene.Line(rig.ToScreen(tail[i - 1]), rig.ToScreen(tail[i]), U, Hue(0.9f - i * 0.03f), 0.30f * alpha);
        }
    }
}
