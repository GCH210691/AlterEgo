using UnityEngine;

/// <summary>
/// Big skill: "Magazine Surge" — killing an enemy with the laser fully refills
/// the laser's magazine.
///
/// Spawned by <see cref="SkillTreeRunner"/> on the ship root when the
/// <c>BigLaserKillRefill</c> node is unlocked. Listens to
/// <see cref="LaserWeapon.OnEnemyDamaged"/> and attaches a one-shot
/// <see cref="DamageableTarget.Died"/> handler to react on kill.
/// </summary>
[DisallowMultipleComponent]
public class LaserKillAmmoRefillBehavior : MonoBehaviour
{
    private LaserWeapon laser;

    private void Awake()
    {
        laser = GetComponentInChildren<LaserWeapon>(true);
        if (laser == null)
        {
            Debug.LogWarning("[LaserKillAmmoRefillBehavior] No LaserWeapon found under this ship — disabling.");
            enabled = false;
            return;
        }
        laser.OnEnemyDamaged += HandleEnemyDamaged;
    }

    private void OnDestroy()
    {
        if (laser != null) laser.OnEnemyDamaged -= HandleEnemyDamaged;
    }

    private void HandleEnemyDamaged(DamageableTarget target)
    {
        if (target == null) return;

        // One-shot subscription: if the target dies before any other event,
        // refill ammo and detach. If the target lives, the listener stays
        // attached to that target until it dies later (still triggers a refill
        // when it eventually dies — desired behavior since the player did chip
        // away the kill with the laser).
        System.Action<DamageableTarget> handler = null;
        handler = (t) =>
        {
            t.Died -= handler;
            if (laser != null) laser.AddAmmo(laser.GetMaxAmmo()); // refill to full
        };
        target.Died += handler;
    }
}
