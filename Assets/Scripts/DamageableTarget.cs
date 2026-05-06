using System;
using UnityEngine;

public abstract class DamageableTarget : MonoBehaviour
{
    [Header("Health")]
    [SerializeField] private string displayNameOverride = "";
    [SerializeField] protected int maxHP = 1;

    protected int currentHP;
    protected bool isDead;

    public event Action<DamageableTarget> HealthChanged;
    public event Action<DamageableTarget> Died;

    /// <summary>
    /// Fires for ANY DamageableTarget death in the scene. Used by skill-tree
    /// behaviors that need a global "an enemy was killed" hook
    /// (e.g. "Killing Spree" temporary fire-rate buff).
    /// </summary>
    public static event Action<DamageableTarget> OnAnyDied;

    public int CurrentHP => currentHP;
    public int MaxHP => maxHP;
    public bool IsDead => isDead;

    public string DisplayName =>
        string.IsNullOrWhiteSpace(displayNameOverride) ? gameObject.name : displayNameOverride;

    /// <summary>
    /// True for boss / boss-part / mini-boss style targets. Used by skill-tree
    /// behaviors (e.g. Ship 2 Slot 1 explode-immobilize) to decide whether to
    /// apply hard CC. Bosses still receive damage; only crowd-control gates on
    /// this flag. Default false; override in boss / boss-part subclasses.
    /// </summary>
    public virtual bool IsBossLike => false;

    protected virtual void Awake()
    {
        maxHP = Mathf.Max(1, maxHP);

        // Endless mode: bump every spawned target's HP by the current
        // wave-difficulty bonus. Stage mode leaves this at 0, so nothing
        // changes there. See EnemyDifficulty for who sets the value.
        int bonus = EnemyDifficulty.WaveHpBonus;
        if (bonus > 0) maxHP += bonus;

        currentHP = maxHP;
    }

    public virtual bool TakeDamage(int damage)
    {
        if (isDead || damage <= 0)
            return false;

        if (!CanTakeDamage())
            return false;

        currentHP -= damage;
        if (currentHP < 0)
            currentHP = 0;

        HealthChanged?.Invoke(this);
        EnemyHpBarUI.Instance?.ShowTarget(this);

        if (currentHP <= 0)
        {
            isDead = true;
            Died?.Invoke(this);
            OnAnyDied?.Invoke(this);
            HandleDeath();
        }

        return true;
    }

    protected virtual bool CanTakeDamage()
    {
        return true;
    }

    protected abstract void HandleDeath();
}