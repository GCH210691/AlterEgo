using TMPro;
using UnityEngine;

/// <summary>
/// Single point of contact between gameplay UI / bootstrap and a ship's unique abilities.
/// Each ship prefab attaches one concrete subclass (e.g. <see cref="Ship1Loadout"/>,
/// <see cref="Ship2Loadout"/>). Bootstrap and HoldFireButton talk to this base type only,
/// so adding a new ship doesn't require touching either of them — only writing a new subclass.
///
/// Responsibilities:
///   * Primary fire: continuous-fire while the fire button is held (<see cref="SetFiring"/>).
///   * Two ship-specific skills (<see cref="TrySkill1"/>, <see cref="TrySkill2"/>).
///   * UI hookup: skill button labels, cooldown displays, optional ammo readout.
///   * Apply any pre-selected loadout from the menu (e.g. Ship 1's default weapon).
///
/// Universal abilities (Dash, Parry, EMP/Shield) intentionally stay outside this base — they
/// already have shared components and bootstrap wires them generically.
/// </summary>
public abstract class ShipLoadout : MonoBehaviour
{
    /// <summary>Label shown on the Skill 1 UI button (also the default text when not on cooldown).</summary>
    public abstract string Skill1Label { get; }

    /// <summary>Label shown on the Skill 2 UI button (also the default text when not on cooldown).</summary>
    public abstract string Skill2Label { get; }

    /// <summary>True if the bootstrap should show the ammunition readout (Ship 1's laser uses it).</summary>
    public abstract bool ShowAmmoDisplay { get; }

    // Cached UI references handed in by bootstrap. Subclasses may use these to drive cooldown text, etc.
    protected TMP_Text skill1LabelText;
    protected TMP_Text skill2LabelText;
    protected GameObject ammoDisplay;

    protected bool isFiring;

    /// <summary>
    /// Called by <see cref="HoldFireButton"/>. Default implementation latches an isFiring flag and
    /// the base class's <see cref="Update"/> calls <see cref="FireOnce"/> each frame while held.
    /// Subclasses can override (e.g. Ship 1 delegates to its weapon manager which has its own loop).
    /// </summary>
    public virtual void SetFiring(bool value)
    {
        isFiring = value;
        if (value) FireOnce();
    }

    public abstract bool TrySkill1();
    public abstract bool TrySkill2();

    /// <summary>One trigger-pull of the ship's primary weapon. Called every frame while firing.</summary>
    protected abstract void FireOnce();

    /// <summary>
    /// Called by bootstrap once the ship is active. Hands over UI references and pushes initial
    /// label text / ammo-display visibility. Subclasses can extend to wire cooldown displays.
    /// </summary>
    public virtual void BindHud(TMP_Text skill1, TMP_Text skill2, GameObject ammoDisplayObj)
    {
        skill1LabelText = skill1;
        skill2LabelText = skill2;
        ammoDisplay = ammoDisplayObj;
        if (skill1LabelText != null) skill1LabelText.text = Skill1Label;
        if (skill2LabelText != null) skill2LabelText.text = Skill2Label;
        if (ammoDisplay != null) ammoDisplay.SetActive(ShowAmmoDisplay);
    }

    /// <summary>Apply any menu-pre-selected loadout state. No-op by default.</summary>
    public virtual void ApplyDefaultLoadout() { }

    protected virtual void Update()
    {
        if (isFiring) FireOnce();
    }

    protected virtual void OnDisable()
    {
        // Defensive: never leave the firing flag on after deactivation.
        if (isFiring)
        {
            isFiring = false;
            SetFiring(false);
        }
    }

    // ───────────────────────────────────────────────────────────────────────
    // Upgrade hooks (run-pick effects call these).
    //
    // Universal stats (HP, MoveSpeed, SkillCd, IFrame, Parry) are wired here
    // via lazy GetComponentInParent lookups. Ship-specific stats (atk, fire
    // rate) are wired in each subclass.
    //
    // Three QoL stats — BulletCount, LaserRadius, HitboxReduction — currently
    // store the accumulated bonus on this base class as read-only properties.
    // The relevant systems (fan-shot logic in projectile weapons, laser
    // visual thickness, player collider) read from these once they are wired
    // up; until then the buffs are tracked but inert.
    // ───────────────────────────────────────────────────────────────────────

    /// <summary>True if this ship has at least one bullet/projectile-type weapon.</summary>
    public virtual bool HasBulletWeapon => false;

