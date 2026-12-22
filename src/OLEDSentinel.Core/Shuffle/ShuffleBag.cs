namespace OledSentinel.Core.Shuffle;

/// <summary>
/// Chooses the next effect. In shuffle mode each enabled item appears exactly once per cycle and
/// never twice in a row across a cycle boundary. It outlives individual activations, so short
/// breaks continue the cycle instead of restarting it.
/// </summary>
public sealed class ShuffleBag(Random random)
{
    private readonly List<string> _remaining = [];
    private readonly HashSet<string> _known = new(StringComparer.Ordinal);
    private string? _last;

    /// <summary>Returns the next item, or null when nothing is enabled (the overlay is then plain black).</summary>
    public string? Next(IReadOnlyList<string> enabled, bool shuffle = true)
    {
        if (enabled.Count == 0)
        {
            return null;
        }

        _last = shuffle ? Draw(enabled) : Following(enabled);
        return _last;
    }

    private string Following(IReadOnlyList<string> enabled)
    {
        int index = -1;
        for (int i = 0; i < enabled.Count; i++)
        {
            if (enabled[i] == _last)
            {
                index = i;
            }
        }

        return enabled[(index + 1) % enabled.Count];
    }

    private string Draw(IReadOnlyList<string> enabled)
    {
        // Items disabled mid-cycle leave the bag; newly enabled ones join the current cycle.
        _remaining.RemoveAll(id => !enabled.Contains(id));
        _known.IntersectWith(enabled);
        foreach (string id in enabled)
        {
            if (_known.Add(id))
            {
                _remaining.Add(id);
            }
        }

        if (_remaining.Count == 0)
        {
            _remaining.AddRange(enabled);
        }

        int pick = random.Next(_remaining.Count);
        if (_remaining[pick] == _last && _remaining.Count > 1)
        {
            pick = (pick + 1 + random.Next(_remaining.Count - 1)) % _remaining.Count;
        }

        string next = _remaining[pick];
        _remaining.RemoveAt(pick);
        return next;
    }
}
