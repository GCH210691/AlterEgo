using System;
using UnityEngine;

/// <summary>
/// Ship 2 — Big Skill 1.
/// While owned: the heavy bullet's blast radius is doubled, every normal enemy
/// caught in the explosion is immobilized for <see cref="immobilizeSeconds"/>,
/// and boss-like targets take +20% damage from the heavy bullet (but are NOT
/// immobilized — bosses are immune to CC).
///
/// Implementation
/// ──────────────
/// • Hooks into <see cref="HeavyTrackingBullet.DamageModifier"/> to scale
///   damage on boss-like victims only.
/// • Hooks into <see cref="HeavyTrackingBullet.OnVictimHit"/> to call
///   <see cref="EnemyImmobilizer.Freeze"/> on non-boss victims.
/// • Calls <see cref="TrackingProjectileWeapon.MultiplyBlastRadius"/> at start
///   and undoes it on destroy so the change is reversible (e.g. if the node
///   is later removed mid-game by a respec system).
///
/// Does NOT enumerate enemies itself — the bullet drives every event, which
/// keeps this script identical for all current and future enemy types.
/// </summary>
[DisallowMultipleComponent]
public class Ship2HeavyExplodeImmobilizeBehavior : MonoBehaviour
{
    [SerializeField] private float radiusMultiplier   = 2f;
    [SerializeField] private float bossDamageBonus    = 0.20f;   // +20%
    [SerializeField] private float immobilizeSeconds  = 2f;

    private TrackingProjectileWeapon weapon;
    private bool radiusApplied;

    private Func<DamageableTarget, int, int>          damageModRef;
    private Action<HeavyTrackingBullet, DamageableTarget> onVictimRef;

    private void Awake()
    {
        weapon = GetComponentInChildren<TrackingProjectileWeapon>(true);
        if (weapon == null)
        {
            Debug.LogWarning("[Ship2HeavyExplodeImmobilize] No TrackingProjectileWeapon — disabling.");
            enabled = false;
            return;
        }

        weapon.MultiplyBlastRadius(radiusMultiplier);
        radiusApplied = true;

        damageModRef = ApplyDamageMod;
        onVictimRef  = HandleVictimHit;

        HeavyTrackingBullet.DamageModifier += damageModRef;
        HeavyTrackingBullet.OnVictimHit    += onVictimRef;
    }

    private void OnDestroy()
    {
        if (damageModRef != null) HeavyTrackingBullet.DamageModifier -= damageModRef;
        if (onVictimRef  != null) HeavyTrackingBullet.OnVictimHit    -= onVictimRef;

        if (radiusApplied && weapon != null)
            weapon.MultiplyBlastRadius(1f / radiusMultiplier);
    }

    private int ApplyDamageMod(DamageableTarget victim, int baseDamage)
    {
        if (victim == null || !victim.IsBossLike) return baseDamage;
        return Mathf.Max(1, Mathf.RoundToInt(baseDamage * (1f + bossDamageBonus)));
    }

    private void HandleVictimHit(HeavyTrackingBullet bullet, DamageableTarget victim)
    {
        if (victim == null || victim.IsDead || victim.IsBossLike) return;

        // Reach for the immobilizer on the same GameObject (or up the parent
        // chain so child colliders work too). Missing component = enemy not
        // wired yet; just no-op.
        var immo = victim.GetComponentInParent<EnemyImmobilizer>();
        if (immo != null) immo.Freeze(immobilizeSeconds);
    }
}
