using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Big skill: "Killing Spree" — on any enemy/boss-part kill, gain a temporary
/// fire-rate buff for <see cref="duration"/> seconds. Re-killing refreshes the
/// timer; the buff itself does not stack.
///
/// Implementation: snapshots every owned weapon's <c>fireCooldown</c> when the
/// buff first activates, then scales it down by <c>(1 + fraction)</c>. On
/// expiry, restores the snapshot. Subsequent kills only refresh the timer.
/// </summary>
[DisallowMultipleComponent]
public class KillFireRateBuffBehavior : MonoBehaviour
{
    [SerializeField] private float fraction = 0.20f; // +20% fire rate
    [SerializeField] private float duration = 5f;

    private struct WeaponSnapshot
    {
        public LaserWeapon            laser;
        public ProjectileWeapon       projectile;
        public TrackingProjectileWeapon tracking;
        public float baseCooldown;
    }

    private readonly List<WeaponSnapshot> snapshots = new List<WeaponSnapshot>();
    private bool  buffActive;
    private float buffEndsAt;

    private void Awake()
    {
        // Collect every weapon on or under the ship root.
        foreach (var w in GetComponentsInChildren<LaserWeapon>(true))
            snapshots.Add(new WeaponSnapshot { laser = w });
        foreach (var w in GetComponentsInChildren<ProjectileWeapon>(true))
            snapshots.Add(new WeaponSnapshot { projectile = w });
        foreach (var w in GetComponentsInChildren<TrackingProjectileWeapon>(true))
            snapshots.Add(new WeaponSnapshot { tracking = w });

        if (snapshots.Count == 0)
        {
            Debug.LogWarning("[KillFireRateBuffBehavior] No weapons found under ship — disabling.");
            enabled = false;
            return;
        }

        DamageableTarget.OnAnyDied += HandleAnyDied;
    }

    private void OnDestroy()
    {
        DamageableTarget.OnAnyDied -= HandleAnyDied;
        if (buffActive) RemoveBuff();
    }

    private void Update()
    {
        if (buffActive && Time.time >= buffEndsAt)
            RemoveBuff();
    }

    private void HandleAnyDied(DamageableTarget _)
    {
        buffEndsAt = Time.time + duration;
        if (!buffActive) ApplyBuff();
    }

    private void ApplyBuff()
    {
        float scale = 1f + Mathf.Max(0f, fraction);
        for (int i = 0; i < snapshots.Count; i++)
        {
            var s = snapshots[i];
            float cd = GetCd(in s);
            s.baseCooldown = cd;
            SetCd(in s, cd / scale);
            snapshots[i] = s;
        }
        buffActive = true;
    }

    private void RemoveBuff()
    {
        for (int i = 0; i < snapshots.Count; i++)
        {
            var s = snapshots[i];
            SetCd(in s, s.baseCooldown);
        }
        buffActive = false;
    }

    private static float GetCd(in WeaponSnapshot s)
    {
        if (s.laser      != null) return s.laser.GetFireCooldown();
        if (s.projectile != null) return s.projectile.GetFireCooldown();
        if (s.tracking   != null) return s.tracking.GetFireCooldown();
        return 0f;
    }

    private static void SetCd(in WeaponSnapshot s, float v)
    {
        if (s.laser      != null) s.laser.SetFireCooldown(v);
        if (s.projectile != null) s.projectile.SetFireCooldown(v);
        if (s.tracking   != null) s.tracking.SetFireCooldown(v);
    }
}
