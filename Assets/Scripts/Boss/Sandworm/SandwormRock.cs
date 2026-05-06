using UnityEngine;

/// <summary>
/// Projectile fired by the Sandworm's rock barrage. Has two modes:
///
///   Hostile   — moves toward the player and damages PlayerHitReceiver on contact.
///               Marked <see cref="EnemyAttackInfo.isParryable"/> = true. If the player
///               parries during impact, the rock switches to Reflected.
///
///   Reflected — moves toward the boss head (set at parry time). Damages any
///               <see cref="DamageableTarget"/> it touches (segment or head). Cannot be
///               parried again. Visually retinted so it reads as "yours now".
///
/// Reflection damage is independent of <see cref="EnemyAttackInfo.damage"/> — the latter is the
/// player-facing damage; the former is what the rock deals to the boss after a parry, intended
/// to be much higher to make parrying rewarding.
/// </summary>
public class SandwormRock : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] private bool rotateToMovementDirection = true;
    [SerializeField] private Vector3 rotationOffsetEuler = Vector3.zero;
    [SerializeField] private float speed = 50f;
    [SerializeField] private float lifetime = 5f;
    [Tooltip("Multiplier applied to speed once the rock is reflected. >1 makes it noticeably " +
             "faster after parry.")]
    [SerializeField] private float reflectSpeedMultiplier = 1.5f;

    [Header("Reflected Damage")]
    [Tooltip("Damage dealt to a boss DamageableTarget when this rock is reflected via parry.")]
    [SerializeField] private int reflectedDamage = 5;

    [Header("Visual (optional)")]
    [Tooltip("Color the rock takes after a successful parry. Applied to the first material's " +
             "_BaseColor or _Color if found.")]
    [SerializeField] private Color reflectedTint = new Color(0.4f, 0.85f, 1f, 1f);

    private enum Mode { Hostile, Reflected }
    private Mode mode = Mode.Hostile;

    private Collider ownCollider;
    private Vector3 moveDirection;
    private EnemyAttackInfo attackInfo;
    private Transform ownerRoot;
    private Transform reflectTarget; // boss head, set at parry time
    private bool initialized;
    private bool resolved; // true once the rock has hit something terminal

    public void Initialize(
        Vector3 direction,
        float projectileSpeed,
        float projectileLifetime,
        EnemyAttackInfo info,
        Transform owner,
        Transform parryReflectTarget)
    {
        moveDirection = direction.normalized;
        ApplyRotation();
        speed = projectileSpeed;
        lifetime = projectileLifetime;
        attackInfo = info;
        ownerRoot = owner;
        reflectTarget = parryReflectTarget;
        initialized = true;

        Destroy(gameObject, lifetime);
    }

    private void Awake()
    {
        ownCollider = GetComponent<Collider>();
    }

    private void Update()
    {
        if (!initialized) return;
        transform.position += moveDirection * speed * Time.deltaTime;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!initialized || resolved) return;
        if (ownerRoot != null && other.transform.IsChildOf(ownerRoot) && mode == Mode.Hostile)
            return; // don't hit own boss while still hostile

        if (mode == Mode.Hostile) HandleHostileHit(other);
        else HandleReflectedHit(other);
    }

    private void HandleHostileHit(Collider other)
    {
        // Only react to player-side hits or non-trigger world hits.
        var hitReceiver = other.GetComponentInParent<PlayerHitReceiver>();
        if (hitReceiver != null)
        {
            // Try parry first so we can react to the success and reflect instead of damaging.
            var parry = hitReceiver.GetComponent<PlayerParryController>()
                        ?? hitReceiver.GetComponentInParent<PlayerParryController>();
            if (attackInfo != null && attackInfo.isParryable
                && parry != null && parry.TryParry(attackInfo, gameObject))
            {
                BecomeReflected();
                return;
            }

            // Otherwise normal damage path (handles dash i-frames, skill invuln, etc.).
            hitReceiver.TryReceiveHit(attackInfo, gameObject);
            Resolve();
            return;
        }

        if (!other.isTrigger) Resolve(); // hit world geometry
    }

    private void HandleReflectedHit(Collider other)
    {
        var target = other.GetComponentInParent<DamageableTarget>();
        if (target != null)
        {
            target.TakeDamage(reflectedDamage);
            Resolve();
            return;
        }
        if (!other.isTrigger) Resolve();
    }

    private void BecomeReflected()
    {
        mode = Mode.Reflected;
        speed *= reflectSpeedMultiplier;

        // Aim at the boss head's current position (or whatever was set as reflectTarget).
        Vector3 origin = transform.position;
        Vector3 targetPos = reflectTarget != null ? reflectTarget.position
                                                  : origin + -moveDirection; // fallback: invert
        Vector3 dir = (targetPos - origin);
        if (dir.sqrMagnitude < 0.0001f) dir = -moveDirection;
        moveDirection = dir.normalized;
        ApplyRotation();

        // Retint to communicate "yours now". Best-effort — silently noop if no usable shader prop.
        var rend = GetComponentInChildren<Renderer>();
        if (rend != null && rend.material != null)
        {
            if (rend.material.HasProperty("_BaseColor")) rend.material.SetColor("_BaseColor", reflectedTint);
            else if (rend.material.HasProperty("_Color")) rend.material.SetColor("_Color", reflectedTint);
        }
    }

    private void ApplyRotation()
    {
        if (rotateToMovementDirection && moveDirection.sqrMagnitude > 0.0001f)
        {
            transform.rotation = Quaternion.LookRotation(moveDirection)
                                 * Quaternion.Euler(rotationOffsetEuler);
        }
    }

    private void Resolve()
    {
        resolved = true;
        initialized = false;
        if (ownCollider != null) ownCollider.enabled = false;
        Destroy(gameObject);
    }
}
