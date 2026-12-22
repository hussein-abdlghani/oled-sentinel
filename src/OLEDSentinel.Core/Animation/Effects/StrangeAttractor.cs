namespace OledSentinel.Core.Animation.Effects;

/// <summary>Three nearby points follow the Lorenz system (σ=10, ρ=28, β=8/3) and slowly part ways.</summary>
public sealed class StrangeAttractor : Effect
{
    private const int Points = 330;
    private const float Substep = 0.004f;
    private const float Rate = 0.55f;

    private static readonly Rgb[] Colors = [new(255, 160, 100), new(255, 110, 180), new(120, 170, 255)];

    private readonly Tracer[] _tracers = [new(), new(), new()];
    private Wander _path = null!;
    private float _yaw;

    protected override void Reset()
    {
        _path = new Wander(Rng, Area, 330 * U, 0.8f);
        _yaw = Angle();
        Vector3 start = new(Range(-8, 8), Range(-8, 8), Range(18, 32));
        for (int i = 0; i < 500; i++)
        {
            start = Integrate(start, Substep);
        }

        for (int i = 0; i < _tracers.Length; i++)
        {
            _tracers[i].Clear(start + new Vector3(0.6f * i, 0, 0));
        }
    }

    private static Vector3 Lorenz(Vector3 p) =>
        new(10 * (p.Y - p.X), p.X * (28 - p.Z) - p.Y, p.X * p.Y - 8f / 3 * p.Z);

    /// <summary>One fourth-order Runge–Kutta step.</summary>
    internal static Vector3 Integrate(Vector3 p, float h)
    {
        Vector3 k1 = Lorenz(p);
        Vector3 k2 = Lorenz(p + k1 * (h / 2));
        Vector3 k3 = Lorenz(p + k2 * (h / 2));
        Vector3 k4 = Lorenz(p + k3 * h);
        return p + (k1 + 2 * k2 + 2 * k3 + k4) * (h / 6);
    }

    protected override void Step(float dt)
    {
        _yaw += dt * 0.12f;
        foreach (Tracer t in _tracers)
        {
            float h = dt * Rate;
            int steps = Math.Max(1, (int)MathF.Ceiling(h / Substep));
            for (int i = 0; i < steps; i++)
            {
                t.Position = Integrate(t.Position, h / steps);
            }

            if (!float.IsFinite(t.Position.LengthSquared()) || t.Position.LengthSquared() > 1e5f)
            {
                t.Clear(new(1, 1, 20));
            }

            t.Push(dt);
        }
    }

    public override void Draw(Scene scene)
    {
        Vector2 center = _path.At(Time);
        Matrix4x4 view = Matrix4x4.CreateRotationZ(_yaw) * Matrix4x4.CreateRotationX(-MathF.PI / 2 + 0.3f * MathF.Sin(Time * 0.06f));
        for (int n = 0; n < _tracers.Length; n++)
        {
            Tracer t = _tracers[n];
            Vector2 last = OnScreen(center, view, t[0], out _);
            scene.Glow(last, 13 * U, Colors[n], 0.5f);
            scene.Disc(last, 2.3f * U, new(255, 246, 236), 0.85f);
            for (int i = 1; i < t.Count; i++)
            {
                float rest = 1 - (float)i / Points;
                Vector2 p = OnScreen(center, view, t[i], out float near);
                scene.Line(last, p, (1.1f + 1.0f * near) * U, Colors[n], 0.85f * MathF.Pow(rest, 1.6f) * (0.45f + 0.55f * near));
                last = p;
            }
        }
    }

    private Vector2 OnScreen(Vector2 center, Matrix4x4 view, Vector3 p, out float near)
    {
        // The attractor is centred near z = 25 and spans roughly ±25 units.
        Vector3 v = Vector3.Transform((p - new Vector3(0, 0, 25)) / 25, view);
        near = Math.Clamp(0.5f + 0.5f * v.Z, 0, 1);
        return center + MathUtil.Project(v, 4, out _) * (235 * U);
    }

    /// <summary>History is kept in 3D so the whole trail turns with the viewpoint.</summary>
    private sealed class Tracer
    {
        private const float Interval = 0.02f;
        private readonly Vector3[] _history = new Vector3[Points];
        private int _head;
        private float _since;

        public Vector3 Position;

        public int Count { get; private set; }

        public Vector3 this[int age] => _history[(_head - age + Points) % Points];

        public void Clear(Vector3 position)
        {
            Position = position;
            _head = 0;
            _since = 0;
            Count = 1;
            _history[0] = position;
        }

        public void Push(float dt)
        {
            _since += dt;
            if (_since >= Interval)
            {
                _since %= Interval;
                _head = (_head + 1) % Points;
                Count = Math.Min(Count + 1, Points);
            }

            _history[_head] = Position;
        }
    }
}
