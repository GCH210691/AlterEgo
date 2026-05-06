using UnityEngine;

/// <summary>
/// Shrinks the player's damage-receiving collider by a cumulative fraction.
///
/// Wire onto the same GameObject (or a child) that owns the player's hurtbox
/// collider — typically the GameObject hosting <see cref="PlayerHitReceiver"/>.
///
/// Usage:
///   <code>hurtbox.SetShrinkFraction(0.25f);</code> // collider becomes 75% of original
///
/// The component caches the collider's original dimensions on Awake, so repeated
/// calls re-apply the shrink against the original (no drift across multiple picks).
///
/// Supports SphereCollider, BoxCollider, and CapsuleCollider. The first one
/// found on this GameObject is the target. Add the component manually via
/// inspector to a player GameObject; <see cref="ShipLoadout.AddHitboxReduction"/>
/// will route into it via <c>GetComponentInParent</c>.
/// </summary>
[DisallowMultipleComponent]
public class PlayerHurtbox : MonoBehaviour
{
    [Tooltip("Optional explicit collider. If null, uses the first SphereCollider/BoxCollider/CapsuleCollider on this GameObject.")]
    [SerializeField] private Collider targetCollider;

    private SphereCollider  cachedSphere;
    private BoxCollider     cachedBox;
    private CapsuleCollider cachedCapsule;

    // Cached original dimensions (read once on Awake).
    private float   originalSphereRadius;
    private Vector3 originalBoxSize;
    private float   originalCapsuleRadius;
    private float   originalCapsuleHeight;

    private bool initialized;
    private float currentShrink;

    private void Awake()
    {
        Initialize();
    }

    private void Initialize()
    {
        if (initialized) return;

        if (targetCollider == null)
            targetCollider = GetComponent<Collider>();

        if (targetCollider is SphereCollider sphere)
        {
            cachedSphere         = sphere;
            originalSphereRadius = sphere.radius;
        }
        else if (targetCollider is BoxCollider box)
        {
            cachedBox       = box;
            originalBoxSize = box.size;
        }
        else if (targetCollider is CapsuleCollider capsule)
        {
            cachedCapsule         = capsule;
            originalCapsuleRadius = capsule.radius;
            originalCapsuleHeight = capsule.height;
        }
        else
        {
            Debug.LogWarning($"PlayerHurtbox on '{name}' found no supported collider (Sphere/Box/Capsule). Hitbox reduction will be a no-op.");
        }

        initialized = true;
    }

    /// <summary>
    /// Apply a cumulative shrink fraction (0..0.9). Re-applied against original
    /// cached dimensions, so calling multiple times overwrites — caller passes
    /// the running total, not deltas.
    /// </summary>
    public void SetShrinkFraction(float totalFraction)
    {
        if (!initialized) Initialize();

        currentShrink = Mathf.Clamp(totalFraction, 0f, 0.9f);
        float scale   = 1f - currentShrink;

        if (cachedSphere != null)
            cachedSphere.radius = originalSphereRadius * scale;
        else if (cachedBox != null)
            cachedBox.size = originalBoxSize * scale;
        else if (cachedCapsule != null)
        {
            cachedCapsule.radius = originalCapsuleRadius * scale;
            cachedCapsule.height = originalCapsuleHeight * scale;
        }
    }

    public float CurrentShrink => currentShrink;
}
