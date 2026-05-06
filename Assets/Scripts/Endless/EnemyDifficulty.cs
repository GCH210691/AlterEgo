using UnityEngine;

/// <summary>
/// Global difficulty knob applied at <see cref="DamageableTarget.Awake"/> time.
/// Currently exposes a single per-wave HP bonus that's added to every spawned
/// enemy / boss part (since they all extend <see cref="DamageableTarget"/>).
///
/// Set by <see cref="EnemyWaveLoopSpawner"/> right before each wave's enemies
/// are instantiated, so newly-spawned enemies pick up the bonus on Awake.
/// Stage mode never touches this — it stays at 0 unless the endless spawner
/// is driving things.
///
/// Designed to be extended later (e.g. damage multiplier, speed multiplier)
/// without touching the per-target Awake code.
/// </summary>
public static class EnemyDifficulty
{
    /// <summary>
    /// Flat HP added to every <see cref="DamageableTarget"/> at Awake. Reset
    /// to 0 outside endless mode.
    /// </summary>
    public static int WaveHpBonus { get; private set; }

    public static void SetWaveHpBonus(int bonus)
    {
        WaveHpBonus = Mathf.Max(0, bonus);
    }

    public static void Reset()
    {
        WaveHpBonus = 0;
    }
}
