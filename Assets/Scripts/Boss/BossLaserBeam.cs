using System.Collections;
using UnityEngine;

public class BossLaserBeam : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private LineRenderer lineRenderer;

    [Header("Beam Settings")]
    [SerializeField] private float beamWidth = 3f;

    private EnemyAttackInfo attackInfo;
    private Transform ownerRoot;
    private PlayerHitReceiver playerHitReceiver;
    private Transform playerTransform;

    private bool initialized;
    private bool alreadyHitPlayer;

    private Vector3 beamStart;
    private Vector3 beamEnd;

    private float cachedPlayerRadius = 1f;

    private void Awake()
    {
        if (lineRenderer == null)
            lineRenderer = GetComponent<LineRenderer>();
    }

    public void Initialize(
        Vector3 startPoint,
        Vector3 endPoint,
        float duration,
        float width,
        EnemyAttackInfo info,
        Transform owner,
        PlayerHitReceiver hitReceiver)
    {
        beamStart = startPoint;
        beamEnd = endPoint;
        beamWidth = width;

        attackInfo = new EnemyAttackInfo
        {
            attackName = info != null ? info.attackName : "Boss Laser",
            damage = info != null ? info.damage : 1,
            isParryable = info != null && info.isParryable,
            ignoreDashInvulnerability = info != null && info.ignoreDashInvulnerability
        };

        ownerRoot = owner;
        playerHitReceiver = hitReceiver;
        playerTransform = hitReceiver != null ? hitReceiver.transform : null;

        alreadyHitPlayer = false;
        initialized = true;

        CachePlayerRadius();
        SetupVisualBeam();

        StartCoroutine(BeamRoutine(duration));
    }

    private void SetupVisualBeam()
    {
        Vector3 direction = beamEnd - beamStart;

        if (direction.sqrMagnitude > 0.0001f)
        {
            transform.position = beamStart;
            transform.rotation = Quaternion.LookRotation(direction.normalized, Vector3.up);
        }
        else
        {
            transform.position = beamStart;
        }

        if (lineRenderer != null)
        {
            lineRenderer.useWorldSpace = true;
            lineRenderer.positionCount = 2;
            lineRenderer.SetPosition(0, beamStart);
            lineRenderer.SetPosition(1, beamEnd);
            lineRenderer.startWidth = beamWidth;
            lineRenderer.endWidth = beamWidth;
        }
    }

    private void CachePlayerRadius()
    {
        cachedPlayerRadius = 1f;

        if (playerTransform == null)
            return;

        Collider playerCollider = playerTransform.GetComponent<Collider>();
        if (playerCollider == null)
            playerCollider = playerTransform.GetComponentInChildren<Collider>();

        if (playerCollider != null)
        {
            Vector3 extents = playerCollider.bounds.extents;
            cachedPlayerRadius = Mathf.Max(extents.x, extents.y, extents.z);
        }
    }

    private IEnumerator BeamRoutine(float duration)
    {
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;

            if (!alreadyHitPlayer)
                CheckPlayerDistanceToBeam();

            yield return null;
        }

        Destroy(gameObject);
    }

    private void CheckPlayerDistanceToBeam()
    {
        if (!initialized || alreadyHitPlayer || playerTransform == null || playerHitReceiver == null)
            return;

        Vector3 playerPos = PlayerTargetProvider.ResolvePosition(playerTransform);

        Vector3 closestPoint = GetClosestPointOnSegment(playerPos, beamStart, beamEnd);
        float distance = Vector3.Distance(playerPos, closestPoint);

        float allowedDistance = (beamWidth * 0.5f) + cachedPlayerRadius;

        if (distance <= allowedDistance)
        {
            bool applied = playerHitReceiver.TryReceiveHit(attackInfo, gameObject);

            if (applied)
                alreadyHitPlayer = true;
        }
    }

    private Vector3 GetClosestPointOnSegment(Vector3 point, Vector3 a, Vector3 b)
    {
        Vector3 ab = b - a;
        float abSqr = ab.sqrMagnitude;

        if (abSqr <= 0.0001f)
            return a;

        float t = Vector3.Dot(point - a, ab) / abSqr;
        t = Mathf.Clamp01(t);

        return a + ab * t;
    }
}