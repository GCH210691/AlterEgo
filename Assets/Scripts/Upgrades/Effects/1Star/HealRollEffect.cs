using UnityEngine;

/// <summary>
/// 1★ effect — rolls 5–20 HP per pick and heals the player instantly.
/// Uncapped (no pool tracking) — can appear infinitely.
/// </summary>
[CreateAssetMenu(
    fileName = "HealRollEffect",
    menuName = "AlterEgo/Upgrades/1★ Heal Roll",
    order = 2)]
public class HealRollEffect : UpgradeEffect
{
    [Header("Roll Range")]
    [SerializeField] private int minRoll = 5;
    [SerializeField] private int maxRoll = 20;

    public override string PoolKey => string.Empty;   // uncapped
    public override int PoolMax => 0;

    public override bool IsCompatible(ShipLoadout loadout) => true;

    public override void Pick(ShipLoadout loadout, RunUpgradeState state)
    {
        if (loadout == null) return;
        int rolled = Random.Range(minRoll, maxRoll + 1);
        loadout.HealHp(rolled);
    }

    public override string GetPreviewText() => $"Heal {minRoll}–{maxRoll} HP";
}
