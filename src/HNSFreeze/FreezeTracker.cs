namespace HNSFreeze;

/// <summary>
/// Tracks frozen players by slot and the server time at which each freeze expires.
/// Engine-independent so it can be unit tested.
/// </summary>
internal sealed class FreezeTracker
{
    private readonly Dictionary<int, float> _expiresAt = [];

    public int Count => _expiresAt.Count;

    public IReadOnlyCollection<int> Slots => _expiresAt.Keys;

    /// <summary>Freezes <paramref name="slot"/> until <paramref name="expiresAt"/>, never shortening an existing freeze.</summary>
    public void Freeze(int slot, float expiresAt)
    {
        if (!_expiresAt.TryGetValue(slot, out var current) || expiresAt > current)
        {
            _expiresAt[slot] = expiresAt;
        }
    }

    public bool IsFrozen(int slot) => _expiresAt.ContainsKey(slot);

    public bool Remove(int slot) => _expiresAt.Remove(slot);

    /// <summary>Removes every freeze expired at <paramref name="now"/> and appends its slot to <paramref name="expired"/>.</summary>
    public void RemoveExpired(float now, List<int> expired)
    {
        foreach (var (slot, expiresAt) in _expiresAt)
        {
            if (expiresAt <= now)
            {
                expired.Add(slot);
            }
        }

        foreach (var slot in expired)
        {
            _expiresAt.Remove(slot);
        }
    }

    public void Clear() => _expiresAt.Clear();
}
