namespace OledSentinel.Core.Animation.Effects;

/// <summary>Jellyfish: a pulsing ribbed bell pushes the body forward while chained tentacles trail behind.</summary>
public sealed class Bioluminescence : Effect
{
    private const int Ribs = 14;
    private const int RibSegments = 7;
    private const int RimSegments = 36;
    private const int Tentacles = 9;
    private const int TentacleNodes = 16;
    private const int Arms = 4;
    private const int ArmNodes = 11;

    private static readonly (Rgb Bell, Rgb Tail)[] Palettes =
    [
        (new(70, 220, 255), new(90, 110, 255)),
        (new(170, 120, 255), new(90, 170, 255)),
        (new(90, 255, 225), new(60, 140, 255)),
        (new(225, 120, 255), new(120, 100, 255)),
    ];

    private Jelly[] _jellies = [];
    private Mote[] _motes = [];

    protected override void Reset()
    {
        int offset = Rng.Next(Palettes.Length);
        _jellies = new Jelly[Count(4)];
        for (int i = 0; i < _jellies.Length; i++)
        {
            float x = (i + Range(0.25f, 0.75f)) / _jellies.Length * Area.Width;
            Jelly j = new()
            {
                Position = new(x, Range(0.25f, 0.75f) * Area.Height),
                Heading = -MathF.PI / 2 + Range(-0.7f, 0.7f),
                Radius = Range(48, 88) * U,
                Phase = Angle(),
                Rate = Range(1.5f, 2.2f),
                Roll = Angle(),
                Seed = Range(0, 100),
                Palette = Palettes[(i + offset) % Palettes.Length],
            };
            j.Tails = [.. Enumerable.Range(0, Tentacles).Select(k => new Chain(TentacleNodes, j.Radius * Range(0.17f, 0.27f), k * 1.7f))];
            j.ArmChains = [.. Enumerable.Range(0, Arms).Select(k => new Chain(ArmNodes, j.Radius * Range(0.13f, 0.18f), k * 2.3f))];
            foreach (Chain c in j.Tails.Concat(j.ArmChains))
            {
                c.LayOut(j.Position, -MathUtil.Polar(j.Heading));
            }

            _jellies[i] = j;
        }

        _motes = [.. Enumerable.Range(0, Count(34)).Select(_ => new Mote(RandomPoint(0), Range(4, 12), Angle(), Range(0.5f, 1)))];
    }

    protected override void Step(float dt)
    {
        foreach (Jelly j in _jellies)
        {
            Swim(j, dt);
        }

        for (int i = 0; i < _motes.Length; i++)
        {
            Mote m = _motes[i];
            Vector2 drift = new(MathF.Sin(Time * 0.23f + m.Phase) * 0.8f, 0.5f + 0.4f * MathF.Sin(Time * 0.31f + m.Phase * 2));
            Vector2 p = m.Position + drift * (m.Speed * U * dt);
            if (p.Y > Area.Height + 5 * U)
            {
                p = new(Range(0, Area.Width), -5 * U);
            }

            _motes[i] = m with { Position = p };
        }
    }

    private void Swim(Jelly j, float dt)
    {
        j.Phase += dt * j.Rate;
        j.Roll += dt * 0.16f;
        // The bell snaps shut quickly and relaxes slowly; thrust comes from the closing stroke.
        float previous = j.Squeeze;
        j.Squeeze = 0.5f + 0.5f * MathF.Sin(j.Phase + 0.7f * MathF.Sin(j.Phase));
        float thrust = Math.Max(0, j.Squeeze - previous) / Math.Max(dt, 1e-4f);

        Vector2 inward = Center - j.Position;
        float edge = Math.Max(Math.Abs(inward.X) / (Area.Width * 0.5f), Math.Abs(inward.Y) / (Area.Height * 0.5f));
        float turn = 0.16f * MathF.Sin(Time * 0.19f + j.Seed) + 0.10f * MathF.Sin(Time * 0.43f + j.Seed * 2);
        if (edge > 0.68f)
        {
            turn += MathUtil.AngleDelta(j.Heading, MathF.Atan2(inward.Y, inward.X)) * 0.5f * Math.Min(1, (edge - 0.68f) * 4);
        }

        j.Heading += turn * dt;
        Vector2 forward = MathUtil.Polar(j.Heading);
        j.Velocity += forward * (thrust * 46 * U * dt);
        j.Velocity *= MathF.Exp(-0.75f * dt);
        j.Position += (j.Velocity + forward * (6 * U)) * dt;

        Shape shape = Shape.Of(j);
        for (int k = 0; k < Tentacles; k++)
        {
            j.Tails[k].Step(shape.Rim(k * MathF.Tau / Tentacles + j.Roll, 0.93f), -forward, Time, 13 * U, dt);
        }

        for (int k = 0; k < Arms; k++)
        {
            j.ArmChains[k].Step(shape.Rim(k * MathF.Tau / Arms + j.Roll, 0.24f), -forward, Time * 0.8f, 8 * U, dt);
        }
    }

