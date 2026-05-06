using UnityEngine;

/// <summary>
/// 3★ effect — heal player to full HP. Instant, uncapped, no pool tracking.
/// </summary>
[CreateAssetMenu(
    fileName = "HealFullEffect",
    menuName = "AlterEgo/Upgrades/3★ Heal Full",
    order = 21)]
public class HealFullEffect : UpgradeEffect
{
    public override string PoolKey => string.Empty;
    public override int PoolMax => 0;

    public override bool IsCompatible(ShipLoadout loadout) => true;

    public override void Pick(ShipLoadout loadout, RunUpgradeState state)
    {
        if (loadout == null) return;
        loadout.HealFull();
    }

    public override string GetPreviewText() => "Heal to Full HP";
}
