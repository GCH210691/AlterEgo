using UnityEngine;

public class PlayerWeaponManager : MonoBehaviour
{
    public enum WeaponType
    {
        Projectile,
        Laser,
        TrackingProjectile
    }

    [SerializeField] private ProjectileWeapon projectileWeapon;
    [SerializeField] private LaserWeapon laserWeapon;
    [SerializeField] private TrackingProjectileWeapon trackingProjectileWeapon;

    private WeaponType currentWeapon = WeaponType.Projectile;
    private bool isFiring = false;

    public ProjectileWeapon Projectile => projectileWeapon;
    public LaserWeapon Laser => laserWeapon;
    public TrackingProjectileWeapon TrackingProjectile => trackingProjectileWeapon;
    public WeaponType CurrentWeapon => currentWeapon;

    private void Update()
    {
        if (!isFiring)
            return;

        FireCurrentWeapon();
    }

    public void SetFiring(bool value)
    {
        isFiring = value;

        if (isFiring)
        {
            FireCurrentWeapon();
        }
    }

    public void ShootOnce()
    {
        FireCurrentWeapon();
    }

    public void SwitchToProjectile()
    {
        currentWeapon = WeaponType.Projectile;
    }

    public void SwitchToLaser()
    {
        currentWeapon = WeaponType.Laser;
    }

    public void SwitchToTrackingProjectile()
    {
        currentWeapon = WeaponType.TrackingProjectile;
    }

    public void SwitchTo(WeaponType type)
    {
        currentWeapon = type;
    }

    /// <summary>Returns the fire cooldown of whichever weapon is currently active.</summary>
    public float GetCurrentFireCooldown()
    {
        switch (currentWeapon)
        {
            case WeaponType.Projectile:         return projectileWeapon         != null ? projectileWeapon.GetFireCooldown()         : 0f;
            case WeaponType.Laser:              return laserWeapon              != null ? laserWeapon.GetFireCooldown()              : 0f;
            case WeaponType.TrackingProjectile: return trackingProjectileWeapon != null ? trackingProjectileWeapon.GetFireCooldown() : 0f;
            default: return 0f;
        }
    }

    /// <summary>Sets the fire cooldown on whichever weapon is currently active.</summary>
    public void SetCurrentFireCooldown(float value)
    {
        switch (currentWeapon)
        {
            case WeaponType.Projectile:         if (projectileWeapon         != null) projectileWeapon.SetFireCooldown(value);         break;
            case WeaponType.Laser:              if (laserWeapon              != null) laserWeapon.SetFireCooldown(value);              break;
            case WeaponType.TrackingProjectile: if (trackingProjectileWeapon != null) trackingProjectileWeapon.SetFireCooldown(value); break;
        }
    }

    // ── Run-pick buff fan-out ──────────────────────────────────────────────
    // Each method applies the buff to every weapon this manager owns, regardless
    // of which is currently equipped — buffs persist when the player swaps.

    public void AddFlatAtk(int amount)
    {
        if (projectileWeapon         != null) projectileWeapon.AddFlatAtk(amount);
        if (laserWeapon              != null) laserWeapon.AddFlatAtk(amount);
        if (trackingProjectileWeapon != null) trackingProjectileWeapon.AddFlatAtk(amount);
    }

    public void AddPercentAtk(float fraction)
    {
        if (projectileWeapon         != null) projectileWeapon.AddPercentAtk(fraction);
        if (laserWeapon              != null) laserWeapon.AddPercentAtk(fraction);
        if (trackingProjectileWeapon != null) trackingProjectileWeapon.AddPercentAtk(fraction);
    }

    public void AddPercentFireRate(float fraction)
    {
        if (projectileWeapon         != null) projectileWeapon.AddPercentFireRate(fraction);
        if (laserWeapon              != null) laserWeapon.AddPercentFireRate(fraction);
        if (trackingProjectileWeapon != null) trackingProjectileWeapon.AddPercentFireRate(fraction);
    }

    private void FireCurrentWeapon()
    {
        switch (currentWeapon)
        {
            case WeaponType.Projectile:
                if (projectileWeapon != null) projectileWeapon.TryFire();
                break;
            case WeaponType.Laser:
                if (laserWeapon != null) laserWeapon.TryFire();
                break;
            case WeaponType.TrackingProjectile:
                if (trackingProjectileWeapon != null) trackingProjectileWeapon.TryFire();
                break;
        }
    }
}