    public override void Draw(Scene scene)
    {
        foreach (Mote m in _motes)
        {
            float a = 0.10f + 0.28f * MathUtil.Smooth(0.5f + 0.5f * MathF.Sin(Time * 0.7f + m.Phase * 3));
            scene.Disc(m.Position, 1.1f * U * m.Size, new(90, 190, 230), a);
        }

        foreach (Jelly j in _jellies)
        {
            DrawJelly(scene, j);
        }
    }

    private void DrawJelly(Scene scene, Jelly j)
    {
        Shape s = Shape.Of(j);
        (Rgb bell, Rgb tail) = j.Palette;
        float energy = 0.72f + 0.28f * j.Squeeze;

        for (int k = 0; k < Tentacles; k++)
        {
            DrawChain(scene, j.Tails[k], tail, bell, 1.5f * U, 0.55f * energy, j.Phase - k);
        }

        for (int k = 0; k < Arms; k++)
        {
            DrawChain(scene, j.ArmChains[k], Rgb.Lerp(bell, tail, 0.3f), new(235, 225, 255), 2.8f * U, 0.44f * energy, j.Phase * 0.7f - k);
        }

        // Translucency: broad, faint light inside the dome, plus a brighter heart.
        scene.Glow(s.Point(0.55f, 0, 0), j.Radius * 0.95f, tail, 0.20f * energy);
        scene.Glow(s.Point(0.45f, 0, 0), j.Radius * 0.42f, bell, 0.38f * energy);

        for (int k = 0; k < Ribs; k++)
        {
            float around = k * MathF.Tau / Ribs + j.Roll;
            float front = 0.5f + 0.5f * MathF.Sin(around);
            Vector2 last = s.Dome(0.04f, around);
            for (int i = 1; i <= RibSegments; i++)
            {
                float t = 0.04f + 0.96f * i / RibSegments;
                Vector2 next = s.Dome(t, around);
                scene.Line(last, next, 1.2f * U, Rgb.Lerp(tail, bell, t), (0.10f + 0.32f * front) * (0.35f + 0.65f * t) * energy);
                last = next;
            }

            scene.Disc(last, 1.7f * U, Rgb.Lerp(bell, new(255, 255, 255), 0.4f), (0.25f + 0.45f * front) * energy);
        }

        // Silhouette of the dome, then its scalloped rim.
        for (int side = -1; side <= 1; side += 2)
        {
            Vector2 last = s.Outline(0, side);
            for (int i = 1; i <= 12; i++)
            {
                Vector2 next = s.Outline(i / 12f, side);
                scene.Line(last, next, 1.9f * U, bell, 0.62f * energy);
                last = next;
            }
        }

        Vector2 from = s.Scallop(0, Ribs);
        for (int i = 1; i <= RimSegments; i++)
        {
            float around = i * MathF.Tau / RimSegments;
            Vector2 to = s.Scallop(around, Ribs);
            scene.Line(from, to, 1.8f * U, bell, (0.38f + 0.34f * MathF.Sin(around)) * energy);
            from = to;
        }

        // Four horseshoe organs seen through the bell, as in a moon jelly.
        for (int k = 0; k < 4; k++)
        {
            float around = k * MathF.PI / 2 + j.Roll;
            Vector2 c = s.Point(0.60f, 0.27f * MathF.Cos(around), 0.27f * MathF.Sin(around));
            scene.Ring(c, j.Radius * 0.085f, 1.4f * U, Rgb.Lerp(bell, new(255, 200, 255), 0.5f), 0.42f * energy);
        }
    }

