namespace OledSentinel.Core.Animation.Feline;

/// <summary>Colours of one cat.</summary>
internal readonly record struct Coat(Rgb Light, Rgb Shade, Rgb Marking, Rgb Eye)
{
    public static readonly Coat Caramel = new(new(255, 184, 104), new(196, 92, 44), new(232, 122, 48), new(150, 220, 140));
    public static readonly Coat Lavender = new(new(206, 186, 255), new(104, 92, 190), new(150, 128, 232), new(255, 200, 120));
    public static readonly Coat Jade = new(new(160, 236, 204), new(44, 126, 122), new(92, 196, 164), new(255, 206, 128));
    public static readonly Coat Moon = new(new(172, 216, 250), new(62, 98, 168), new(110, 158, 224), new(255, 196, 130));
    public static readonly Coat Rose = new(new(255, 188, 190), new(168, 84, 124), new(226, 128, 150), new(160, 226, 210));
}

/// <summary>The parts of a cat that move on their own, whatever the body does.</summary>
internal struct CatFace
{
    /// <summary>0 closed, 1 open.</summary>
    public float Eyes;

    /// <summary>Where the pupils point: X to the cat's right, Y up; each in [-1, 1].</summary>
    public Vector2 Gaze;

    /// <summary>Rotation of the right and left ear; positive turns outwards and back.</summary>
    public Vector2 Ears;

    /// <summary>Small upward movement of the whisker tips.</summary>
    public float Whiskers;
}

/// <summary>
/// A small three-dimensional cat. <see cref="Solve"/> turns a posture and a viewing direction into a
/// silhouette; the draw methods add light to it. Because the body is spatial, turning round, curling up
/// and looking at the viewer all come from the same anatomy.
/// </summary>
/// <param name="detail">Sampling distance of the outline in body units.</param>
internal sealed class CatRig(float detail = 0.021f)
{
    public const int SpineCount = 11;
    public const int TailCount = 13;
    public const float SkullRadius = 0.135f;

    /// <summary>At least 0.71 sampling distances, or the outline could lose the tip.</summary>
    private const float EarTip = 0.015f;

    private const float TailLink = 0.062f;
    private const int EyeSteps = 9;

    private readonly Silhouette _body = new(0.032f, detail);
    private readonly Silhouette _behind = new(0.032f, detail);
    private readonly Silhouette _front = new(0.03f, detail);
    private readonly Silhouette _rest = new(0.02f, detail);
    private readonly Vector3[] _spine = new Vector3[SpineCount];
    private readonly Vector3[] _tail = new Vector3[TailCount];
    private readonly Vector3[] _legs = new Vector3[16];

    private Matrix4x4 _head;
    private Vector2 _yaw = new(1, 0);
    private Vector2 _pitch = new(1, 0);
    private float _overlap;
    private float _breath;

    /// <summary>Screen position of the point on the ground below the body.</summary>
    public Vector2 Position { get; set; }

    /// <summary>Pixels per body unit.</summary>
    public float Size { get; set; } = 1;

    /// <summary>Relative size of the head; kittens have large ones.</summary>
    public float HeadScale { get; set; } = 1.06f;

    /// <summary>Flips the picture, for effects that never turn the cat round.</summary>
    public bool Mirrored { get; set; }

    /// <summary>Puts all four legs into <see cref="Outline"/> instead of drawing the far pair separately.</summary>
    public bool Merged { get; set; }

    /// <summary>Rotation of the whole picture, used on sloping paths and in the air.</summary>
    public float Roll { get; set; }

    public ReadOnlySpan<Vector3> Spine => _spine;

    public ReadOnlySpan<Vector3> TailPoints => _tail;

    /// <summary>Four joints per leg, hip or shoulder first: hind right, hind left, front right, front left.</summary>
    public ReadOnlySpan<Vector3> Legs => _legs;

    /// <summary>The closed outline of head, body, tail and the legs on the near side.</summary>
    public Silhouette Outline => _body;

    public static float SpineRadius(int i)
    {
        float t = i / (SpineCount - 1f);
        // Rump, tucked waist, rib cage.
        return 0.128f - 0.022f * MathF.Sin(MathF.PI * Math.Clamp(t * 1.9f, 0, 1)) + 0.016f * MathUtil.Smooth((t - 0.45f) / 0.35f);
    }

