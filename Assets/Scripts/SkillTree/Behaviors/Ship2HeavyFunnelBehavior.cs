using UnityEngine;

/// <summary>
/// Ship 2 — Big Skill 3.
/// Pressing the heavy-shot button fires a 6-bullet funnel of heavy tracking
/// bullets in a horizontal spread. Each bullet keeps its homing + explosion
/// behaviour; only the spawn count and spread change. Cooldown is unchanged
/// from the base heavy shot.
///
/// Implementation: simply configures the weapon's funnel parameters at Awake
/// and reverts on destroy. All actual spawning logic lives in
/// <see cref="TrackingProjectileWeapon.TryFireHeavyShot"/>.
/// </summary>
[DisallowMultipleComponent]
public class Ship2HeavyFunnelBehavior : MonoBehaviour
{
    [SerializeField] private int   bulletCount      = 6;
    [SerializeField] private float degreesPerBullet = 6f;

    private TrackingProjectileWeapon weapon;

    private void Awake()
    {
        weapon = GetComponentInChildren<TrackingProjectileWeapon>(true);
        if (weapon == null)
        {
            Debug.LogWarning("[Ship2HeavyFunnel] No TrackingProjectileWeapon — disabling.");
            enabled = false;
            return;
        }

        weapon.SetHeavyFunnelMode(bulletCount, degreesPerBullet);
    }

    private void OnDestroy()
    {
        if (weapon != null) weapon.SetHeavyFunnelMode(1, 0f);
    }
}
