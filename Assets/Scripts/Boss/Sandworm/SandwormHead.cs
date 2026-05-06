using UnityEngine;

/// <summary>
/// The head of the Sandworm boss — the only directly shootable part.
///
/// Damage routing:
/// - Phase 1 (any body segment alive): incoming damage is forwarded to the current tail segment.
///   The head's own HP does NOT deplete during Phase 1.
/// - Phase 2 (no body segments left): damage applies to the head's own HP normally.
///   During the 10s invulnerability window between phases the controller disables the head's
///   colliders, so bullets pass through and never reach TakeDamage at all.
/// </summary>
public class SandwormHead : DamageableTarget
{
    public override bool IsBossLike => true;

    [Header("Head VFX")]
    [SerializeField] private GameObject deathVFX;

    private SandwormController controller;
    private Collider[] cachedColliders;

    public void SetController(SandwormController c) => controller = c;

    protected override void Awake()
    {
        base.Awake();
        cachedColliders = GetComponentsInChildren<Collider>(true);
    }

    public override bool TakeDamage(int damage)
    {
        // Phase 1 — route damage to the current tail.
        if (controller != null && controller.HasBodySegments)
        {
            SandwormSegment tail = controller.GetCurrentTail();
            if (tail == null)
                return false;

            // Returning true regardless of tail.TakeDamage outcome would make the bullet despawn even
            // when the tail rejected the hit (e.g. already dead the same frame). Mirror the tail's result.
            return tail.TakeDamage(damage);
        }

        // Phase 2 — head takes damage to its own HP.
        return base.TakeDamage(damage);
    }

    public void SetCollidersEnabled(bool enabled)
    {
        if (cachedColliders == null) return;

        foreach (Collider c in cachedColliders)
        {
            if (c != null)
                c.enabled = enabled;
        }
    }

    protected override void HandleDeath()
    {
        if (deathVFX != null)
            Instantiate(deathVFX, transform.position, transform.rotation);

        if (controller != null)
            controller.NotifyHeadDied(this);
    }
}