    /// <param name="yaw">0 faces right, π/2 the viewer, π left.</param>
    /// <param name="pitch">Elevation of the viewpoint.</param>
    /// <param name="wave">Phase of the wave that runs along the tail.</param>
    public void Solve(in CatPose pose, in CatFace face, float yaw, float pitch, float wave, float waveSize, float breath)
    {
        _yaw = MathUtil.Polar(yaw);
        _pitch = MathUtil.Polar(pitch);
        _overlap = pose.Overlap;
        _breath = breath * (1 + pose.Plump);
        SolveSpine(pose);
        SolveHead(pose);
        SolveTail(pose, wave, waveSize);
        Vector3 hipSide = Side(pose.Loin - pose.Pelvis);
        Vector3 shoulderSide = Side(pose.Chest - pose.Loin);
        SolveHind(0, pose.Pelvis + new Vector3(0, -0.01f, 0) + hipSide * 0.07f, pose.HindRight, pose.Seated, Forward(pose.Loin - pose.Pelvis));
        SolveHind(4, pose.Pelvis + new Vector3(0, -0.01f, 0) - hipSide * 0.07f, pose.HindLeft, pose.Seated, Forward(pose.Loin - pose.Pelvis));
        SolveFront(8, pose.Chest + new Vector3(0, -0.02f, 0) + shoulderSide * 0.07f, pose.FrontRight);
        SolveFront(12, pose.Chest + new Vector3(0, -0.02f, 0) - shoulderSide * 0.07f, pose.FrontLeft);
        BuildShapes(face);
    }

    /// <summary>Solves only a head whose centre is at <see cref="Position"/>.</summary>
    public void SolveFace(Vector3 turn, in CatFace face, float yaw, float pitch)
    {
        _yaw = MathUtil.Polar(yaw);
        _pitch = MathUtil.Polar(pitch);
        SolveHead(new CatPose { HeadTurn = turn });
        _body.Clear();
        Head(_body, face);
    }

    /// <summary>Projects a point in body space to flat body units, with Y still pointing up.</summary>
    public Vector2 Flatten(Vector3 p) => Flatten(p, out _);

    /// <summary>Screen position of a point in body space.</summary>
    public Vector2 ToScreen(Vector3 p) => ToScreen(Flatten(p));

    public Vector2 ToScreen(Vector2 flat)
    {
        (float s, float c) = MathF.SinCos(Roll);
        Vector2 v = new Vector2(Mirrored ? -flat.X : flat.X, -flat.Y) * Size;
        return Position + new Vector2(v.X * c - v.Y * s, v.X * s + v.Y * c);
    }

    /// <summary>Distance from a screen point to the outline in body units; negative inside the cat.</summary>
    public float Distance(Vector2 screen) => _body.Distance(FromScreen(screen));

    /// <summary>A point given in head space (X forward, Y up, Z right; origin at the centre of the skull).</summary>
    public Vector3 OnHead(Vector3 p) => Vector3.Transform(p, _head);

    /// <summary>1 when a direction in head space points at the viewer, -1 when it points away.</summary>
    public float HeadFacing(Vector3 direction) => Facing(Vector3.TransformNormal(direction, _head));

    public float Facing(Vector3 bodyDirection)
    {
        Flatten(bodyDirection, out float depth);
        return depth / Math.Max(bodyDirection.Length(), 1e-6f);
    }

    /// <summary>The whole cat as a moonlit outline with markings and a face.</summary>
    /// <param name="hiddenBy">A cat standing in front of this one, if any.</param>
    public void Draw(Scene scene, float u, in Coat coat, in CatFace face, float alpha, float stripes = 1, CatRig? hiddenBy = null)
    {
        if (alpha <= 0.004f)
        {
            return;
        }

        _body.Trace();
        _behind.Trace();
        // Seen from the front, neither side is the far one.
        Stroke(scene, _behind, u, coat, float.Lerp(1, 0.45f, MathF.Abs(_yaw.X)) * alpha, _body, 1, hiddenBy);
        Stroke(scene, _body, u, coat, alpha, null, 0, hiddenBy);
        if (_overlap > 0.02f)
        {
            _front.Trace();
            Stroke(scene, _front, u, coat, 0.75f * alpha * _overlap, _rest, -1, hiddenBy);
        }

        DrawMarkings(scene, u, coat, alpha * stripes, hiddenBy);
        DrawLimbs(scene, u, coat, alpha, hiddenBy);
        DrawFace(scene, u, coat, face, alpha, hiddenBy);
    }

