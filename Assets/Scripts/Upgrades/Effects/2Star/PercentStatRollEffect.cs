using UnityEngine;

/// <summary>
/// 2★ effect — rolls a percentage in [minPct..maxPct] and applies it to a stat.
/// One asset per stat target. Pool key auto-derived from target → cap 100% each.
///
/// Stats: HP, ATK, FireRate, MoveSpeed (each is its own pool).
/// </summary>
[CreateAssetMenu(
    fileName = "PercentStatRollEffect",
    menuName = "AlterEgo/Upgrades/2★ Percent Stat Roll",
    order = 10)]
public class PercentStatRollEffect : UpgradeEffect
{
    public enum StatTarget { Hp, Atk, FireRate, MoveSpeed }

    [Header("Target")]
    [SerializeField] private StatTarget target = StatTarget.Hp;

    [Header("Roll Range (percent)")]
    [SerializeField] private int minPct = 2;
    [SerializeField] private int maxPct = 10;

    [Header("Pool Cap (percent)")]
    [SerializeField] private int poolMax = 100;

    public StatTarget Target => target;

    public override string PoolKey => target switch
    {
        StatTarget.Hp        => "hp_pct_2star",
        StatTarget.Atk       => "atk_pct_2star",
        StatTarget.FireRate  => "firerate_pct_2star",
        StatTarget.MoveSpeed => "movespeed_pct_2star",
        _ => string.Empty,
    };

    public override int PoolMax => poolMax;

    public override bool IsCompatible(ShipLoadout loadout) => true;

    public override void Pick(ShipLoadout loadout, RunUpgradeState state)
    {
        if (loadout == null) return;

        int rolled = Random.Range(minPct, maxPct + 1);
        int actual = (state != null)
            ? state.AddToPool(PoolKey, rolled, PoolMax)
            : rolled;

        if (actual <= 0) return;

        float frac = actual / 100f;
        switch (target)
        {
            case StatTarget.Hp:        loadout.AddPercentHp(frac); break;
            case StatTarget.Atk:       loadout.AddPercentAtk(frac); break;
            case StatTarget.FireRate:  loadout.AddPercentFireRate(frac); break;
            case StatTarget.MoveSpeed: loadout.AddPercentMoveSpeed(frac); break;
        }
    }

    public override string GetPreviewText() => $"+{minPct}–{maxPct}% {target}";
}
