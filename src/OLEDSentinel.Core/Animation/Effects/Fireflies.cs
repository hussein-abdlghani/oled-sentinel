namespace OledSentinel.Core.Animation.Effects;

/// <summary>Independent steering particles, each with its own flash rhythm. Unlit flies are invisible.</summary>
public sealed class Fireflies : Effect
{
    private static readonly Rgb[] Colors = [new(255, 214, 110), new(214, 255, 120), new(255, 178, 84)];

    private Fly[] _flies = [];

    protected override void Reset() =>
        _flies = [.. Enumerable.Range(0, Count(30)).Select(_ => new Fly
        {
            Position = RandomPoint(60 * U),
            Heading = Angle(),
            Speed = Range(14, 34) * U,
            Size = Range(0.7f, 1.25f),
            Period = Range(4.5f, 10),
            Clock = Range(0, 10),
            Seed = Range(0, 100),
            Color = Colors[Rng.Next(Colors.Length)],
            Path = new Trail(14, 0.09f),
        })];

    protected override void Step(float dt)
    {
        foreach (Fly f in _flies)
        {
            f.Clock += dt;
            if (f.Clock >= f.Period)
            {
                f.Clock -= f.Period;
                f.Period = Range(4.5f, 10);
            }

            float turn = 0.9f * MathF.Sin(Time * 0.7f + f.Seed) + 0.6f * MathF.Sin(Time * 1.63f + f.Seed * 3);
            Vector2 inward = Center - f.Position;
            float edge = Math.Max(Math.Abs(inward.X) / (Area.Width / 2), Math.Abs(inward.Y) / (Area.Height / 2));
            if (edge > 0.85f)
            {
                turn += MathUtil.AngleDelta(f.Heading, MathF.Atan2(inward.Y, inward.X)) * 1.5f;
            }

            f.Heading += turn * dt;
            f.Position += MathUtil.Polar(f.Heading) * (f.Speed * (0.7f + 0.3f * MathF.Sin(Time * 0.9f + f.Seed)) * dt);
            f.Path.Push(f.Position, dt);
        }
    }

    public override void Draw(Scene scene)
    {
        foreach (Fly f in _flies)
        {
            // Quick rise, long decay, then darkness until the next flash.
            float t = f.Clock;
            float light = MathUtil.Smooth(t / 0.7f) * MathF.Exp(-Math.Max(0, t - 0.7f) * 1.25f);
            for (int i = 1; i < f.Path.Count; i++)
            {
                scene.Line(f.Path[i - 1], f.Path[i], 1.2f * U * f.Size, f.Color, light * 0.28f * (1 - f.Path.Fade(i)));
            }

            scene.Glow(f.Position, 26 * U * f.Size, f.Color, light * 0.34f);
            scene.Glow(f.Position, 8 * U * f.Size, f.Color, light * 0.7f);
            scene.Disc(f.Position, 2.2f * U * f.Size, new(255, 246, 214), light * 0.95f);
        }
    }

    private sealed class Fly
    {
        public Vector2 Position;
        public float Heading;
        public float Speed;
        public float Size;
        public float Period;
        public float Clock;
        public float Seed;
        public Rgb Color;
        public required Trail Path;
    }
}
