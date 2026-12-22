namespace OledSentinel.Core.Protection;

public enum ProtectionState
{
    /// <summary>Turned off in settings (or first-run setup has not been completed).</summary>
    Disabled,

    /// <summary>Temporarily paused by the user.</summary>
    Paused,

    /// <summary>Normal desktop; only inexpensive idle polling.</summary>
    Monitoring,

    /// <summary>Black overlay with the current effect at normal intensity.</summary>
    Animated,

    /// <summary>Black overlay with a gradually fading effect.</summary>
    Dimmed,

    /// <summary>Black overlay with the animation engine stopped.</summary>
    Blackout,

    /// <summary>Session locked, machine sleeping or no target display. Nothing is shown.</summary>
    Suspended,
}

[Flags]
public enum BlockReason
{
    None = 0,
    SessionUnavailable = 1,
    Sleeping = 2,
    NoTargetDisplay = 4,
}

/// <summary>Thresholds are total input inactivity, not time since the overlay appeared.</summary>
public sealed record ProtectionPolicy(
    bool Enabled,
    TimeSpan ActivateAfter,
    TimeSpan DimAfter,
    TimeSpan BlackoutAfter,
    bool HasAnimations = true);

/// <param name="Level">Animation intensity from 0 (black) to 1 (normal).</param>
public readonly record struct ProtectionSnapshot(ProtectionState State, float Level)
{
    public bool OverlayVisible => State is ProtectionState.Animated or ProtectionState.Dimmed or ProtectionState.Blackout;

    public bool Rendering => State is ProtectionState.Animated or ProtectionState.Dimmed;
}