    /// <summary>Eyes, nose, mouth and whiskers.</summary>
    public void DrawFace(Scene scene, float u, in Coat coat, in CatFace face, float alpha, CatRig? hiddenBy = null)
    {
        alpha *= Visible(hiddenBy, ToScreen(OnHead(default)));
        if (alpha <= 0.004f)
        {
            return;
        }

        DrawEye(scene, u, coat, face, 1, alpha);
        DrawEye(scene, u, coat, face, -1, alpha);
        DrawInnerEar(scene, u, coat, 1, face.Ears.X, alpha);
        DrawInnerEar(scene, u, coat, -1, face.Ears.Y, alpha);
        Vector3 nose = new(0.176f, -0.022f, 0);
        float front = MathUtil.Smooth((HeadFacing(new(1, 0.1f, 0)) + 0.25f) / 0.4f);
        Rgb pink = Rgb.Lerp(coat.Light, new(255, 140, 150), 0.6f);
        Vector2 At(float x, float y, float z) => ToScreen(OnHead(nose + new Vector3(x, y, z)));
        float w = 0.9f * u;
        scene.Line(At(0, 0.009f, -0.017f), At(0, 0.009f, 0.017f), 1.5f * u, pink, 0.75f * alpha * front);
        scene.Line(At(0, 0.009f, -0.017f), At(0, -0.010f, 0), 1.5f * u, pink, 0.75f * alpha * front);
        scene.Line(At(0, 0.009f, 0.017f), At(0, -0.010f, 0), 1.5f * u, pink, 0.75f * alpha * front);
        scene.Line(At(0, -0.010f, 0), At(-0.004f, -0.026f, 0), w, coat.Light, 0.5f * alpha * front);
        for (int side = -1; side <= 1; side += 2)
        {
            float seen = MathUtil.Smooth((HeadFacing(new(0.75f, 0, side * 0.66f)) + 0.1f) / 0.4f);
            Vector2 last = At(-0.004f, -0.026f, 0);
            for (int i = 1; i <= 4; i++)
            {
                float t = i / 4f;
                Vector2 next = At(-0.004f - 0.030f * t * t, -0.026f - 0.014f * MathF.Sin(MathF.PI * t * 0.85f), side * 0.046f * t);
                scene.Line(last, next, w, coat.Light, 0.5f * alpha * front * seen);
                last = next;
            }

            DrawWhiskers(scene, u, coat, face, side, alpha * seen);
        }
    }

    private void DrawInnerEar(Scene scene, float u, in Coat coat, int side, float turn, float alpha)
    {
        (Vector3 low, Vector3 high) = Ear(side, turn);
        float seen = MathUtil.Smooth((HeadFacing(new(1 - turn, 0, side * (0.45f + turn))) - 0.15f) / 0.5f);
        Vector3 tip = Vector3.Lerp(low, high, 0.72f);
        Vector2 top = ToScreen(OnHead(tip));
        for (int k = -1; k <= 1; k += 2)
        {
            Vector3 foot = Vector3.Lerp(low, high, 0.16f) + new Vector3(0.02f, 0, k * 0.024f);
            scene.Line(ToScreen(OnHead(foot)), top, u, coat.Marking, 0.34f * alpha * seen);
        }
    }