    private static void DrawChain(Scene scene, Chain chain, Rgb color, Rgb tip, float width, float alpha, float pulse)
    {
        for (int i = 1; i < chain.Nodes.Length; i++)
        {
            float t = (float)i / (chain.Nodes.Length - 1);
            float wave = MathF.Pow(0.5f + 0.5f * MathF.Cos(pulse - t * 7), 6);
            float a = alpha * (1 - t * 0.88f) * (0.75f + 0.8f * wave);
            scene.Line(chain.Nodes[i - 1], chain.Nodes[i], width * (1 - 0.5f * t), Rgb.Lerp(color, tip, wave * 0.7f), a);
        }
    }

    private readonly record struct Mote(Vector2 Position, float Speed, float Phase, float Size);

    private sealed class Jelly
    {
        public Vector2 Position;
        public Vector2 Velocity;
        public float Heading;
        public float Radius;
        public float Phase;
        public float Rate;
        public float Roll;
        public float Seed;
        public float Squeeze;
        public (Rgb Bell, Rgb Tail) Palette;
        public Chain[] Tails = [];
        public Chain[] ArmChains = [];
    }

    /// <summary>A bell seen slightly from below: a surface of revolution whose rings are foreshortened.</summary>
    private readonly struct Shape
    {
        private const float Tilt = 0.26f;
        private readonly Vector2 _origin;
        private readonly Vector2 _forward;
        private readonly Vector2 _side;
        private readonly float _width;
        private readonly float _height;

        private Shape(Jelly j)
        {
            _origin = j.Position;
            _forward = MathUtil.Polar(j.Heading);
            _side = _forward.Perpendicular();
            _width = j.Radius * (1.04f - 0.30f * j.Squeeze);
            _height = j.Radius * (0.78f + 0.26f * j.Squeeze);
        }

        public static Shape Of(Jelly j) => new(j);

        public Vector2 Point(float up, float across, float depth) =>
            _origin + _forward * (_height * up - depth * _width * Tilt) + _side * (across * _width);

        /// <param name="t">0 at the crown, 1 at the rim.</param>
        public Vector2 Dome(float t, float around)
        {
            (float up, float radius) = Profile(t);
            return Point(up, radius * MathF.Cos(around), radius * MathF.Sin(around));
        }

        public Vector2 Outline(float t, int side)
        {
            (float up, float radius) = Profile(t);
            return Point(up, radius * side, 0);
        }

        public Vector2 Rim(float around, float radius) =>
            Point(0, radius * MathF.Cos(around), radius * MathF.Sin(around));

        public Vector2 Scallop(float around, int lobes)
        {
            float lobe = Math.Abs(MathF.Sin(around * lobes / 2));
            return Rim(around, 1) - _forward * (_height * 0.07f * lobe);
        }

        private static (float Up, float Radius) Profile(float t)
        {
            float a = t * MathF.PI / 2;
            return (MathF.Cos(a), MathF.Pow(MathF.Sin(a), 0.82f));
        }
    }

    /// <summary>A string of fixed-length links pulled by its first node and moved by a travelling wave.</summary>
    private sealed class Chain(int count, float link, float phase)
    {
        public Vector2[] Nodes { get; } = new Vector2[count];

        public void LayOut(Vector2 origin, Vector2 direction)
        {
            for (int i = 0; i < Nodes.Length; i++)
            {
                Nodes[i] = origin + direction * (link * i);
            }
        }

        public void Step(Vector2 anchor, Vector2 away, float time, float sway, float dt)
        {
            Nodes[0] = anchor;
            Vector2 side = away.Perpendicular();
            for (int i = 1; i < Nodes.Length; i++)
            {
                float t = (float)i / Nodes.Length;
                float wave = MathF.Sin(time * 1.5f - i * 0.55f + phase) + 0.5f * MathF.Sin(time * 0.67f - i * 0.21f + phase * 2);
                Vector2 p = Nodes[i] + (side * (wave * sway * (0.4f + t)) + away * (sway * 0.9f)) * dt;
                Vector2 delta = p - Nodes[i - 1];
                float length = delta.Length();
                Nodes[i] = Nodes[i - 1] + (length > 1e-5f ? delta / length : away) * link;
            }
        }
    }
}
