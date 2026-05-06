using System.Collections.Generic;

/// <summary>
/// Tracks how much has been accumulated into each capped stat-pool during the
/// current run. The picker reads this to decide whether to offer an effect:
/// when a pool reaches its cap, no effect mapped to that pool is offered again.
///
/// Pool keys are stable strings declared by each UpgradeEffect's PoolKey property.
/// Empty/null PoolKey means uncapped (heals): never gated, never tracked.
/// </summary>
public class RunUpgradeState
{
    private readonly Dictionary<string, int> _poolValues = new Dictionary<string, int>();

    public int GetPoolValue(string poolKey)
    {
        if (string.IsNullOrEmpty(poolKey)) return 0;
        return _poolValues.TryGetValue(poolKey, out var v) ? v : 0;
    }

    public int AddToPool(string poolKey, int amount, int poolMax)
    {
        if (string.IsNullOrEmpty(poolKey) || amount <= 0) return 0;
        int current = GetPoolValue(poolKey);
        int room = poolMax > 0 ? poolMax - current : amount;
        int actual = (room < amount) ? room : amount;
        if (actual <= 0) return 0;
        _poolValues[poolKey] = current + actual;
        return actual;
    }

    public void Reset() => _poolValues.Clear();
}