    public void DrawWhiskers(Scene scene, float u, in Coat coat, in CatFace face, int side, float alpha, float length = 1)
    {
        for (int k = 0; k < 3; k++)
        {
            Vector3 root = new(0.128f, -0.040f - 0.011f * k, side * 0.044f);
            Vector3 tip = root + length * new Vector3(0.05f - 0.075f * k, 0.040f - 0.052f * k + 0.03f * face.Whiskers, side * 0.185f);
            Vector2 last = ToScreen(OnHead(root));
            for (int i = 1; i <= 5; i++)
            {
                float t = i / 5f;
                Vector3 p = Vector3.Lerp(root, tip, t) + new Vector3(0, 0.022f * MathF.Sin(MathF.PI * t) * length, 0);
                Vector2 next = ToScreen(OnHead(p));
                scene.Line(last, next, 0.8f * u, coat.Light, 0.42f * alpha * (1 - 0.75f * t));
                last = next;
            }
        }
    }

    /// <summary>An almond-shaped eye on the surface of the skull; closed, its lids meet in one soft curve.</summary>
    public void DrawEye(Scene scene, float u, in Coat coat, in CatFace face, int side, float alpha, float scale = 1)
    {
        Vector3 out3 = Vector3.Normalize(new(0.80f, 0.13f, side * 0.56f));
        float seen = MathUtil.Smooth((HeadFacing(out3) - 0.02f) / 0.35f);
        if (seen <= 0)
        {
            return;
        }

        alpha *= seen;
        Vector3 right = Vector3.Normalize(Vector3.Cross(out3, Vector3.UnitY)) * side;
        Vector3 up = Vector3.Normalize(Vector3.Cross(right * side, out3));
        float open = Math.Clamp(face.Eyes, 0, 1);
        // Outer corners sit a little higher than the inner ones, but not while closing: that would look cross.
        float slant = 0.20f * open * open;
        Vector3 upright = up;
        (right, up) = (right + up * slant, up - right * slant);
        Vector3 center = out3 * SkullRadius * 0.98f;
        const float W = 0.040f, H = 0.031f;
        Vector2 Lid(float t, float height) =>
            ToScreen(OnHead(center + scale * (right * (W * (2 * t - 1)) + up * height * MathF.Pow(Math.Max(0, MathF.Sin(MathF.PI * t)), 0.8f))));

        float lower = -H * 0.75f, upper = float.Lerp(lower, H, open);
        Vector2 lastUpper = Lid(0, 0), lastLower = lastUpper;
        for (int i = 1; i <= EyeSteps; i++)
        {
            float t = (float)i / EyeSteps;
            Vector2 a = Lid(t, upper), b = Lid(t, lower);
            scene.Line(lastUpper, a, 1.5f * u, coat.Light, 0.80f * alpha);
            scene.Line(lastLower, b, 1.1f * u, coat.Light, 0.55f * alpha * open);
            (lastUpper, lastLower) = (a, b);
        }

        if (open > 0.15f)
        {
            float shown = MathUtil.Smooth((open - 0.15f) / 0.5f) * alpha;
            Vector3 middle = center + scale * (up * (0.004f + 0.008f * face.Gaze.Y) + right * side * 0.012f * face.Gaze.X);
            Vector2 iris = ToScreen(OnHead(middle));
            float r = scale * Size;
            scene.Glow(iris, 0.060f * r, coat.Eye, 0.40f * shown);
            scene.Disc(iris, 0.021f * r * MathF.Sqrt(open), coat.Eye, 0.50f * shown);
            // A slit pupil, pointed at both ends. Drawn as a chain: stacked strokes would harden each other's soft edges.
            const int Links = 9;
            Vector3 half = upright * (scale * 0.021f * open);
            for (int k = 0; k < Links; k++)
            {
                float from = 2f * k / Links - 1, to = 2f * (k + 1) / Links - 1, at = (from + to) / 2;
                float width = 0.0145f * r * (1 - at * at);
                scene.Line(ToScreen(OnHead(middle + half * from)), ToScreen(OnHead(middle + half * (to + 0.06f))), width, default, shown);
            }
        }
    }

