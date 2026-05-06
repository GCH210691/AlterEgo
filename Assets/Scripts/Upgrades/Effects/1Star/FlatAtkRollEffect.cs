using UnityEngine;

/// <summary>
/// 1★ effect — rolls 1–5 flat ATK per pick. Pool "atk_flat_1star", cap 100.
/// </summary>
[CreateAssetMenu(
    fileName = "FlatAtkRollEffect",
    menuName = "AlterEgo/Upgrades/1★ Flat ATK Roll",
    order = 1)]
public class FlatAtkRollEffect : UpgradeEffect
{
    [Header("Roll Range")]
    [SerializeField] private int minRoll = 1;
    [SerializeField] private int maxRoll = 5;

    [Header("Pool")]
    [SerializeField] private string poolKey = "atk_flat_1star";
    [SerializeField] private int poolMax = 100;

    public override string PoolKey => poolKey;
    public override int PoolMax => poolMax;

    public override bool IsCompatible(ShipLoadout loadout) => true;

    public override void Pick(ShipLoadout loadout, RunUpgradeState state)
    {
        if (loadout == null) return;

        int rolled = Random.Range(minRoll, maxRoll + 1);
        int actual = (state != null)
            ? state.AddToPool(PoolKey, rolled, PoolMax)
            : rolled;

        if (actual <= 0) return;

        loadout.AddFlatAtk(actual);
    }

    public override string GetPreviewText() => $"+{minRoll}–{maxRoll} ATK";
}
