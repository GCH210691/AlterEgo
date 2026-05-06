using UnityEngine;

/// <summary>
/// Ship 2 (Phantom) loadout. Skill 1 = fire-rate boost, Skill 2 = heavy tracking shot.
/// Continuous fire is implemented here (calls TryFire on the tracking weapon every frame while
/// held) because <see cref="TrackingProjectileWeapon"/> doesn't carry its own fire loop.
/// </summary>
public class Ship2Loadout : ShipLoadout
{
    [SerializeField] private TrackingProjectileWeapon trackingWeapon;
    [SerializeField] private FireRateBoostSkill fireRateBoost;

    public override string Skill1Label => "BOOST";
    public override string Skill2Label => "HEAVY";
    public override bool ShowAmmoDisplay => false;

    // Ship 2 fires tracking projectiles (bullet-type). No laser.
    public override bool HasBulletWeapon => true;
    public override bool HasLaserWeapon => false;

    private void Awake()
    {
        if (trackingWeapon == null) trackingWeapon = GetComponent<TrackingProjectileWeapon>();
        if (fireRateBoost == null)  fireRateBoost  = GetComponent<FireRateBoostSkill>();
    }

    protected override void FireOnce()
    {
        if (trackingWeapon != null) trackingWeapon.TryFire();
    }

    public override bool TrySkill1()
    {
        if (fireRateBoost == null) return false;
        fireRateBoost.TryUseFireRateBoost();
        return true;
    }

    public override bool TrySkill2()
    {
        if (trackingWeapon == null) return false;
        return trackingWeapon.TryFireHeavyShot();
    }

    public override void BindHud(TMPro.TMP_Text skill1, TMPro.TMP_Text skill2, GameObject ammoDisplayObj)
    {
        base.BindHud(skill1, skill2, ammoDisplayObj);
        // Hand the labels to the skill scripts so they can drive cooldown text directly.
        if (fireRateBoost != null && skill1LabelText != null)
            fireRateBoost.SetCooldownDisplay(skill1LabelText);
        if (trackingWeapon != null && skill2LabelText != null)
            trackingWeapon.SetHeavyShotCooldownDisplay(skill2LabelText);
    }

    // ── Run-pick buff overrides (Ship 2 has only the tracking weapon) ──────

    public override void AddFlatAtk(int amount)
    {
        if (trackingWeapon != null) trackingWeapon.AddFlatAtk(amount);
    }

    public override void AddPercentAtk(float fraction)
    {
        if (trackingWeapon != null) trackingWeapon.AddPercentAtk(fraction);
    }

    public override void AddPercentFireRate(float fraction)
    {
        if (trackingWeapon != null) trackingWeapon.AddPercentFireRate(fraction);
    }
}
