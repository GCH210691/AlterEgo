using UnityEngine;

/// <summary>
/// Ship 1 (Vanguard) loadout. The two "skill" buttons are weapon-swap shortcuts:
/// Skill 1 = switch to laser, Skill 2 = switch to bullets. Continuous fire is delegated to
/// <see cref="PlayerWeaponManager"/>, which already runs its own per-frame fire loop.
/// </summary>
public class Ship1Loadout : ShipLoadout
{
    [SerializeField] private PlayerWeaponManager weaponManager;

    public override string Skill1Label => "LASER";
    public override string Skill2Label => "BULLET";
    public override bool ShowAmmoDisplay => true;

    // Ship 1 owns both weapon types — both QoL families are compatible.
    public override bool HasBulletWeapon => true;
    public override bool HasLaserWeapon => true;

    private void Awake()
    {
        if (weaponManager == null) weaponManager = GetComponent<PlayerWeaponManager>();
    }

    /// <summary>
    /// Override the base latch — the weapon manager has its own continuous fire loop, so we just
    /// delegate. This avoids double-firing (one tick from base.Update + one from manager.Update).
    /// </summary>
    public override void SetFiring(bool value)
    {
        isFiring = value; // kept in sync for any base logic that reads it
        if (weaponManager != null) weaponManager.SetFiring(value);
    }

    /// <summary>Manual single shot — only used if a caller bypasses SetFiring (rare).</summary>
    protected override void FireOnce()
    {
        if (weaponManager != null) weaponManager.ShootOnce();
    }

    protected override void Update()
    {
        // Intentionally NOT calling base.Update() — weapon manager owns the fire loop.
    }

    public override bool TrySkill1()
    {
        if (weaponManager == null) return false;
        weaponManager.SwitchToLaser();
        // Reassert label in case it was driven by some other UI state.
        if (skill1LabelText != null) skill1LabelText.text = Skill1Label;
        return true;
    }

    public override bool TrySkill2()
    {
        if (weaponManager == null) return false;
        weaponManager.SwitchToProjectile();
        if (skill2LabelText != null) skill2LabelText.text = Skill2Label;
        return true;
    }

    public override void ApplyDefaultLoadout()
    {
        if (weaponManager != null) weaponManager.SwitchTo(GameSession.SelectedWeapon);
    }

    // ── Run-pick buff overrides (fan out to PlayerWeaponManager) ───────────

    public override void AddFlatAtk(int amount)
    {
        if (weaponManager != null) weaponManager.AddFlatAtk(amount);
    }

    public override void AddPercentAtk(float fraction)
    {
        if (weaponManager != null) weaponManager.AddPercentAtk(fraction);
    }

    public override void AddPercentFireRate(float fraction)
    {
        if (weaponManager != null) weaponManager.AddPercentFireRate(fraction);
    }
}
