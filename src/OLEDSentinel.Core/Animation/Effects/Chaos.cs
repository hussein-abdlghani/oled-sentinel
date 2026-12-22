namespace OledSentinel.Core.Animation.Effects;

/// <summary>Double pendulums integrated with fourth-order Runge–Kutta from the exact equations of motion.</summary>
public sealed class Chaos : Effect
{
    private const double Substep = 1.0 / 240;
    private const float Life = 48;

    private static readonly Rgb[] Colors = [new(255, 130, 110), new(110, 210, 255), new(190, 140, 255)];

    private Pendulum[] _pendulums = [];

    protected override void Reset()
    {
        _pendulums = new Pendulum[Count(2)];
        for (int i = 0; i < _pendulums.Length; i++)
        {
            _pendulums[i] = Spawn(i, i * Life / _pendulums.Length);
        }
    }

    private Pendulum Spawn(int index, float age) => new()
    {
        Index = index,
        Age = age,
        Path = new Wander(Rng, Area, 290 * U, 0.9f),
        State = new(Range(1.7f, 2.9f) * (Chance(0.5f) ? 1 : -1), Range(1.2f, 3.1f) * (Chance(0.5f) ? 1 : -1), 0, 0),
        Trail = new Trail(190, 0.016f),
    };

    protected override void Step(float dt)
    {
        for (int i = 0; i < _pendulums.Length; i++)
        {
            Pendulum p = _pendulums[i];
            p.Age += dt;
            int steps = Math.Max(1, (int)Math.Ceiling(dt / Substep));
            for (int k = 0; k < steps; k++)
            {
                p.State = State.Integrate(p.State, dt * 0.85 / steps);
            }

            if (p.Age > Life || !p.State.IsFinite)
            {
                _pendulums[i] = Spawn(p.Index, 0);
                continue;
            }

            p.Pivot = p.Path.At(Time);
            (p.Elbow, p.Tip) = Joints(p);
            p.Trail.Push(p.Tip, dt);
        }
    }

    private (Vector2 Elbow, Vector2 Tip) Joints(Pendulum p)
    {
        float length = 132 * U;
        Vector2 elbow = p.Pivot + new Vector2((float)Math.Sin(p.State.A), (float)Math.Cos(p.State.A)) * length;
        return (elbow, elbow + new Vector2((float)Math.Sin(p.State.B), (float)Math.Cos(p.State.B)) * length);
    }

    public override void Draw(Scene scene)
    {
        foreach (Pendulum p in _pendulums)
        {
            if (p.Trail.Count == 0)
            {
                continue;
            }

            float life = MathUtil.Envelope(p.Age, Life, 2, 3);
            Rgb color = Colors[p.Index % Colors.Length];
            Rgb cool = Colors[(p.Index + 2) % Colors.Length];
            for (int i = 1; i < p.Trail.Count; i++)
            {
                float rest = 1 - p.Trail.Fade(i);
                scene.Line(p.Trail[i - 1], p.Trail[i], (0.8f + 1.4f * rest) * U, Rgb.Lerp(cool, color, rest), 0.68f * rest * rest * life);
            }

            scene.Line(p.Pivot, p.Elbow, 1.2f * U, new(150, 160, 190), 0.26f * life);
            scene.Line(p.Elbow, p.Tip, 1.2f * U, new(150, 160, 190), 0.26f * life);
            scene.Disc(p.Pivot, 1.8f * U, new(170, 180, 210), 0.4f * life);
            scene.Disc(p.Elbow, 3.6f * U, cool, 0.7f * life);
            scene.Glow(p.Tip, 17 * U, color, 0.42f * life);
            scene.Disc(p.Tip, 4.4f * U, color, 0.9f * life);
        }
    }

    private sealed class Pendulum
    {
        public int Index;
        public float Age;
        public State State;
        public Vector2 Pivot;
        public Vector2 Elbow;
        public Vector2 Tip;
        public required Wander Path;
        public required Trail Trail;
    }

    /// <summary>Angles from the downward vertical and their rates, for unit masses and unit rods.</summary>
    internal readonly record struct State(double A, double B, double DA, double DB)
    {
        private const double G = 9.81;

        public bool IsFinite => double.IsFinite(A + B + DA + DB);

        /// <summary>Total mechanical energy; constant for the ideal system.</summary>
        public double Energy =>
            DA * DA + 0.5 * DB * DB + DA * DB * Math.Cos(A - B) - 2 * G * Math.Cos(A) - G * Math.Cos(B);

        public static State Integrate(State s, double h)
        {
            State k1 = Derivative(s);
            State k2 = Derivative(s.Plus(k1, h / 2));
            State k3 = Derivative(s.Plus(k2, h / 2));
            State k4 = Derivative(s.Plus(k3, h));
            return s.Plus(k1, h / 6).Plus(k2, h / 3).Plus(k3, h / 3).Plus(k4, h / 6);
        }

        private State Plus(State d, double h) => new(A + d.A * h, B + d.B * h, DA + d.DA * h, DB + d.DB * h);

        private static State Derivative(State s)
        {
            double d = s.A - s.B;
            double denominator = 3 - Math.Cos(2 * d); // Always at least 2.
            double a = (-3 * G * Math.Sin(s.A) - G * Math.Sin(s.A - 2 * s.B)
                - 2 * Math.Sin(d) * (s.DB * s.DB + s.DA * s.DA * Math.Cos(d))) / denominator;
            double b = 2 * Math.Sin(d) * (2 * s.DA * s.DA + 2 * G * Math.Cos(s.A) + s.DB * s.DB * Math.Cos(d)) / denominator;
            return new(s.DA, s.DB, a, b);
        }
    }
}
