namespace OledSentinel.Core.Animation.Effects;

/// <summary>Polygons whose corners bounce independently off the screen edges, leaving fading echoes.</summary>
public sealed class Retro : Effect
{
    private const int Echoes = 5;
    private const float EchoInterval = 0.24f;

    private Shape[] _shapes = [];

    protected override void Reset() => _shapes = [Spawn(3), Spawn(4)];

    private Shape Spawn(int corners)
    {
        // Corners start close together so the shape opens up instead of spanning the screen at once.
        Vector2 center = RandomPoint(250 * U);
        Shape s = new() { Hue = Range(0, 1), Corners = new Vector2[corners], Velocities = new Vector2[corners], History = new Vector2[Echoes, corners] };
        for (int i = 0; i < corners; i++)
        {
            s.Corners[i] = center + MathUtil.Polar(i * MathF.Tau / corners + Range(-0.4f, 0.4f), Range(60, 160) * U);
            s.Velocities[i] = MathUtil.Polar(Angle(), Range(70, 135) * U);
        }

        return s;
    }

    /// <summary>Moves one coordinate and reflects it at 0 and <paramref name="limit"/>.</summary>
    internal static (float Position, float Velocity) Bounce(float position, float velocity, float limit, float dt)
    {
        position += velocity * dt;
        if (position < 0)
        {
            return (Math.Min(-position, limit), Math.Abs(velocity));
        }

        return position > limit ? (Math.Max(0, 2 * limit - position), -Math.Abs(velocity)) : (position, velocity);
    }

    protected override void Step(float dt)
    {
        foreach (Shape s in _shapes)
        {
            s.Hue += dt * 0.02f;
            Contain(s, dt);
            for (int i = 0; i < s.Corners.Length; i++)
            {
                (float x, float vx) = Bounce(s.Corners[i].X, s.Velocities[i].X, Area.Width, dt);
                (float y, float vy) = Bounce(s.Corners[i].Y, s.Velocities[i].Y, Area.Height, dt);
                s.Corners[i] = new(x, y);
                s.Velocities[i] = new(vx, vy);
            }

            s.SinceEcho += dt;
            if (s.SinceEcho >= EchoInterval)
            {
                s.SinceEcho -= EchoInterval;
                s.Newest = (s.Newest + 1) % Echoes;
                s.Stored = Math.Min(s.Stored + 1, Echoes);
                for (int i = 0; i < s.Corners.Length; i++)
                {
                    s.History[s.Newest, i] = s.Corners[i];
                }
            }
        }
    }

    /// <summary>A weak spring between far-apart corners keeps edges short, and therefore few pixels lit.</summary>
    private void Contain(Shape s, float dt)
    {
        Vector2 middle = s.Corners.Aggregate((a, b) => a + b) / s.Corners.Length;
        for (int i = 0; i < s.Corners.Length; i++)
        {
            Vector2 pull = middle - s.Corners[i];
            float excess = pull.Length() - 190 * U;
            if (excess > 0)
            {
                s.Velocities[i] += Vector2.Normalize(pull) * (excess * 0.8f * dt);
            }

            float speed = s.Velocities[i].Length();
            s.Velocities[i] *= Math.Clamp(speed, 70 * U, 150 * U) / Math.Max(speed, 1e-3f);
        }
    }

    public override void Draw(Scene scene)
    {
        foreach (Shape s in _shapes)
        {
            int n = s.Corners.Length;
            for (int e = 0; e < s.Stored; e++)
            {
                int slot = (s.Newest - e + Echoes) % Echoes;
                float rest = 1 - (e + s.SinceEcho / EchoInterval) / Echoes;
                Rgb color = Rgb.Hue(s.Hue - e * 0.035f);
                for (int i = 0; i < n; i++)
                {
                    scene.Line(s.History[slot, i], s.History[slot, (i + 1) % n], 0.9f * U, color, 0.32f * rest * rest);
                }
            }

            for (int i = 0; i < n; i++)
            {
                scene.Line(s.Corners[i], s.Corners[(i + 1) % n], 1.6f * U, Rgb.Hue(s.Hue), 0.72f);
                scene.Glow(s.Corners[i], 14 * U, Rgb.Hue(s.Hue + 0.08f), 0.55f);
            }
        }
    }

    private sealed class Shape
    {
        public float Hue;
        public float SinceEcho;
        public int Newest;
        public int Stored;
        public Vector2[] Corners = [];
        public Vector2[] Velocities = [];
        public required Vector2[,] History;
    }
}
