using System.Collections;
using UnityEngine;

public class Boss1PatternController : MonoBehaviour
{
    private enum BossState
    {
        SpawnIn,
        ReturnToView,
        MoveToAttackPoint,
        LaserStrafe,
        Phase2Retreat,
        Phase2Charge
    }

    [Header("References")]
    [SerializeField] private Camera mainCamera;
    [SerializeField] private Transform playerTarget;
    [SerializeField] private Boss1Controller bossController;

    [SerializeField] private Transform leftLaserFirePoint;
    [SerializeField] private Transform rightLaserFirePoint;
    [SerializeField] private GameObject laserProjectilePrefab;

    [Header("Spawn In")]
    [SerializeField] private float spawnStartY = 100f;
    [SerializeField] private float spawnStartZ = 80f;
    [SerializeField] private float activeZ = 60f;
    [SerializeField] private float spawnInDuration = 1.4f;

    [Header("Visible Area")]
    [Range(0f, 0.45f)][SerializeField] private float visibleMarginX = 0.12f;
    [Range(0f, 0.45f)][SerializeField] private float visibleMarginY = 0.15f;

    [Header("Pattern Timing")]
    [SerializeField] private float moveToAttackPointDuration = 1.1f;
    [SerializeField] private float returnToViewDuration = 0.9f;

    [Header("Laser Strafe")]
    [SerializeField] private float strafeDistance = 30f;
    [SerializeField] private float strafeDuration = 1f;
    [SerializeField] private float postLaserPause = 2f;

    [Header("Laser Settings")]
    [SerializeField] private float laserProjectileSpeed = 130f;
    [SerializeField] private float laserProjectileLifetime = 2.5f;
    [SerializeField] private int laserDamage = 1;
    [SerializeField] private bool laserIsParryable = false;
    [SerializeField] private bool laserIgnoreDashInvulnerability = false;
    [SerializeField] private float laserBeamDuration = 0.45f;
    [SerializeField] private float laserBeamWidth = 3f;
    [SerializeField] private float laserLockDelay = 0.5f;

    [Header("Rotation")]
    [SerializeField] private float bodyRotateSpeed = 8f;
    [SerializeField] private Vector3 bodyRotationOffsetEuler = Vector3.zero;

    [Header("Phase 2 Retreat / Core Rush")]
    [SerializeField] private float retreatZ = 120f;
    [SerializeField] private float retreatHeight = 90f;
    [SerializeField] private float retreatDuration = 0.9f;
    [SerializeField] private float rushPauseAtPeak = 0.8f;

    [SerializeField] private float chargeStartSpeed = 40f;
    [SerializeField] private float chargeAcceleration = 60f;
    [SerializeField] private float maxChargeSpeed = 170f;
    [SerializeField] private float chargeImpactDistance = 7f;

    [SerializeField] private string coreCrashAttackName = "Core Crash";
    [SerializeField] private int coreCrashDamage = 2;

    [Header("Debug")]
    [SerializeField] private bool logStateChanges = true;

    private BossState currentState;
    private Vector3 currentMoveDirection = Vector3.forward;

    private Coroutine patternRoutine;
    private bool phase2Started;
    private bool laserAttackRunning;

    private void Start()
    {
        if (mainCamera == null)
            mainCamera = Camera.main;

        if (playerTarget == null)
        {
            GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
            if (playerObj != null)
                playerTarget = playerObj.transform;
        }

        if (bossController == null)
            bossController = GetComponent<Boss1Controller>();

        Vector3 startPos = transform.position;
        startPos.y = spawnStartY;
        startPos.z = spawnStartZ;
        transform.position = startPos;

        currentState = BossState.SpawnIn;
        patternRoutine = StartCoroutine(MainPatternRoutine());
    }

    private void Update()
    {
        UpdateBodyRotation();

        if (!phase2Started && bossController != null && bossController.IsCoreUnlocked)
        {
            phase2Started = true;

            if (patternRoutine != null)
                StopCoroutine(patternRoutine);

            patternRoutine = StartCoroutine(Phase2Routine());
        }
    }

    private IEnumerator MainPatternRoutine()
    {
        SetState(BossState.SpawnIn);

        Vector3 spawnTarget = GetVisibleRandomPoint(activeZ, preferHigherY: true);
        yield return MoveToPointSmooth(spawnTarget, spawnInDuration);

        while (true)
        {
            if (!laserAttackRunning && !IsVisibleToCamera())
            {
                SetState(BossState.ReturnToView);

                Vector3 returnPoint = GetVisibleRandomPoint(activeZ, preferHigherY: true);
                yield return MoveToPointSmooth(returnPoint, returnToViewDuration);
            }

            SetState(BossState.MoveToAttackPoint);

            Vector3 attackPoint = GetVisibleRandomPoint(activeZ, preferHigherY: false);
            yield return MoveToPointSmooth(attackPoint, moveToAttackPointDuration);

            SetState(BossState.LaserStrafe);
            yield return LaserStrafeRoutine();
        }
    }