    /// <summary>Strokes a silhouette with light from above; <paramref name="sign"/> selects the part outside (1) or inside (-1) the mask.</summary>
    private void Stroke(Scene scene, Silhouette shape, float u, in Coat coat, float alpha, Silhouette? mask, int sign, CatRig? hiddenBy)
    {
        int start = 0;
        foreach (int end in shape.CurveEnds)
        {
            for (int i = start + 1; i < end; i++)
            {
                (Vector2 a, Vector2 b) = (shape.Points[i - 1], shape.Points[i]);
                Vector2 along = b - a;
                float light = Light(new Vector2(-along.Y, along.X) / Math.Max(along.Length(), 1e-6f));
                float shown = alpha * light;
                if (mask is not null)
                {
                    shown *= MathUtil.Smooth((mask.Distance((a + b) / 2) * sign - 0.004f) / 0.03f);
                }

                (Vector2 p, Vector2 q) = (ToScreen(a), ToScreen(b));
                shown *= Visible(hiddenBy, (p + q) / 2);
                Rgb color = Rgb.Lerp(coat.Shade, coat.Light, light * 1.15f - 0.1f);
                scene.Line(p, q, 7 * u, color, 0.10f * shown);
                scene.Line(p, q, 2 * u, color, 0.95f * shown);
            }

            start = end;
        }
    }

    private static float Light(Vector2 normal) => 0.46f + 0.54f * MathUtil.Smooth(0.5f + 0.5f * Vector2.Dot(normal, new(-0.30f, 0.954f)));

    private static float Visible(CatRig? hiddenBy, Vector2 screen) =>
        hiddenBy is null ? 1 : MathUtil.Smooth((hiddenBy.Distance(screen) + 0.005f) / 0.03f);

    private void DrawMarkings(Scene scene, float u, in Coat coat, float alpha, CatRig? hiddenBy)
    {
        if (alpha <= 0.004f)
        {
            return;
        }

        // Tabby stripes: arcs over the back that fade down the flank.
        for (int s = 1; s < SpineCount - 1; s++)
        {
            Vector3 tangent = Vector3.Normalize(_spine[s + 1] - _spine[s - 1]);
            Vector3 side = Side(tangent);
            Vector3 up = Vector3.Normalize(Vector3.Cross(side, tangent));
            up = up.Y < 0 ? -up : up;
            float r = SpineRadius(s) * _breath;
            Vector2? last = null;
            for (int i = 0; i <= 12; i++)
            {
                float a = -1.5f + 3f * i / 12;
                Vector3 n = up * MathF.Cos(a) + side * MathF.Sin(a);
                Vector2 p = ToScreen(_spine[s] + n * r + tangent * 0.028f * MathF.Abs(a));
                float seen = MathUtil.Smooth((Facing(n) + 0.02f) / 0.3f) * (1 - 0.6f * MathF.Abs(a) / 1.5f);
                if (last is { } q)
                {
                    scene.Line(q, p, 1.5f * u, coat.Marking, 0.40f * alpha * seen * Hidden(p) * Visible(hiddenBy, p));
                }

                last = p;
            }
        }

        for (int i = 3; i < TailCount - 1; i += 2)
        {
            Vector2 along = Flatten(_tail[i + 1]) - Flatten(_tail[i - 1]);
            Vector2 across = along.Perpendicular() / Math.Max(along.Length(), 1e-4f) * TailRadius(i) * 0.8f;
            Vector2 at = Flatten(_tail[i]);
            scene.Line(ToScreen(at + across), ToScreen(at - across), 1.4f * u, coat.Marking, 0.38f * alpha * Visible(hiddenBy, ToScreen(at)));
        }

        // Three short lines on the forehead.
        for (int k = -1; k <= 1; k++)
        {
            Vector3 low = Vector3.Normalize(new(0.72f, 0.62f, k * 0.17f)) * SkullRadius;
            Vector3 high = Vector3.Normalize(new(0.30f, 0.95f, k * 0.24f)) * SkullRadius;
            float seen = MathUtil.Smooth((HeadFacing(low + high) + 0.05f) / 0.4f);
            scene.Line(ToScreen(OnHead(low)), ToScreen(OnHead(high)), 1.3f * u, coat.Marking, 0.45f * alpha * seen * Visible(hiddenBy, ToScreen(OnHead(low))));
        }

        // Markings on the body are not drawn through a head or tail in front of it.
        float Hidden(Vector2 screen) => _overlap < 0.02f ? 1 : 1 - _overlap * (1 - MathUtil.Smooth((_front.Distance(FromScreen(screen)) + 0.01f) / 0.03f));
    }

