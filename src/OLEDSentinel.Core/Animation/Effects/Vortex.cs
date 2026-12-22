namespace OledSentinel.Core.Animation.Effects;

/// <summary>Short-lived tracers reveal a flow made of drifting eddies and a slow background current.</summary>
public sealed class Vortex : Effect
{
    private const int Eddies = 4;
    private const int Points = 18;

    private static readonly Rgb[] Speeds = [new(60, 80, 190), new(70, 190, 255), new(170, 255, 225)];

    private Wander[] _paths = [];
    private float[] _spin = [];
    private readonly Vector2[] _centers = new Vector2[Eddies];
    private Tracer[] _tracers = [];

    protected override void Reset()
    {
        _paths = [.. Enumerable.Range(0, Eddies).Select(_ => new Wander(Rng, Area, 160 * U, 1.7f))];
        _spin = [.. Enumerable.Range(0, Eddies).Select(i => (i % 2 == 0 ? 1 : -1) * Range(0.8f, 1.2f))];
        _tracers = [.. Enumerable.Range(0, Count(105)).Select(_ => new Tracer())];
        foreach (Tracer t in _tracers)
        {
            Seed(t);
            t.Age = Range(0, t.Life);
        }
    }

    private void Seed(Tracer t)
    {
        t.Position = RandomPoint(0);
        t.Age = 0;
        t.Life = Range(3.5f, 7.5f);
        t.Path.Clear();
    }

    protected override void Step(float dt)
    {
        for (int i = 0; i < Eddies; i++)
        {
            _centers[i] = _paths[i].At(Time);
        }

        foreach (Tracer t in _tracers)
        {
            t.Age += dt;
            if (t.Age > t.Life)
            {
                Seed(t);
            }

            // Midpoint integration keeps tight circles from spiralling outward.
            Vector2 v = Flow(t.Position + Flow(t.Position) * (dt / 2));
            t.Position += v * dt;
            t.Speed = v.Length();
            t.Path.Push(t.Position, dt);
        }
    }

    private Vector2 Flow(Vector2 p)
    {
        Vector2 q = p / (420 * U);
        Vector2 v = new Vector2(MathF.Sin(q.Y * 1.7f + Time * 0.09f), MathF.Cos(q.X * 1.4f - Time * 0.07f)) * (26 * U);
        for (int i = 0; i < Eddies; i++)
        {
            Vector2 d = p - _centers[i];
            // Rankine-like eddy: speed is zero at the core, so light never collects in the centre.
            float core = 120 * U;
            float strength = _spin[i] * 210 * U * core / (d.LengthSquared() + core * core);
            v += d.Perpendicular() * strength;
        }

        return v;
    }

    public override void Draw(Scene scene)
    {
        foreach (Tracer t in _tracers)
        {
            float life = MathUtil.Envelope(t.Age, t.Life, 1, 1.4f);
            Rgb color = Rgb.Gradient(Speeds, t.Speed / (125 * U));
            for (int i = 1; i < t.Path.Count; i++)
            {
                float rest = 1 - t.Path.Fade(i);
                scene.Line(t.Path[i - 1], t.Path[i], (0.9f + 1.2f * rest) * U, color, 0.85f * rest * life);
            }
        }
    }

    private sealed class Tracer
    {
        public Vector2 Position;
        public float Age;
        public float Life;
        public float Speed;
        public Trail Path { get; } = new(Points, 0.075f);
    }
}
