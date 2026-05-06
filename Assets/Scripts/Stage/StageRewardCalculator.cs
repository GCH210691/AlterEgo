using UnityEngine;

/// <summary>
/// Pure functions that turn run stats + stage definition into stars and coin reward.
///
/// Star formula: 1 (clear) + (1 if no-damage threshold met) + (1 if boss-time threshold met).
/// Capped at 3, minimum 1 on a clear (0 if not cleared).
///
/// Coin formula: <c>baseReward × starMultiplier[stars]</c>. No first-clear bonus.
/// </summary>
public static class StageRewardCalculator
{
    // Multipliers for 0★, 1★, 2★, 3★. Index = star count.
    public static readonly float[] StarMultipliers = { 0f, 1f, 1.5f, 2f };

    public static int CalculateStars(in StageRunStatsSnapshot stats, StageStarThresholds thresholds)
    {
        if (!stats.cleared) return 0;

        int stars = 1; // clear

        if (stats.damageTaken <= thresholds.noDamageStarMaxDamage)
            stars++;

        if (stats.bossDurationSec > 0f && stats.bossDurationSec <= thresholds.speedStarMaxBossSeconds)
            stars++;

        return Mathf.Clamp(stars, 0, 3);
    }

    public static int CalculateCoinReward(int baseReward, int stars)
    {
        if (baseReward <= 0 || stars <= 0) return 0;
        int idx = Mathf.Clamp(stars, 0, StarMultipliers.Length - 1);
        return Mathf.RoundToInt(baseReward * StarMultipliers[idx]);
    }

    /// <summary>Convenience: stars + coin in one call.</summary>
    public static (int stars, int coin) CalculateAll(in StageRunStatsSnapshot stats, StageDefinition def)
    {
        if (def == null) return (0, 0);
        int s = CalculateStars(stats, def.starThresholds);
        int c = CalculateCoinReward(def.coinReward, s);
        return (s, c);
    }
}