    private IEnumerator LaserStrafeRoutine()
    {
        laserAttackRunning = true;

        Vector3 startPos = transform.position;
        Vector3 endPos = startPos;

        float direction = Random.value > 0.5f ? 1f : -1f;
        endPos.x += direction * strafeDistance;
        endPos = ClampPointToVisibleArea(endPos, activeZ);

        float elapsed = 0f;
        int shotsFired = 0;

        while (elapsed < strafeDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / strafeDuration);

            Vector3 previousPos = transform.position;
            Vector3 nextPos = Vector3.Lerp(startPos, endPos, t);
            transform.position = ForceZ(nextPos, activeZ);

            UpdateMoveDirectionFromDelta(transform.position - previousPos);

            while (shotsFired < 4 && t >= shotsFired * 0.25f)
            {
                StartCoroutine(FireAlternatingLaserDelayed(shotsFired)); shotsFired++;
            }

            yield return null;
        }

        transform.position = ForceZ(endPos, activeZ);

        if (postLaserPause > 0f)
            yield return new WaitForSeconds(postLaserPause);

        laserAttackRunning = false;
    }

    private IEnumerator FireAlternatingLaserDelayed(int shotIndex)
    {
        Transform firePoint = (shotIndex % 2 == 0) ? leftLaserFirePoint : rightLaserFirePoint;

        if (firePoint == null)
        {
            Debug.LogWarning("Boss laser fire point is missing.");
            yield break;
        }

        if (laserProjectilePrefab == null)
        {
            Debug.LogWarning("Boss laser prefab is missing.");
            yield break;
        }

        if (playerTarget == null)
            yield break;

        PlayerHitReceiver hitReceiver = playerTarget.GetComponentInParent<PlayerHitReceiver>();
        if (hitReceiver == null)
        {
            Debug.LogWarning("PlayerHitReceiver not found for boss laser.");
            yield break;
        }

        // Lock the player's position NOW
        Vector3 lockedTargetPosition = PlayerTargetProvider.ResolvePosition(playerTarget);

        // Wait before firing so player has time to dodge
        yield return new WaitForSeconds(laserLockDelay);

        FireLockedLaser(firePoint, lockedTargetPosition, hitReceiver);
    }

    private void FireLockedLaser(Transform firePoint, Vector3 lockedTargetPosition, PlayerHitReceiver hitReceiver)
    {
        if (firePoint == null || laserProjectilePrefab == null || hitReceiver == null)
            return;

        GameObject beamObject = Instantiate(laserProjectilePrefab, Vector3.zero, Quaternion.identity);

        BossLaserBeam beam = beamObject.GetComponent<BossLaserBeam>();
        if (beam == null)
        {
            Debug.LogWarning("Assigned boss laser prefab does not have BossLaserBeam.");
            Destroy(beamObject);
            return;
        }

        EnemyAttackInfo attackInfo = new EnemyAttackInfo
        {
            attackName = "Boss Laser",
            damage = laserDamage,
            isParryable = laserIsParryable,
            ignoreDashInvulnerability = laserIgnoreDashInvulnerability
        };

        beam.Initialize(
            firePoint.position,
            lockedTargetPosition,
            laserBeamDuration,
            laserBeamWidth,
            attackInfo,
            transform,
            hitReceiver
        );
    }

    private IEnumerator Phase2Routine()
    {
        SetState(BossState.Phase2Retreat);
        laserAttackRunning = false;

        Vector3 retreatTarget = transform.position;
        retreatTarget.y = retreatHeight;
        retreatTarget.z = retreatZ;

        yield return MoveToPointSmooth(retreatTarget, retreatDuration);

        // Pause at peak — gives player time to see the charge is coming
        if (rushPauseAtPeak > 0f)
            yield return new WaitForSeconds(rushPauseAtPeak);

        SetState(BossState.Phase2Charge);

        float currentChargeSpeed = chargeStartSpeed;

        while (true)
        {
            if (playerTarget == null)
                yield break;

            Vector3 toPlayer = PlayerTargetProvider.ResolvePosition(playerTarget) - transform.position;
            float distance = toPlayer.magnitude;

            if (distance <= chargeImpactDistance)
            {
                ResolveCoreCrash();
                yield break;
            }

            Vector3 moveDir = toPlayer.normalized;
            currentMoveDirection = moveDir;

            currentChargeSpeed += chargeAcceleration * Time.deltaTime;
            currentChargeSpeed = Mathf.Min(currentChargeSpeed, maxChargeSpeed);

            transform.position += moveDir * currentChargeSpeed * Time.deltaTime;
            yield return null;
        }
    }

    private void ResolveCoreCrash()
    {
        EnemyAttackInfo attackInfo = new EnemyAttackInfo
        {
            attackName = coreCrashAttackName,
            damage = coreCrashDamage,
            isParryable = true,
            ignoreDashInvulnerability = true
        };

        if (playerTarget != null)
        {
            PlayerHitReceiver hitReceiver = playerTarget.GetComponentInParent<PlayerHitReceiver>();
            if (hitReceiver != null)
                hitReceiver.TryReceiveHit(attackInfo, gameObject);
        }

        Destroy(gameObject);
    }

    private IEnumerator MoveToPointSmooth(Vector3 target, float duration)
    {
        Vector3 start = transform.position;
        target = ForceZ(target, target.z);

        if (duration <= 0f)
        {
            Vector3 delta = target - transform.position;
            transform.position = target;
            UpdateMoveDirectionFromDelta(delta);
            yield break;
        }

        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);

            // ease-out: faster at start, slower near target
            float eased = 1f - Mathf.Pow(1f - t, 3f);

            Vector3 nextPos = Vector3.Lerp(start, target, eased);
            Vector3 delta = nextPos - transform.position;

            transform.position = nextPos;
            UpdateMoveDirectionFromDelta(delta);

            yield return null;
        }

        Vector3 finalDelta = target - transform.position;
        transform.position = target;
        UpdateMoveDirectionFromDelta(finalDelta);
    }

    private void UpdateMoveDirectionFromDelta(Vector3 delta)
    {
        if (delta.sqrMagnitude > 0.0001f)
            currentMoveDirection = delta.normalized;
    }

    private void UpdateBodyRotation()
    {
        Vector3 desiredDirection;

        bool lookAtPlayer =
            currentState == BossState.SpawnIn ||
            currentState == BossState.ReturnToView ||
            currentState == BossState.MoveToAttackPoint ||
            currentState == BossState.LaserStrafe;

        if (lookAtPlayer && playerTarget != null)
        {
            // IMPORTANT: keep full 3D direction
            desiredDirection = PlayerTargetProvider.ResolvePosition(playerTarget) - transform.position;
        }
        else
        {
            desiredDirection = currentMoveDirection;
        }

        if (desiredDirection.sqrMagnitude <= 0.0001f)
            return;

        Quaternion targetRotation =
            Quaternion.LookRotation(desiredDirection.normalized, Vector3.up) *
            Quaternion.Euler(bodyRotationOffsetEuler);

        transform.rotation = Quaternion.Slerp(
            transform.rotation,
            targetRotation,
            bodyRotateSpeed * Time.deltaTime
        );
    }

    private bool IsVisibleToCamera()
    {
        if (mainCamera == null)
            return true;

        Vector3 viewPos = mainCamera.WorldToViewportPoint(transform.position);

        return viewPos.z > 0f &&
               viewPos.x >= 0f && viewPos.x <= 1f &&
               viewPos.y >= 0f && viewPos.y <= 1f;
    }

    private Vector3 GetVisibleRandomPoint(float zValue, bool preferHigherY)
    {
        float vx = Random.Range(visibleMarginX, 1f - visibleMarginX);

        float minVy = visibleMarginY;
        float maxVy = 1f - visibleMarginY;

        if (preferHigherY)
            minVy = Mathf.Max(minVy, 0.62f);

        float vy = Random.Range(minVy, maxVy);

        Vector3 point = ViewportToPlanePoint(vx, vy, zValue);
        point.z = zValue;
        return point;
    }

    private Vector3 ClampPointToVisibleArea(Vector3 point, float zValue)
    {
        Vector3 leftPoint = ViewportToPlanePoint(visibleMarginX, 0.5f, zValue);
        Vector3 rightPoint = ViewportToPlanePoint(1f - visibleMarginX, 0.5f, zValue);
        Vector3 bottomPoint = ViewportToPlanePoint(0.5f, visibleMarginY, zValue);
        Vector3 topPoint = ViewportToPlanePoint(0.5f, 1f - visibleMarginY, zValue);

        point.x = Mathf.Clamp(point.x, leftPoint.x, rightPoint.x);
        point.y = Mathf.Clamp(point.y, bottomPoint.y, topPoint.y);
        point.z = zValue;
        return point;
    }

    private Vector3 ViewportToPlanePoint(float viewportX, float viewportY, float zValue)
    {
        float camToPlane = zValue - mainCamera.transform.position.z;
        Vector3 point = mainCamera.ViewportToWorldPoint(new Vector3(viewportX, viewportY, camToPlane));
        point.z = zValue;
        return point;
    }

    private Vector3 ForceZ(Vector3 point, float zValue)
    {
        point.z = zValue;
        return point;
    }

    private void SetState(BossState newState)
    {
        currentState = newState;

        if (logStateChanges)
            Debug.Log("Boss state -> " + currentState);
    }
}