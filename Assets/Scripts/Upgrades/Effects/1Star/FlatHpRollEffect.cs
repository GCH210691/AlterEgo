using UnityEngine;

/// <summary>
/// 1★ effect — rolls an integer in [minRoll..maxRoll] per pick and adds it
/// flat to PlayerHealth.maxHP. Tracked in pool "hp_flat_1star" (cap 100).
/// One asset can be authored per stat type later — this concrete one is HP.
///
/// Validates: rarity tagging, rolled-value pattern, pool gating, pool clamp.
/// </summary>
[CreateAssetMenu(
    fileName = "FlatHpRollEffect",
    menuName = "AlterEgo/Upgrades/1★ Flat HP Roll",
    order = 0)]
public class FlatHpRollEffect : UpgradeEffect
{
    [Header("Roll Range")]
    [SerializeField] private int minRoll = 1;
    [SerializeField] private int maxRoll = 5;

    [Header("Pool")]
    [SerializeField] private string poolKey = "hp_flat_1star";
    [SerializeField] private int poolMax = 100;

    [Header("Application")]
    [Tooltip("If true, current HP is also healed by the same amount when applied.")]
    [SerializeField] private bool alsoHeal = true;

    public override string PoolKey => poolKey;
    public override int PoolMax => poolMax;

    public override bool IsCompatible(ShipLoadout loadout) => true;

    public override void Pick(ShipLoadout loadout, RunUpgradeState state)
    {
        if (loadout == null) return;

        int rolled = Random.Range(minRoll, maxRoll + 1); // inclusive
        int actual = (state != null)
            ? state.AddToPool(PoolKey, rolled, PoolMax)
            : rolled;

        if (actual <= 0) return;

        var health = loadout.GetComponentInParent<PlayerHealth>();
        if (health == null)
            health = loadout.GetComponentInChildren<PlayerHealth>();

        if (health == null)
        {
            Debug.LogWarning($"[FlatHpRollEffect] No PlayerHealth found near loadout '{loadout.name}'.");
            return;
        }

        health.IncreaseMaxHP(actual, alsoHeal);
    }

    public override string GetPreviewText()
    {
        return $"+{minRoll}–{maxRoll} Max HP";
    }
}
