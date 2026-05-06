using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Ship 2 Skill 2 — a single large tracking bullet.
/// - Flies straight toward the crosshair on spawn, then curves toward enemies
///   inside the detection circle (same soft-tracking behaviour as TrackingBullet).
/// - On impact: OverlapSphere explosion that damages ALL DamageableTargets in blast radius.
/// - Damage is triple the normal homing bullet.
/// </summary>
public class HeavyTrackingBullet : MonoBehaviour
{
    private Vector3    moveDirection;
    private float      speed;
    private float      turnSpeedDegrees;
    private int        damage;
    private float      explosionRadius;
    private bool       initialized;
    private bool       hasHit;

    private Camera        mainCamera;
    private RectTransform crosshairUI;
    private Canvas        uiCanvas;
    private float         detectionScreenRadius;

    [Header("Explosion VFX")]
    [SerializeField] private GameObject explosionVfxPrefab;

    // ─── Static hooks for skill-tree behaviors ──────────────────────────
    // Behaviors subscribe at OnEnable, unsubscribe at OnDisable. Bullet code
    // never knows what skills exist — it just emits.

    /// <summary>
    /// Per-victim damage modifier. Receives (victim, baseDamage) and returns
    /// the final damage to apply. Multiple subscribers compose in invocation
    /// order; each sees the previous result. Return baseDamage to no-op.
    /// </summary>
    public static Func<DamageableTarget, int, int> DamageModifier;

    /// <summary>
    /// Fires once per victim actually damaged by an explosion (after the
    /// damage is applied). Use this for crowd-control (Slot 1 immobilize)
    /// and on-hit triggers (Slot 2 fire-rate / damage buff).
    /// </summary>
    public static event Action<HeavyTrackingBullet, DamageableTarget> OnVictimHit;

    // ---------------------------------------------------------------
    public void Initialize(
        Vector3       initialDirection,
        float         bulletSpeed,
        float         bulletTurnSpeedDegrees,
        float         lifetime,
        int           bulletDamage,
        float         blastRadius,
        Camera        camera,
        RectTransform crosshair,
        Canvas        canvas,
        float         screenDetectionRadius)
    {
        moveDirection         = initialDirection.normalized;
        speed                 = bulletSpeed;
        turnSpeedDegrees      = bulletTurnSpeedDegrees;
        damage                = bulletDamage;
        explosionRadius       = blastRadius;
        mainCamera            = camera;
        crosshairUI           = crosshair;
        uiCanvas              = canvas;
        detectionScreenRadius = screenDetectionRadius;
        initialized           = true;
        hasHit                = false;

        if (moveDirection.sqrMagnitude > 0.0001f)
            transform.rotation = Quaternion.LookRotation(moveDirection);

        Destroy(gameObject, lifetime);
    }

    // ---------------------------------------------------------------
    private void Update()
    {
        if (!initialized || hasHit) return;

        Transform target = FindClosestEnemyInDetectionCircle();
        if (target != null)
        {
            Vector3 desired    = (target.position - transform.position).normalized;
            float   maxRadians = turnSpeedDegrees * Mathf.Deg2Rad * Time.deltaTime;
            moveDirection = Vector3.RotateTowards(moveDirection, desired, maxRadians, 0f).normalized;
        }

        transform.position += moveDirection * speed * Time.deltaTime;

        if (moveDirection.sqrMagnitude > 0.0001f)
            transform.rotation = Quaternion.LookRotation(moveDirection);
    }

    // ---------------------------------------------------------------
    private void OnTriggerEnter(Collider other)
    {
        if (!initialized || hasHit) return;
        if (other.CompareTag("Player"))  return;

        // Only detonate if something damageable was touched
        DamageableTarget directHit = other.GetComponentInParent<DamageableTarget>();
        if (directHit == null) return;

        hasHit      = true;
        initialized = false;

        // Spawn explosion sphere VFX before destroying the bullet
        if (explosionVfxPrefab != null)
        {
            GameObject vfxObj = Instantiate(explosionVfxPrefab, transform.position, Quaternion.identity);
            HeavyBulletExplosionVfx vfx = vfxObj.GetComponent<HeavyBulletExplosionVfx>();
            if (vfx != null) vfx.Play(explosionRadius);
        }

        // Area blast — damage every DamageableTarget in explosionRadius
        Collider[] blastHits = Physics.OverlapSphere(transform.position, explosionRadius);
        var damaged = new HashSet<DamageableTarget>();

        foreach (Collider hit in blastHits)
        {
            if (hit.CompareTag("Player")) continue;
            DamageableTarget dt = hit.GetComponentInParent<DamageableTarget>();
            if (dt != null && damaged.Add(dt))
                ApplyDamage(dt);
        }

        // Guarantee the directly-hit enemy is always damaged (edge-case: barely outside radius)
        if (damaged.Add(directHit))
            ApplyDamage(directHit);

        Destroy(gameObject);
    }

    /// <summary>
    /// Apply damage to one victim, running the static <see cref="DamageModifier"/>
    /// chain first and then firing <see cref="OnVictimHit"/> if damage actually
    /// landed.
    /// </summary>
    private void ApplyDamage(DamageableTarget victim)
    {
        int finalDamage = damage;
        var mod = DamageModifier;
        if (mod != null)
        {
            // Compose all subscribers in order; each sees the running result.
            foreach (Func<DamageableTarget, int, int> d in mod.GetInvocationList())
            {
                try { finalDamage = d(victim, finalDamage); }
                catch (Exception ex) { Debug.LogException(ex); }
            }
        }

        if (finalDamage <= 0) return;
        if (!victim.TakeDamage(finalDamage)) return;

        OnVictimHit?.Invoke(this, victim);
    }

    // ---------------------------------------------------------------
    private Transform FindClosestEnemyInDetectionCircle()
    {
        if (mainCamera == null || crosshairUI == null) return null;

        Vector2        crosshairScreen = GetCrosshairScreenPosition();
        DamageableTarget[] enemies = FindObjectsByType<DamageableTarget>(FindObjectsSortMode.None);

        Transform best     = null;
        float     bestDist = float.MaxValue;

        foreach (DamageableTarget enemy in enemies)
        {
            if (enemy == null || enemy.IsDead) continue;

            Vector3 screenPos = mainCamera.WorldToScreenPoint(enemy.transform.position);
            if (screenPos.z < 0f) continue;

            float dist = Vector2.Distance(new Vector2(screenPos.x, screenPos.y), crosshairScreen);
            if (dist <= detectionScreenRadius && dist < bestDist)
            {
                bestDist = dist;
                best     = enemy.transform;
            }
        }

        return best;
    }

    private Vector2 GetCrosshairScreenPosition()
    {
        Camera uiCam = null;
        if (uiCanvas != null &&
            (uiCanvas.renderMode == RenderMode.ScreenSpaceCamera ||
             uiCanvas.renderMode == RenderMode.WorldSpace))
        {
            uiCam = uiCanvas.worldCamera;
        }
        return RectTransformUtility.WorldToScreenPoint(uiCam, crosshairUI.position);
    }

    // ---------------------------------------------------------------
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.4f, 0f, 0.4f);
        Gizmos.DrawWireSphere(transform.position, explosionRadius);
    }
}
