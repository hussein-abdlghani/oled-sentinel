namespace OledSentinel.Core.Animation.Effects;

/// <summary>A nucleus roams freely; dust it sheds cools from white through blue to violet as it ages.</summary>
public sealed class Comet : Effect
{
    private const int MaxDust = 700;
    private const float EmitPerSecond = 125;

    private static readonly Rgb[] Cooling = [new(225, 250, 255), new(110, 215, 255), new(90, 120, 255), new(130, 60, 200)];

    private readonly Dust[] _dust = new Dust[MaxDust];
    private readonly Trail _ion = new(90, 0.035f);
    private Vector2 _position;
    private float _heading;
    private float _emit;
    private float _seed;
    private int _next;

    protected override void Reset()
    {
        Array.Clear(_dust);
        _ion.Clear();
        _position = RandomPoint(200 * U);
        _heading = Angle();
        _seed = Range(0, 100);
        _emit = 0;
    }

    protected override void Step(float dt)
    {
        float turn = 0.55f * MathF.Sin(Time * 0.37f + _seed) + 0.45f * MathF.Sin(Time * 0.83f + _seed * 2);
        Vector2 inward = Center - _position;
        float edge = Math.Max(Math.Abs(inward.X) / (Area.Width / 2), Math.Abs(inward.Y) / (Area.Height / 2));
        if (edge > 0.7f)
        {
            turn += MathUtil.AngleDelta(_heading, MathF.Atan2(inward.Y, inward.X)) * 2.2f * Math.Min(1, (edge - 0.7f) * 4);
        }

        _heading += turn * dt;
        float speed = (205 + 60 * MathF.Sin(Time * 0.31f + _seed)) * U;
        Vector2 velocity = MathUtil.Polar(_heading, speed);
        _position += velocity * dt;
        _ion.Push(_position, dt);

        for (int i = 0; i < MaxDust; i++)
        {
            ref Dust d = ref _dust[i];
            d.Age += dt;
            d.Position += d.Velocity * dt;
            d.Velocity *= MathF.Exp(-0.8f * dt);
        }

        _emit += dt * EmitPerSecond;
        while (_emit >= 1)
        {
            _emit--;
            _dust[_next] = new Dust
            {
                Position = _position - velocity * (dt * Rng.NextSingle()) + MathUtil.Polar(Angle(), Range(0, 4) * U),
                Velocity = velocity * Range(0.02f, 0.2f) + MathUtil.Polar(Angle(), Range(2, 22) * U),
                Life = Range(1.4f, 4.6f),
                Size = Range(0.7f, 1.7f),
            };
            _next = (_next + 1) % MaxDust;
        }
    }

    public override void Draw(Scene scene)
    {
        for (int i = 1; i < _ion.Count; i++)
        {
            float rest = 1 - _ion.Fade(i);
            scene.Line(_ion[i - 1], _ion[i], (1 + 3 * rest) * U, Rgb.Gradient(Cooling, 1 - rest), 0.42f * rest * rest);
        }

        foreach (Dust d in _dust)
        {
            if (d.Age < d.Life)
            {
                float t = d.Age / d.Life;
                scene.Disc(d.Position, d.Size * (1.25f - 0.5f * t) * U, Rgb.Gradient(Cooling, t), 0.62f * (1 - t) * (1 - t));
            }
        }

        scene.Glow(_position, 46 * U, Cooling[1], 0.30f);
        scene.Glow(_position, 15 * U, Cooling[0], 0.75f);
        scene.Disc(_position, 3.6f * U, new(250, 253, 255), 0.95f);
    }

    private struct Dust
    {
        public Vector2 Position;
        public Vector2 Velocity;
        public float Age;
        public float Life;
        public float Size;
    }
}
