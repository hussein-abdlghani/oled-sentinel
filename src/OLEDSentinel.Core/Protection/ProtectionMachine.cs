using OledSentinel.Core.Idle;

namespace OledSentinel.Core.Protection;

/// <summary>
/// Decides what should be on screen. It has no timers, threads or Windows dependencies: the host
/// calls <see cref="Tick"/> with the current time and last-input reading and applies the result.
/// </summary>
public sealed class ProtectionMachine(ProtectionPolicy policy)
{
    /// <summary>A longer gap between ticks means the machine slept or the process was frozen.</summary>
    public const long DiscontinuityMs = 15_000;

    /// <summary>Input this soon after a manual activation belongs to the click that triggered it.</summary>
    public const long ManualGraceMs = 750;

    /// <summary>With the overlay up and input unreadable, fail safe instead of trapping the user.</summary>
    public const int MaxFailedReads = 3;

    public const float DimFloor = 0.25f;

    private const long FadeToBlackMs = 3_000;

    private readonly IdleTracker _idle = new();
    private ProtectionPolicy _policy = policy;
    private BlockReason _blocks;
    private bool _paused;
    private long? _pausedUntil;
    private long? _manualSince;
    private long? _lastTickAt;
    private int _failedReads;

    public ProtectionSnapshot Current { get; private set; } =
        new(policy.Enabled ? ProtectionState.Monitoring : ProtectionState.Disabled, 0);

    public BlockReason Blocks => _blocks;

    public bool IsPaused => _paused;

    public bool IsManual => _manualSince is not null;

    public void UpdatePolicy(ProtectionPolicy policy) => _policy = policy;

    public void Pause(long now, TimeSpan? duration = null)
    {
        _paused = true;
        _pausedUntil = duration is { } d ? now + (long)d.TotalMilliseconds : null;
        _manualSince = null;
    }

    public void Resume(long now)
    {
        _paused = false;
        _pausedUntil = null;
        _idle.Rebase(now);
    }

    /// <summary>
    /// Shows the overlay immediately on explicit request, even while paused or disabled (it is how
    /// previews work). Returns false when the session or display is unavailable.
    /// </summary>
    public bool ActivateNow(long now)
    {
        if (_blocks != BlockReason.None)
        {
            return false;
        }

        _manualSince = now;
        _failedReads = 0;
        return true;
    }

    /// <summary>Hides the overlay and starts a fresh idle period.</summary>
    public void Dismiss(long now)
    {
        _manualSince = null;
        _idle.Rebase(now);
    }

    public void SetBlocked(BlockReason reason, bool blocked, long now)
    {
        BlockReason before = _blocks;
        _blocks = blocked ? _blocks | reason : _blocks & ~reason;
        if (_blocks != before)
        {
            // Entering or leaving always restarts the idle period: never flash an overlay on return.
            Dismiss(now);
        }
    }

    /// <param name="now">64-bit system tick count in milliseconds.</param>
    /// <param name="lastInputTick">Win32 last-input tick, or null when the API call failed.</param>
    public ProtectionSnapshot Tick(long now, uint? lastInputTick)
    {
        if (_lastTickAt is { } previous && now - previous > DiscontinuityMs)
        {
            Dismiss(now);
        }

        _lastTickAt = now;

        if (_pausedUntil is { } until && now >= until)
        {
            Resume(now);
        }

        bool readable = lastInputTick is not null;
        bool newInput = lastInputTick is { } tick && _idle.Observe(tick, now);
        _failedReads = readable ? 0 : _failedReads + 1;

        if (_manualSince is { } since && newInput && now - since > ManualGraceMs)
        {
            _manualSince = null;
        }

        if (_failedReads >= MaxFailedReads && Current.OverlayVisible)
        {
            Dismiss(now);
        }

        Current = Evaluate(now, readable);
        return Current;
    }

    private ProtectionSnapshot Evaluate(long now, bool readable)
    {
        if (_blocks != BlockReason.None)
        {
            return new(ProtectionState.Suspended, 0);
        }

        long activate = (long)_policy.ActivateAfter.TotalMilliseconds;
        if (_manualSince is { } since)
        {
            return ForIdle(activate + Math.Max(0, now - since));
        }

        if (!_policy.Enabled)
        {
            return new(ProtectionState.Disabled, 0);
        }

        if (_paused)
        {
            return new(ProtectionState.Paused, 0);
        }

        long idle = _idle.IdleMilliseconds(now);

        // Never activate on a failed read, but tolerate a brief failure while already visible.
        if (idle < activate || (!readable && !Current.OverlayVisible))
        {
            return new(ProtectionState.Monitoring, 0);
        }

        return ForIdle(idle);
    }

    private ProtectionSnapshot ForIdle(long idle)
    {
        long dim = (long)_policy.DimAfter.TotalMilliseconds;
        long black = (long)_policy.BlackoutAfter.TotalMilliseconds;

        if (idle >= black || !_policy.HasAnimations)
        {
            return new(ProtectionState.Blackout, 0);
        }

        if (idle < dim)
        {
            return new(ProtectionState.Animated, 1);
        }

        float progress = (float)(idle - dim) / Math.Max(1, black - dim);
        float level = 1 - (1 - DimFloor) * progress;
        float fadeOut = Math.Min(1, (float)(black - idle) / FadeToBlackMs);
        return new(ProtectionState.Dimmed, level * fadeOut);
    }
}
