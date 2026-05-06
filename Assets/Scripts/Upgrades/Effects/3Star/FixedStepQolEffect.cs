using UnityEngine;

/// <summary>
/// 3★ effect — fixed step per pick. One asset per QoL target.
/// Compatibility & step values per spec:
///   Hitbox          -1% per pick, max 30%   (universal)
///   BulletCount     +1 per pick,  max 20    (bullet-weapon ships only)
///   LaserRadius     +2% per pick, max 30%   (laser-weapon ships only)
///   SkillCD         -5% per pick, max 50%   (universal — all ships have EMP cd)
///   IFrame          +2% per pick, max 10%   (universal — dodge i-frame)
///   ParryDuration   +2% per pick, max 20%   (universal)
/// </summary>
[CreateAssetMenu(
    fileName = "FixedStepQolEffect",
    menuName = "AlterEgo/Upgrades/3★ Fixed-Step QoL",
    order = 20)]
public class FixedStepQolEffect : UpgradeEffect
{
    public enum QolTarget
    {
        Hitbox,
        BulletCount,
        LaserRadius,
        SkillCooldown,
        IFrame,
        ParryDuration,
    }

    [Header("Target")]
    [SerializeField] private QolTarget target = QolTarget.Hitbox;

    [Header("Step (per pick)")]
    [Tooltip("How many units this single pick adds to the pool. " +
             "Percentages stored as integer 1..N (e.g. 2 = +2%). BulletCount uses raw count.")]
    [SerializeField] private int stepPerPick = 1;

    [Header("Pool Cap")]
    [SerializeField] private int poolMax = 30;

    public QolTarget Target => target;
    public int StepPerPick => stepPerPick;

    public override string PoolKey => target switch
    {
        QolTarget.Hitbox        => "hitbox_3star",
        QolTarget.BulletCount   => "bulletcount_3star",
        QolTarget.LaserRadius   => "laserradius_3star",
        QolTarget.SkillCooldown => "skillcd_3star",
        QolTarget.IFrame        => "iframe_3star",
        QolTarget.ParryDuration => "parryduration_3star",
        _ => string.Empty,
    };

    public override int PoolMax => poolMax;

    public override bool IsCompatible(ShipLoadout loadout)
    {
        if (loadout == null) return false;
        return target switch
        {
            QolTarget.BulletCount => loadout.HasBulletWeapon,
            QolTarget.LaserRadius => loadout.HasLaserWeapon,
            _ => true,
        };
    }

    public override void Pick(ShipLoadout loadout, RunUpgradeState state)
    {
        if (loadout == null) return;

        int actual = (state != null)
            ? state.AddToPool(PoolKey, stepPerPick, PoolMax)
            : stepPerPick;

        if (actual <= 0) return;

        switch (target)
        {
            case QolTarget.Hitbox:        loadout.AddHitboxReduction(actual / 100f); break;
            case QolTarget.BulletCount:   loadout.AddBulletCount(actual); break;
            case QolTarget.LaserRadius:   loadout.AddLaserRadius(actual / 100f); break;
            case QolTarget.SkillCooldown: loadout.AddSkillCdReduction(actual / 100f); break;
            case QolTarget.IFrame:        loadout.AddIFrameBonus(actual / 100f); break;
            case QolTarget.ParryDuration: loadout.AddParryDurationBonus(actual / 100f); break;
        }
    }

    public override string GetPreviewText()
    {
        return target switch
        {
            QolTarget.Hitbox        => $"-{stepPerPick}% Hitbox",
            QolTarget.BulletCount   => $"+{stepPerPick} Bullet",
            QolTarget.LaserRadius   => $"+{stepPerPick}% Laser Radius",
            QolTarget.SkillCooldown => $"-{stepPerPick}% Skill CD",
            QolTarget.IFrame        => $"+{stepPerPick}% Dodge i-Frame",
            QolTarget.ParryDuration => $"+{stepPerPick}% Parry Duration",
            _ => Description,
        };
    }
}
