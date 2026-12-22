namespace OledSentinel.Core.Animation.Effects;

/// <summary>Wireframe crystals with true 3D rotation. Edges carry a moving spectrum and split into fringes.</summary>
public sealed class Prism : Effect
{
    private const int EdgeSegments = 7;
    private const float Life = 34;

    private static readonly Solid[] Solids = [Solid.Tetrahedron(), Solid.Octahedron(), Solid.Icosahedron()];

    private Crystal[] _crystals = [];
    private int _nextSolid;

    protected override void Reset()
    {
        _nextSolid = Rng.Next(Solids.Length);
        _crystals = new Crystal[Count(3)];
        for (int i = 0; i < _crystals.Length; i++)
        {
            _crystals[i] = Spawn(i * Life / _crystals.Length);
        }
    }

    private Crystal Spawn(float age)
    {
        Solid solid = Solids[_nextSolid++ % Solids.Length];
        Vector3 axis = Vector3.Normalize(new(Range(-1, 1), Range(0.3f, 1), Range(-1, 1)));
        return new Crystal
        {
            Solid = solid,
            Size = Range(105, 165) * U,
            Path = new Wander(Rng, Area, 170 * U, 1.1f),
            Orientation = Quaternion.CreateFromYawPitchRoll(Angle(), Angle(), Angle()),
            Axis = axis,
            Speed = Range(0.22f, 0.38f),
            Hue = Range(0, 1),
            Age = age,
            Points = new Vector2[solid.Vertices.Length],
            Depths = new float[solid.Vertices.Length],
        };
    }

    protected override void Step(float dt)
    {
        KeepApart(dt);
        for (int i = 0; i < _crystals.Length; i++)
        {
            Crystal c = _crystals[i];
            c.Age += dt;
            if (c.Age > Life)
            {
                _crystals[i] = Spawn(0);
                continue;
            }

            // The rotation axis itself precesses, so the tumbling never looks mechanical.
            c.Axis = Vector3.Normalize(Vector3.Transform(c.Axis, Quaternion.CreateFromAxisAngle(Vector3.UnitZ, dt * 0.11f)));
            c.Orientation = Quaternion.Normalize(Quaternion.CreateFromAxisAngle(c.Axis, c.Speed * dt) * c.Orientation);
        }
    }

    /// <summary>Crystals whose paths meet slide around each other instead of becoming a tangle.</summary>
    private void KeepApart(float dt)
    {
        foreach (Crystal c in _crystals)
        {
            Vector2 here = c.Path.At(Time) + c.Offset;
            Vector2 push = -c.Offset * 0.25f;
            foreach (Crystal other in _crystals)
            {
                Vector2 away = here - other.Path.At(Time) - other.Offset;
                float distance = away.Length();
                float wanted = (c.Size + other.Size) * 1.15f;
                if (other != c && distance < wanted && distance > 1e-3f)
                {
                    push += away / distance * (wanted - distance);
                }
            }

            // Never pushed off screen, however crowded it gets.
            Vector2 margin = Vector2.Min(new(c.Size), Center);
            Vector2 target = Vector2.Clamp(here + push * dt, margin, new Vector2(Area.Width, Area.Height) - margin);
            c.Offset += target - here;
        }
    }

    public override void Draw(Scene scene)
    {
        foreach (Crystal c in _crystals)
        {
            float life = MathUtil.Envelope(c.Age, Life, 4, 4);
            Vector2 center = c.Path.At(Time) + c.Offset;

            // Dispersion: red and violet echoes sit slightly outside and inside the main edges.
            DrawEdges(scene, c, center, 1.035f, 0.10f * life, 0.02f);
            DrawEdges(scene, c, center, 0.965f, 0.12f * life, 0.72f);
            DrawEdges(scene, c, center, 1, 0.70f * life, null);

            for (int i = 0; i < c.Points.Length; i++)
            {
                float near = Near(c.Depths[i]);
                float glint = MathF.Pow(0.5f + 0.5f * MathF.Sin(Time * 0.9f + i * 2.4f), 10);
                scene.Glow(c.Points[i], (8 + 16 * glint) * U, Rgb.Hue(c.Hue + i * 0.09f), (0.14f + 0.5f * glint) * near * life);
                scene.Disc(c.Points[i], 1.6f * U, new(240, 245, 255), (0.35f + 0.5f * glint) * near * life);
            }
        }
    }

    private void DrawEdges(Scene scene, Crystal c, Vector2 center, float scale, float alpha, float? fixedHue)
    {
        for (int i = 0; i < c.Points.Length; i++)
        {
            Vector3 v = Vector3.Transform(c.Solid.Vertices[i], c.Orientation) * scale;
            c.Points[i] = center + MathUtil.Project(v, 3.4f, out _) * c.Size;
            c.Depths[i] = v.Z;
        }

        foreach ((int a, int b) in c.Solid.Edges)
        {
            Vector2 last = c.Points[a];
            for (int k = 1; k <= EdgeSegments; k++)
            {
                float t = (float)k / EdgeSegments;
                Vector2 next = Vector2.Lerp(c.Points[a], c.Points[b], t);
                float near = Near(float.Lerp(c.Depths[a], c.Depths[b], t));
                Rgb color = Rgb.Hue(fixedHue ?? c.Hue + Time * 0.03f + (a * 0.13f) + t * 0.42f);
                scene.Line(last, next, (0.9f + 1.4f * near) * U, color, alpha * (0.12f + 0.88f * near * near));
                last = next;
            }
        }
    }

    private static float Near(float depth) => Math.Clamp(0.5f + 0.5f * depth, 0, 1);

    private sealed class Crystal
    {
        public required Solid Solid;
        public required Wander Path;
        public required Vector2[] Points;
        public required float[] Depths;
        public Vector2 Offset;
        public Quaternion Orientation;
        public Vector3 Axis;
        public float Size;
        public float Speed;
        public float Hue;
        public float Age;
    }

    /// <summary>A regular solid with unit-length vertices; edges join each pair at the minimum distance.</summary>
    internal sealed record Solid(Vector3[] Vertices, (int A, int B)[] Edges)
    {
        public static Solid Tetrahedron() => From([new(1, 1, 1), new(1, -1, -1), new(-1, 1, -1), new(-1, -1, 1)]);

        public static Solid Octahedron() =>
            From([Vector3.UnitX, -Vector3.UnitX, Vector3.UnitY, -Vector3.UnitY, Vector3.UnitZ, -Vector3.UnitZ]);

        public static Solid Icosahedron()
        {
            float phi = (1 + MathF.Sqrt(5)) / 2;
            List<Vector3> v = [];
            foreach (float a in (float[])[-1, 1])
            {
                foreach (float b in (float[])[-phi, phi])
                {
                    v.Add(new(0, a, b));
                    v.Add(new(a, b, 0));
                    v.Add(new(b, 0, a));
                }
            }

            return From([.. v]);
        }

        private static Solid From(Vector3[] raw)
        {
            Vector3[] v = [.. raw.Select(Vector3.Normalize)];
            var pairs = (from a in Enumerable.Range(0, v.Length)
                         from b in Enumerable.Range(a + 1, v.Length - a - 1)
                         select (A: a, B: b, Length: Vector3.Distance(v[a], v[b]))).ToArray();
            float shortest = pairs.Min(p => p.Length);
            return new(v, [.. pairs.Where(p => p.Length < shortest * 1.01f).Select(p => (p.A, p.B))]);
        }
    }
}
