namespace OledSentinel.Core.Animation;

/// <summary>Drawable area in device-independent units.</summary>
public readonly record struct Viewport(float Width, float Height)
{
    public static Viewport From(double width, double height) =>
        new((float)Math.Clamp(width, 1, 32_768), (float)Math.Clamp(height, 1, 32_768));
}

/// <summary>
/// Base class for procedural effects. Subclasses keep only bounded state, place everything relative
/// to <see cref="Area"/> and <see cref="U"/>, and take all randomness from <see cref="Rng"/>.
/// </summary>
public abstract class Effect : IDisposable
{
    /// <summary>Longest simulated step. Larger frame times are split so motion does not depend on FPS.</summary>
    public const double MaxStep = 1.0 / 60;

    /// <summary>Longest time honoured per frame; a backlog after sleep or a debugger pause is discarded.</summary>
    public const double MaxFrame = 0.1;

    protected Random Rng { get; private set; } = new(0);

    protected Viewport Area { get; private set; } = new(1, 1);

    /// <summary>One thousandth of the shorter screen edge: the unit for all sizes and speeds.</summary>
    protected float U { get; private set; } = 1;

    protected Vector2 Center => new(Area.Width / 2, Area.Height / 2);

    /// <summary>Simulated seconds since the effect started.</summary>
    protected float Time { get; private set; }

    public void Initialize(int seed, Viewport area)
    {
        Rng = new Random(seed);
        Time = 0;
        Resize(area);
    }

    /// <summary>Lays the effect out again for a new area, continuing the same random stream.</summary>
    public void Resize(Viewport area)
    {
        Area = area;
        U = Math.Min(area.Width, area.Height) / 1000f;
        Reset();
    }

    public void Advance(double seconds)
    {
        if (!double.IsFinite(seconds) || seconds <= 0)
        {
            return;
        }

        seconds = Math.Min(seconds, MaxFrame);
        int steps = Math.Max(1, (int)Math.Ceiling(seconds / MaxStep - 1e-6));
        float dt = (float)(seconds / steps);
        for (int i = 0; i < steps; i++)
        {
            Time += dt;
            Step(dt);
        }
    }

    public abstract void Draw(Scene scene);

    /// <summary>(Re)creates all state for the current area.</summary>
    protected abstract void Reset();

    protected abstract void Step(float dt);

    public virtual void Dispose() => GC.SuppressFinalize(this);

    protected float Range(float min, float max) => min + (max - min) * Rng.NextSingle();

    protected float Angle() => Rng.NextSingle() * MathF.Tau;

    protected bool Chance(float probability) => Rng.NextSingle() < probability;

    /// <summary>Scales an object count designed for 16:9 to the current aspect ratio.</summary>
    protected int Count(int at16By9)
    {
        float aspect = Area.Width * Area.Height / (U * U * 1e6f);
        return Math.Max(1, (int)MathF.Round(at16By9 * Math.Clamp(aspect / 1.78f, 0.6f, 1.8f)));
    }

    protected Vector2 RandomPoint(float margin)
    {
        float mx = Math.Min(margin, Area.Width * 0.45f);
        float my = Math.Min(margin, Area.Height * 0.45f);
        return new(Range(mx, Area.Width - mx), Range(my, Area.Height - my));
    }
}