    private Vector2 FromScreen(Vector2 screen)
    {
        (float s, float c) = MathF.SinCos(-Roll);
        Vector2 v = (screen - Position) / Math.Max(Size, 1e-6f);
        v = new(v.X * c - v.Y * s, -(v.X * s + v.Y * c));
        return Mirrored ? new(-v.X, v.Y) : v;
    }

    /// <summary>Faint curves of the near shoulder and haunch, where the legs lie in front of the body.</summary>
    private void DrawLimbs(Scene scene, float u, in Coat coat, float alpha, CatRig? hiddenBy)
    {
        int near = _yaw.X >= 0 ? 0 : 4;
        float side = MathUtil.Smooth((MathF.Abs(_yaw.X) - 0.15f) / 0.5f);
        for (int limb = 0; limb < 2; limb++)
        {
            int at = near + 8 * limb;
            float r0 = limb == 0 ? 0.105f : 0.062f, r1 = limb == 0 ? 0.05f : 0.042f;
            Vector2 a = Flatten(_legs[at]), b = Flatten(_legs[at + 1]);
            Vector2 d = b - a;
            float length = d.Length();
            if (length < 0.02f)
            {
                continue;
            }

            // The rear edge of the thigh or upper arm, rounding off at the top.
            float down = MathF.Atan2(d.Y, d.X);
            float turn = _yaw.X >= 0 ? 1 : -1;
            Vector2? last = null;
            for (int i = 0; i <= 14; i++)
            {
                float t = i / 14f;
                Vector2 p;
                if (t < 0.6f)
                {
                    float angle = down + turn * (MathF.PI - (MathF.PI / 2 * t / 0.6f));
                    p = a + MathUtil.Polar(angle, r0);
                }
                else
                {
                    float k = (t - 0.6f) / 0.4f;
                    p = Vector2.Lerp(a, b, k) + MathUtil.Polar(down + turn * MathF.PI / 2, float.Lerp(r0, r1, k));
                }

                Vector2 screen = ToScreen(p);
                if (last is { } q)
                {
                    float inside = MathUtil.Smooth((-_body.Distance(p) - 0.008f) / 0.04f);
                    scene.Line(q, screen, 1.3f * u, coat.Shade, 0.55f * alpha * side * inside * MathF.Sin(MathF.PI * (0.08f + 0.86f * t)) * Visible(hiddenBy, screen));
                }

                last = screen;
            }
        }
    }

    private void SolveSpine(in CatPose pose)
    {
        // Quadratic through pelvis, loin and chest.
        Vector3 bend = 2 * pose.Loin - 0.5f * (pose.Pelvis + pose.Chest);
        for (int i = 0; i < SpineCount; i++)
        {
            float t = i / (SpineCount - 1f);
            _spine[i] = (1 - t) * (1 - t) * pose.Pelvis + 2 * t * (1 - t) * bend + t * t * pose.Chest;
        }
    }

    private void SolveHead(in CatPose pose)
    {
        Matrix4x4 m = Matrix4x4.CreateScale(HeadScale) * Matrix4x4.CreateRotationX(pose.HeadTurn.Z) * Matrix4x4.CreateRotationZ(pose.HeadTurn.Y) * Matrix4x4.CreateRotationY(-pose.HeadTurn.X);
        m.Translation = pose.Head;
        _head = m;
    }

    private void SolveTail(in CatPose pose, float wave, float waveSize)
    {
        Vector3 forward = Forward(pose.Loin - pose.Pelvis);
        Vector3 p = pose.Pelvis - forward * 0.095f + new Vector3(0, 0.055f, 0);
        float heading = MathF.Atan2(-forward.Z, -forward.X);
        float lift = pose.Tail.X;
        for (int i = 0; i < TailCount; i++)
        {
            _tail[i] = p;
            float t = i / (TailCount - 1f);
            float up = lift + pose.Tail.Y * (t - 0.62f * MathF.Sin(MathF.PI * t)) + waveSize * t * MathF.Sin(wave - 3.2f * t);
            float across = heading + pose.Tail.Z * t + 0.6f * waveSize * t * MathF.Sin(0.7f * wave - 2.4f * t + 1);
            Vector3 step = new(MathF.Cos(up) * MathF.Cos(across), MathF.Sin(up), MathF.Cos(up) * MathF.Sin(across));
            p += step * TailLink;
            // A tail hanging down comes to rest on the ground.
            p.Y = Math.Max(p.Y, Math.Min(0.03f, _tail[i].Y));
        }
    }

