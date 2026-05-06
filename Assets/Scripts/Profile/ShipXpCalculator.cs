using UnityEngine;

/// <summary>
/// Pure math for ship leveling. No state, no Unity references besides Mathf.
///
/// Curve: <c>xpForNext(L) = 500 * L</c>. Linear, easy to read in UI.
///   • L1 → L2 needs 500 xp
///   • L40 → L41 needs 20,000 xp
///   • L49 → L50 needs 24,500 xp
///   • Total xp from L1 to L50 ≈ 612,500
///
/// Stage reward (scales with the ship's CURRENT level so progression always
/// feels meaningful):
///   • 3 stars → 1.5 × xpForNext  (= +1 level + half of next bar)
///   • 2 stars → 1.0 × xpForNext  (= exactly +1 level on average)
///   • 1 star  → 0.5 × xpForNext
///   • 0 stars → 0
/// </summary>
public static class ShipXpCalculator
{
    public const int MaxLevel = 50;

    /// <summary>XP needed to advance from <paramref name="level"/> to level+1.</summary>
    public static int XpForNext(int level)
    {
        if (level < 1) level = 1;
        if (level >= MaxLevel) return 0; // capped — no more xp accepted
        return 500 * level;
    }

    /// <summary>
    /// Reward for completing a stage with <paramref name="stars"/> (0..3) at
    /// the given <paramref name="currentLevel"/>. Returns 0 at the cap.
    /// </summary>
    public static int RewardForStars(int stars, int currentLevel)
    {
        if (stars <= 0 || currentLevel >= MaxLevel) return 0;
        stars = Mathf.Clamp(stars, 0, 3);
        float multiplier = stars switch
        {
            3 => 1.5f,
            2 => 1.0f,
            1 => 0.5f,
            _ => 0f,
        };
        return Mathf.RoundToInt(XpForNext(currentLevel) * multiplier);
    }

    /// <summary>
    /// Apply <paramref name="xpToAdd"/> on top of (level, xpInLevel) and roll
    /// over level-ups until xp fits within the current bar (or we hit the cap).
    /// Returns the resulting (level, xpInLevel).
    /// </summary>
    public static (int level, int xp) ApplyXp(int level, int xpInLevel, int xpToAdd)
    {
        if (level < 1) level = 1;
        if (xpInLevel < 0) xpInLevel = 0;
        if (xpToAdd <= 0) return (level, xpInLevel);

        int total = xpInLevel + xpToAdd;
        while (level < MaxLevel)
        {
            int needed = XpForNext(level);
            if (total < needed) break;
            total -= needed;
            level++;
        }
        if (level >= MaxLevel) return (MaxLevel, 0); // cap: drop overflow
        return (level, total);
    }
}
