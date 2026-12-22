namespace OledSentinel.Core.Idle;

/// <summary>
/// Turns the raw 32-bit "tick of last input" reported by Win32 into a 64-bit idle duration.
/// </summary>
/// <remarks>
/// GetLastInputInfo reports a DWORD that wraps every 49.7 days. The tracker only uses modular
/// arithmetic at the instant a new value is first seen, then measures from a 64-bit clock, so
/// neither long uptimes nor very long idle periods can produce a bogus duration.
/// </remarks>
public sealed class IdleTracker
{
    private bool _seen;
    private uint _lastTick;
    private long _lastInputAt;

    /// <summary>Observes the current reading and reports whether new input arrived since the previous one.</summary>
    /// <param name="lastInputTick">Low 32 bits of the system tick count at the last input.</param>
    /// <param name="now">Current 64-bit system tick count in milliseconds.</param>
    public bool Observe(uint lastInputTick, long now)
    {
        if (_seen && lastInputTick == _lastTick)
        {
            return false;
        }

        bool isNewInput = _seen;
        int age = unchecked((int)((uint)now - lastInputTick));
        long inputAt = now - Math.Max(0, age); // A tick slightly in the future is a benign race.

        // The very first reading may legitimately be old; later ones never move time backwards.
        _lastInputAt = _seen ? Math.Max(_lastInputAt, inputAt) : inputAt;
        _lastTick = lastInputTick;
        _seen = true;
        return isNewInput;
    }

    /// <summary>Restarts the idle period, e.g. after unlock or resume, so stale idleness is not acted upon.</summary>
    public void Rebase(long now) => _lastInputAt = Math.Max(_lastInputAt, now);

    public long IdleMilliseconds(long now) => _seen ? Math.Max(0, now - _lastInputAt) : 0;
}