    private static float TailRadius(int i) => 0.036f - 0.012f * i / (TailCount - 1f);

    private void SolveHind(int at, Vector3 hip, Vector3 paw, float seated, Vector3 forward)
    {
        // The heel is the joint people mistake for a backward knee.
        float angle = float.Lerp(1.15f, 0.12f, seated);
        Vector3 fromHip = paw - hip;
        float back = Math.Clamp(-Vector3.Dot(fromHip, forward) - 0.1f, 0, 0.4f);
        angle -= back * 1.6f * (1 - seated);
        Vector3 heel = paw + (-forward * MathF.Cos(angle) + Vector3.UnitY * MathF.Sin(angle)) * 0.145f;
        _legs[at] = hip;
        _legs[at + 1] = Joint(hip, heel, 0.205f, 0.215f, forward);
        _legs[at + 2] = heel;
        _legs[at + 3] = paw;
    }

    private void SolveFront(int at, Vector3 shoulder, Vector3 paw)
    {
        Vector3 wrist = paw + new Vector3(-0.012f, 0.055f, 0);
        _legs[at] = shoulder;
        _legs[at + 1] = Joint(shoulder, wrist, 0.20f, 0.215f, -Vector3.UnitX);
        _legs[at + 2] = wrist;
        _legs[at + 3] = paw;
    }

    /// <summary>Middle joint of a two-bone limb; an unreachable target simply straightens it.</summary>
    internal static Vector3 Joint(Vector3 from, Vector3 to, float upper, float lower, Vector3 bendTowards)
    {
        Vector3 d = to - from;
        float length = Math.Max(d.Length(), 1e-4f);
        // A folded limb disappears into the body instead of sticking out at full length.
        (upper, lower) = (Math.Min(upper, length * 0.5f + 0.075f), Math.Min(lower, length * 0.5f + 0.075f));
        Vector3 unit = d / length;
        float along = Math.Clamp((length * length + upper * upper - lower * lower) / (2 * length), -upper, upper);
        if (length > upper + lower)
        {
            along = length * upper / (upper + lower);
        }

        float height = MathF.Sqrt(Math.Max(0, upper * upper - along * along)) * (length > upper + lower ? 0 : 1);
        Vector3 bend = bendTowards - unit * Vector3.Dot(bendTowards, unit);
        bend = bend.LengthSquared() < 1e-6f ? Vector3.Zero : Vector3.Normalize(bend);
        return from + unit * along + bend * height;
    }

    private void BuildShapes(in CatFace face)
    {
        _body.Clear();
        _behind.Clear();
        _front.Clear();
        _rest.Clear();
        for (int i = 1; i < SpineCount; i++)
        {
            float a = SpineRadius(i - 1) * _breath, b = SpineRadius(i) * _breath;
            Link(_body, _spine[i - 1], _spine[i], a, b, 0);
            Link(_rest, _spine[i - 1], _spine[i], a, b, 0);
        }

        Vector3 skull = OnHead(default);
        Link(_body, _spine[^1], skull, 0.112f, 0.080f * HeadScale, 1);
        Head(_body, face);
        Head(_front, face);
        for (int i = 1; i < TailCount; i++)
        {
            Link(_body, _tail[i - 1], _tail[i], TailRadius(i - 1), TailRadius(i), 5);
            Link(_front, _tail[i - 1], _tail[i], TailRadius(i - 1), TailRadius(i), 5);
        }

        // Legs on the far side get their own outline, which stays hidden behind the body.
        bool rightIsNear = _yaw.X >= 0;
        Silhouette far = Merged ? _body : _behind;
        Leg(rightIsNear ? _body : far, 0, 6, hind: true);
        Leg(rightIsNear ? far : _body, 4, 7, hind: true);
        Leg(rightIsNear ? _body : far, 8, 8, hind: false);
        Leg(rightIsNear ? far : _body, 12, 9, hind: false);
    }