    /// <summary>True if this ship has a laser-type weapon.</summary>
    public virtual bool HasLaserWeapon => false;

    // Stored bonus state (read-only externally, mutated through Add* methods).
    public int   BulletCountBonus       { get; private set; } = 0;
    public float LaserRadiusBonus       { get; private set; } = 0f;
    public float HitboxReductionBonus   { get; private set; } = 0f;

    // Cached lookups (lazy-resolved from the ship's GameObject hierarchy).
    private PlayerHealth          cachedHealth;
    private PlayerGyroMovement    cachedMovement;
    private PlayerSkillController cachedSkill;
    private PlayerDashController  cachedDash;
    private PlayerParryController cachedParry;
    private PlayerHurtbox         cachedHurtbox;

    private PlayerHealth          Health   => cachedHealth   != null ? cachedHealth   : (cachedHealth   = GetComponentInParent<PlayerHealth>()          ?? GetComponentInChildren<PlayerHealth>());
    private PlayerGyroMovement    Movement => cachedMovement != null ? cachedMovement : (cachedMovement = GetComponentInParent<PlayerGyroMovement>()    ?? GetComponentInChildren<PlayerGyroMovement>());
    private PlayerSkillController Skill    => cachedSkill    != null ? cachedSkill    : (cachedSkill    = GetComponentInParent<PlayerSkillController>() ?? GetComponentInChildren<PlayerSkillController>());
    private PlayerDashController  Dash     => cachedDash     != null ? cachedDash     : (cachedDash     = GetComponentInParent<PlayerDashController>()  ?? GetComponentInChildren<PlayerDashController>());
    private PlayerParryController Parry    => cachedParry    != null ? cachedParry    : (cachedParry    = GetComponentInParent<PlayerParryController>() ?? GetComponentInChildren<PlayerParryController>());
    private PlayerHurtbox         Hurtbox  => cachedHurtbox  != null ? cachedHurtbox  : (cachedHurtbox  = GetComponentInParent<PlayerHurtbox>()         ?? GetComponentInChildren<PlayerHurtbox>());

    // 1★ flat — overridden per ship for atk routing.
    public virtual void AddFlatAtk(int amount) { }

    // 2★ percent (fraction, e.g. 0.05f = +5%).
    public virtual void AddPercentHp(float fraction)
    {
        if (fraction <= 0f) return;
        var h = Health;
        if (h == null) return;
        int delta = Mathf.Max(1, Mathf.RoundToInt(h.maxHP * fraction));
        h.IncreaseMaxHP(delta, alsoHealByAmount: true);
    }

    public virtual void AddPercentAtk(float fraction) { }
    public virtual void AddPercentFireRate(float fraction) { }

    public virtual void AddPercentMoveSpeed(float fraction)
    {
        if (fraction <= 0f) return;
        var m = Movement;
        if (m != null) m.moveSpeed *= (1f + fraction);
    }

    // 3★ QoL (fraction unless noted).
    public virtual void AddHitboxReduction(float fraction)
    {
        if (fraction <= 0f) return;
        // Stored as a cumulative fraction (0.10 = -10% hitbox). Capped at 90%.
        HitboxReductionBonus = Mathf.Clamp(HitboxReductionBonus + fraction, 0f, 0.9f);
        var hb = Hurtbox;
        if (hb != null) hb.SetShrinkFraction(HitboxReductionBonus);
    }

    public virtual void AddBulletCount(int count)
    {
        if (count <= 0) return;
        BulletCountBonus += count;
    }

    public virtual void AddLaserRadius(float fraction)
    {
        if (fraction <= 0f) return;
        LaserRadiusBonus += fraction;
    }

    public virtual void AddSkillCdReduction(float fraction)
    {
        if (fraction <= 0f) return;
        var s = Skill;
        if (s != null) s.AddCooldownReduction(fraction);
    }

    public virtual void AddIFrameBonus(float fraction)
    {
        if (fraction <= 0f) return;
        var d = Dash;
        if (d != null) d.AddIFrameFraction(fraction);
    }

    public virtual void AddParryDurationBonus(float fraction)
    {
        if (fraction <= 0f) return;
        var p = Parry;
        if (p != null) p.AddWindowFraction(fraction);
    }

    // Heals
    public virtual void HealHp(int amount)
    {
        var h = Health;
        if (h != null) h.Heal(amount);
    }

    public virtual void HealFull()
    {
        var h = Health;
        if (h != null) h.Heal(h.maxHP);
    }
}
