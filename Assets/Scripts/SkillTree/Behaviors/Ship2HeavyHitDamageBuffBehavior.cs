using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Ship 2 — Big Skill 2.
/// When the heavy bullet damages anything (normal enemy OR boss part), all of
/// the player's weapons get +<see cref="fraction"/> damage for
/// <see cref="duration"/> seconds. Re-hitting refreshes the timer; the buff
/// itself does not stack.
///
/// Implementation mirrors <see cref="KillFireRateBuffBehavior"/> but for
/// damage. Each weapon type has its own snapshot/restore strategy:
///
///  • <see cref="LaserWeapon"/>             — direct damage int.
///  • <see cref="TrackingProjectileWeapon"/>— two ints (normal + heavy).
///  • <see cref="ProjectileWeapon"/>        — uses an additive
///        <c>percentAtkBonus</c> accumulator that the weapon applies at spawn
///        time. We add <see cref="fraction"/> on apply and subtract on remove.
/// </summary>
[DisallowMultipleComponent]
public class Ship2HeavyHitDamageBuffBehavior : MonoBehaviour
{
    [SerializeField] private float fraction = 0.30f; // +30%
    [SerializeField] private float duration = 5f;

    private struct Snapshot
    {
        public LaserWeapon              laser;
        public ProjectileWeapon         projectile;
        public TrackingProjectileWeapon tracking;

        // Saved baselines for snapshot weapons.
        public int   laserDmg;
        public int   trackingDmg;
        public int   trackingHeavyDmg;
        public float projectilePercentBase;
    }

    private readonly List<Snapshot> snapshots = new List<Snapshot>();
    private bool  buffActive;
    private float buffEndsAt;

    private System.Action<HeavyTrackingBullet, DamageableTarget> onVictimRef;

    private void Awake()
    {
        foreach (var w in GetComponentsInChildren<LaserWeapon>(true))
            snapshots.Add(new Snapshot { laser = w });
        foreach (var w in GetComponentsInChildren<TrackingProjectileWeapon>(true))
            snapshots.Add(new Snapshot { tracking = w });
        foreach (var w in GetComponentsInChildren<ProjectileWeapon>(true))
            snapshots.Add(new Snapshot { projectile = w });

        if (snapshots.Count == 0)
        {
            Debug.LogWarning("[Ship2HeavyHitDamageBuff] No weapons — disabling.");
            enabled = false;
            return;
        }

        onVictimRef = HandleVictimHit;
        HeavyTrackingBullet.OnVictimHit += onVictimRef;
    }

    private void OnDestroy()
    {
        if (onVictimRef != null) HeavyTrackingBullet.OnVictimHit -= onVictimRef;
        if (buffActive) RemoveBuff();
    }

    private void Update()
    {
        if (buffActive && Time.time >= buffEndsAt) RemoveBuff();
    }

    private void HandleVictimHit(HeavyTrackingBullet bullet, DamageableTarget victim)
    {
        // Fires once per victim per explosion. Refresh timer on every hit.
        buffEndsAt = Time.time + duration;
        if (!buffActive) ApplyBuff();
    }

    private void ApplyBuff()
    {
        float scale = 1f + Mathf.Max(0f, fraction);
        for (int i = 0; i < snapshots.Count; i++)
        {
            var s = snapshots[i];

            if (s.laser != null)
            {
                s.laserDmg = s.laser.GetDamage();
                s.laser.SetDamage(Mathf.RoundToInt(s.laserDmg * scale));
            }
            else if (s.tracking != null)
            {
                s.trackingDmg      = s.tracking.GetDamage();
                s.trackingHeavyDmg = s.tracking.GetHeavyShotDamage();
                s.tracking.SetDamage(Mathf.RoundToInt(s.trackingDmg * scale));
                s.tracking.SetHeavyShotDamage(Mathf.RoundToInt(s.trackingHeavyDmg * scale));
            }
            else if (s.projectile != null)
            {
                s.projectilePercentBase = s.projectile.GetPercentAtkBonus();
                s.projectile.SetPercentAtkBonus(s.projectilePercentBase + fraction);
            }

            snapshots[i] = s;
        }
        buffActive = true;
    }

    private void RemoveBuff()
    {
        for (int i = 0; i < snapshots.Count; i++)
        {
            var s = snapshots[i];
            if (s.laser != null)
                s.laser.SetDamage(s.laserDmg);
            else if (s.tracking != null)
            {
                s.tracking.SetDamage(s.trackingDmg);
                s.tracking.SetHeavyShotDamage(s.trackingHeavyDmg);
            }
            else if (s.projectile != null)
                s.projectile.SetPercentAtkBonus(s.projectilePercentBase);
        }
        buffActive = false;
    }
}