    private void Head(Silhouette shape, in CatFace face)
    {
        Vector3 skull = OnHead(default);
        Link(shape, skull, OnHead(new(0.012f, 0, 0)), SkullRadius * HeadScale, SkullRadius * 0.97f * HeadScale, 2);
        Link(shape, OnHead(new(0.03f, -0.035f, 0.045f)), OnHead(new(0.03f, -0.035f, -0.045f)), 0.092f * HeadScale, 0.092f * HeadScale, 2);
        Link(shape, OnHead(new(0.085f, -0.040f, 0)), OnHead(new(0.120f, -0.046f, 0)), 0.066f * HeadScale, 0.052f * HeadScale, 2);
        for (int side = -1; side <= 1; side += 2)
        {
            (Vector3 low, Vector3 high) = Ear(side, side > 0 ? face.Ears.X : face.Ears.Y);
            Link(shape, OnHead(low), OnHead(high), 0.056f * HeadScale, EarTip, side > 0 ? 3 : 4);
        }
    }

    /// <summary>Centre of the base and the tip of an ear, in head space.</summary>
    public static (Vector3 Base, Vector3 Tip) Ear(int side, float turn)
    {
        Vector3 root = new(0.005f - 0.02f * turn, 0.090f, side * 0.074f);
        Vector3 tip = new(0.030f - 0.085f * turn, 0.228f - 0.035f * MathF.Abs(turn), side * (0.112f + 0.035f * turn));
        return (root, tip);
    }

    private void Leg(Silhouette shape, int at, int part, bool hind)
    {
        (float r0, float r1, float r2, float r3) = hind ? (0.105f, 0.058f, 0.030f, 0.036f) : (0.070f, 0.044f, 0.033f, 0.036f);
        ReadOnlySpan<float> radii = [r0, r1, r2, r3];
        Vector3 last = _legs[at];
        float lastRadius = r0;
        for (int i = 0; i < 3; i++)
        {
            // Catmull-Rom through the joints, so knees and heels bend instead of folding like wire.
            Vector3 p1 = _legs[at + i], p2 = _legs[at + i + 1];
            Vector3 m1 = i == 0 ? p2 - p1 : (p2 - _legs[at + i - 1]) * 0.42f, m2 = i == 2 ? p2 - p1 : (_legs[at + i + 2] - p1) * 0.42f;
            for (int k = 1; k <= 3; k++)
            {
                float t = k / 3f;
                Vector3 next = (2 * t * t * t - 3 * t * t + 1) * p1 + (t * t * t - 2 * t * t + t) * m1
                    + (3 * t * t - 2 * t * t * t) * p2 + (t * t * t - t * t) * m2;
                float radius = float.Lerp(radii[i], radii[i + 1], t);
                Link(shape, last, next, lastRadius, radius, part);
                (last, lastRadius) = (next, radius);
            }
        }

        Link(shape, _legs[at + 3], _legs[at + 3] + new Vector3(0.028f, -0.004f, 0), r3, 0.031f, part);
    }

    private void Link(Silhouette shape, Vector3 a, Vector3 b, float ra, float rb, int part) =>
        shape.Add(Flatten(a), Flatten(b), ra, rb, part);

    /// <summary>Rotates into view; depth grows towards the viewer.</summary>
    private Vector2 Flatten(Vector3 p, out float depth)
    {
        float x = p.X * _yaw.X - p.Z * _yaw.Y;
        float z = p.X * _yaw.Y + p.Z * _yaw.X;
        depth = p.Y * _pitch.Y + z * _pitch.X;
        return new(x, p.Y * _pitch.X - z * _pitch.Y);
    }

    private static Vector3 Forward(Vector3 d)
    {
        d.Y = 0;
        return d.LengthSquared() < 1e-5f ? Vector3.UnitX : Vector3.Normalize(d);
    }

    private static Vector3 Side(Vector3 d)
    {
        Vector3 f = Forward(d);
        return new(-f.Z, 0, f.X);
    }
}
