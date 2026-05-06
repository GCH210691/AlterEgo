using UnityEngine;

/// <summary>
/// A single body segment of the Sandworm boss.
///
/// Segments do NOT take damage from direct bullet hits (the design says only the head is shootable).
/// They have no bullet-detecting colliders on the prefab. Damage arrives only via
/// SandwormHead.TakeDamage routing it to the current tail.
///
/// On death, hides itself and notifies the controller so the chain shrinks.
/// </summary>
public class SandwormSegment : DamageableTarget
{
    public override bool IsBossLike => true;

    [Header("Segment VFX")]
    [SerializeField] private GameObject deathVFX;
    [SerializeField] private bool hideRenderersOnDestroy = true;

    private SandwormController controller;
    private Renderer[] cachedRenderers;

    public void SetController(SandwormController c) => controller = c;

    protected override void Awake()
    {
        base.Awake();
        cachedRenderers = GetComponentsInChildren<Renderer>(true);
    }

    protected override void HandleDeath()
    {
        if (deathVFX != null)
            Instantiate(deathVFX, transform.position, transform.rotation);

        if (hideRenderersOnDestroy && cachedRenderers != null)
        {
            foreach (Renderer r in cachedRenderers)
            {
                if (r != null)
                    r.enabled = false;
            }
        }

        if (controller != null)
            controller.NotifySegmentDied(this);
    }
}
