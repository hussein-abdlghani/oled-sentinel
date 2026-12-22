namespace OledSentinel.Core.Animation;

/// <summary>
/// Plays effects one after another on one or more viewports. At each change the old effect fades to
/// black and is disposed before the next one is created, so two simulations never overlap.
/// </summary>
/// <param name="next">Chooses the next effect, or returns null to stay black.</param>
public sealed class AnimationDirector(
    IReadOnlyList<Viewport> viewports, Func<EffectDescriptor?> next, double holdSeconds, Random seeds) : IDisposable
{
    public const double FadeSeconds = 1.5;

    private readonly Viewport[] _viewports = [.. viewports];
    private Effect[] _effects = [];
    private double _age;
    private bool _started;
    private bool _disposed;

    public EffectDescriptor? Current { get; private set; }

    /// <summary>0 while black between effects, 1 while fully shown.</summary>
    public float Fade => _effects.Length == 0
        ? 0
        : MathUtil.Envelope((float)_age, (float)(holdSeconds + 2 * FadeSeconds), (float)FadeSeconds, (float)FadeSeconds);

    public void Advance(double seconds)
    {
        if (_disposed || !double.IsFinite(seconds) || seconds <= 0)
        {
            return;
        }

        seconds = Math.Min(seconds, Effect.MaxFrame);
        _age += seconds;
        if (!_started || _age >= holdSeconds + 2 * FadeSeconds)
        {
            Change();
        }

        foreach (Effect effect in _effects)
        {
            effect.Advance(seconds);
        }
    }

    public void Draw(int viewport, Scene scene, float level)
    {
        if (viewport < _effects.Length)
        {
            scene.Level = level * Fade;
            _effects[viewport].Draw(scene);
        }
    }

    public void Resize(int viewport, Viewport area)
    {
        if (_viewports[viewport] == area)
        {
            return;
        }

        _viewports[viewport] = area;
        if (viewport < _effects.Length)
        {
            _effects[viewport].Resize(area);
        }
    }

    public void Dispose()
    {
        _disposed = true;
        Release();
    }

    private void Change()
    {
        _started = true;
        _age = 0;
        Release();
        Current = next();
        if (Current is null)
        {
            return;
        }

        _effects = [.. _viewports.Select(_ => Current.Create())];
        for (int i = 0; i < _effects.Length; i++)
        {
            _effects[i].Initialize(seeds.Next(), _viewports[i]);
        }
    }

    private void Release()
    {
        foreach (Effect effect in _effects)
        {
            effect.Dispose();
        }

        _effects = [];
        Current = null;
    }
}
