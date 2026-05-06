using System.Collections;
using UnityEngine;

/// <summary>
/// Sandworm boss laser. Unlike <see cref="BossLaserBeam"/> (boss 1), this beam is parented to a
/// muzzle transform and re-aims every frame along that transform's +Y axis. Since the boss's
/// head already slowly tracks the player via <see cref="SandwormHeadAim"/>, the visible sweep
/// of the beam is just the head's natural rotation — no separate aiming logic is needed here.
///
/// The +Y choice matches the head's <c>rotationOffsetEuler = (90, 0, 0)</c>: that offset maps
/// the mesh's +Y "fang direction" onto the look-target, so transform.up is the rendered aim.
/// </summary>
public class SandwormLaserBeam : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private LineRenderer lineRenderer;

    [Header("Beam Settings")]
    [Tooltip("World-space length of the beam from the muzzle transform.")]
    [SerializeField] private float beamLength = 200f;
    [Tooltip("Width of the rendered line and damage detection radius.")]
    [SerializeField] private float beamWidth = 5f;
    [Tooltip("Distance along the muzzle's forward axis before the beam visually starts. " +
             "Stops the line from emerging out of the head's center.")]
    [SerializeField] private float muzzleOffset = 1.6f;

    [Header("Visual")]
    [SerializeField] private Color beamColor = new Color(1.0f, 0.35f, 0.05f, 1f); // boss-2 orange
    [SerializeField] private Color beamEndColor = new Color(1.0f, 0.85f, 0.20f, 1f);

    [Header("Damage")]
    [Tooltip("Seconds between damage ticks while the player stays inside the beam.")]
    [SerializeField] private float damageInterval = 0.2f;

    private Transform muzzle;
    private EnemyAttackInfo attackInfo;
    private PlayerHitReceiver playerHitReceiver;
    private Transform playerTransform;

    private bool initialized;
    private float damageCooldown; // seconds until next damage tick is allowed
    private float cachedPlayerRadius = 1f;

    private void Awake()
    {
        if (lineRenderer == null) lineRenderer = GetComponent<LineRenderer>();
        if (lineRenderer != null)
        {
            lineRenderer.useWorldSpace = true;
            lineRenderer.positionCount = 2;
            lineRenderer.startWidth = beamWidth;
            lineRenderer.endWidth = beamWidth;
            lineRenderer.startColor = beamColor;
            lineRenderer.endColor = beamEndColor;
        }
    }

    /// <summary>
    /// Begin firing for <paramref name="duration"/> seconds. The beam will track
    /// <paramref name="muzzleTransform"/>'s position/rotation each frame and self-destruct
    /// when the duration elapses.
    /// </summary>
    public void Activate(
        Transform muzzleTransform,
        float duration,
        EnemyAttackInfo info,
        PlayerHitReceiver hitReceiver)
    {
        muzzle = muzzleTransform;

        attackInfo = new EnemyAttackInfo
        {
            attackName = info != null ? info.attackName : "Sandworm Laser",
            damage = info != null ? info.damage : 1,
            isParryable = info != null && info.isParryable,
            ignoreDashInvulnerability = info != null && info.ignoreDashInvulnerability
        };

        playerHitReceiver = hitReceiver;
        playerTransform = hitReceiver != null ? hitReceiver.transform : null;
        damageCooldown = 0f; // first tick is allowed immediately on contact
        initialized = true;

        CachePlayerRadius();
        StartCoroutine(BeamRoutine(duration));
    }

    private void CachePlayerRadius()
    {
        cachedPlayerRadius = 1f;
        if (playerTransform == null) return;
        Collider col = playerTransform.GetComponent<Collider>()
                     ?? playerTransform.GetComponentInChildren<Collider>();
        if (col != null)
        {
            Vector3 e = col.bounds.extents;
            cachedPlayerRadius = Mathf.Max(e.x, e.y, e.z);
        }
    }

    private IEnumerator BeamRoutine(float duration)
    {
        float elapsed = 0f;
        while (elapsed < duration)
        {
            float dt = Time.deltaTime;
            elapsed += dt;
            if (damageCooldown > 0f) damageCooldown -= dt;
            UpdateBeamEndpoints();
            CheckPlayerHit();
            yield return null;
        }
        Destroy(gameObject);
    }

    private void UpdateBeamEndpoints()
    {
        if (muzzle == null || lineRenderer == null) return;

        // Per the head's (90,0,0) rotation offset, transform.up is the rendered aim direction.
        Vector3 fwd = muzzle.up;
        Vector3 start = muzzle.position + fwd * muzzleOffset;
        Vector3 end = start + fwd * beamLength;

        lineRenderer.SetPosition(0, start);
        lineRenderer.SetPosition(1, end);
    }

    private void CheckPlayerHit()
    {
        if (!initialized || playerTransform == null
            || playerHitReceiver == null || muzzle == null) return;
        if (damageCooldown > 0f) return; // still on cooldown from last tick

        Vector3 fwd = muzzle.up;
        Vector3 a = muzzle.position + fwd * muzzleOffset;
        Vector3 b = a + fwd * beamLength;

        Vector3 resolvedPlayer = PlayerTargetProvider.ResolvePosition(playerTransform);
        Vector3 closest = ClosestPointOnSegment(resolvedPlayer, a, b);
        float distance = Vector3.Distance(resolvedPlayer, closest);
        float allowed = (beamWidth * 0.5f) + cachedPlayerRadius;

        if (distance <= allowed)
        {
            bool applied = playerHitReceiver.TryReceiveHit(attackInfo, gameObject);
            // Reset cooldown only when damage actually landed; otherwise (e.g. dash i-frames)
            // we'll retry next frame and tick the moment the player becomes hittable again.
            if (applied) damageCooldown = damageInterval;
        }
    }

    private static Vector3 ClosestPointOnSegment(Vector3 p, Vector3 a, Vector3 b)
    {
        Vector3 ab = b - a;
        float lenSq = ab.sqrMagnitude;
        if (lenSq <= 0.0001f) return a;
        float t = Mathf.Clamp01(Vector3.Dot(p - a, ab) / lenSq);
        return a + ab * t;
    }
}
