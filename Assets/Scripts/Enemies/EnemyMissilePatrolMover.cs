using UnityEngine;

public class EnemyMissilePatrolMover : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] private float moveSpeed = 45f;
    [SerializeField] private float turnSpeedDegrees = 180f;
    [SerializeField] private float retargetInterval = 2.5f;

    [Header("Turn Slowdown")]
    [SerializeField] private float minSpeedMultiplierWhileTurning = 0.35f;

    [Header("Facing")]
    [SerializeField] private bool rotateToMovementDirection = true;
    [SerializeField] private Vector3 rotationOffsetEuler = Vector3.zero;

    private Camera mainCamera;
    private float fixedZ;

    private float visibleMarginX;
    private float visibleMarginY;

    private float minWorldXChange;
    private float minWorldYChange;
    private float minWorldY;

    private Vector3 currentTarget;
    private Vector3 currentMoveDirection = Vector3.right;
    private float retargetTimer;

    private bool initialized;

    public void Initialize(
        Camera cameraRef,
        float zValue,
        float speed,
        float turnSpeed,
        float retargetTime,
        float marginX,
        float marginY,
        float minXChange,
        float minYChange,
        float minAllowedY)
    {
        mainCamera = cameraRef;
        fixedZ = zValue;

        moveSpeed = speed;
        turnSpeedDegrees = turnSpeed;
        retargetInterval = retargetTime;

        visibleMarginX = marginX;
        visibleMarginY = marginY;

        minWorldXChange = minXChange;
        minWorldYChange = minYChange;
        minWorldY = minAllowedY;

        Vector3 pos = transform.position;
        pos.z = fixedZ;
        transform.position = pos;

        currentTarget = PickNextTarget(transform.position);
        currentMoveDirection = (currentTarget - transform.position).normalized;

        initialized = true;
    }

    private void Update()
    {
        if (!initialized || mainCamera == null)
            return;

        retargetTimer += Time.deltaTime;

        if (retargetTimer >= retargetInterval || ReachedTarget())
        {
            retargetTimer = 0f;
            currentTarget = PickNextTarget(transform.position);
        }

        Vector3 toTarget = currentTarget - transform.position;
        toTarget.z = 0f;

        if (toTarget.sqrMagnitude > 0.0001f)
        {
            Vector3 desiredDir = toTarget.normalized;

            float maxRadiansStep = turnSpeedDegrees * Mathf.Deg2Rad * Time.deltaTime;
            currentMoveDirection = Vector3.RotateTowards(currentMoveDirection, desiredDir, maxRadiansStep, 0f).normalized;

            float turnAngle = Vector3.Angle(currentMoveDirection, desiredDir);
            float turnT = Mathf.Clamp01(turnAngle / 90f);
            float speedMultiplier = Mathf.Lerp(1f, minSpeedMultiplierWhileTurning, turnT);

            transform.position += currentMoveDirection * (moveSpeed * speedMultiplier) * Time.deltaTime;
        }

        Vector3 pos = transform.position;
        pos.z = fixedZ;
        pos.y = Mathf.Max(pos.y, minWorldY);
        transform.position = pos;

        if (rotateToMovementDirection && currentMoveDirection.sqrMagnitude > 0.0001f)
        {
            transform.rotation = Quaternion.LookRotation(currentMoveDirection) * Quaternion.Euler(rotationOffsetEuler);
        }
    }

    private bool ReachedTarget()
    {
        Vector3 a = transform.position;
        a.z = 0f;

        Vector3 b = currentTarget;
        b.z = 0f;

        return Vector3.Distance(a, b) <= 8f;
    }

    private Vector3 PickNextTarget(Vector3 currentPos)
    {
        Vector3 leftPoint = ViewportToPlanePoint(visibleMarginX, 0.5f, fixedZ);
        Vector3 rightPoint = ViewportToPlanePoint(1f - visibleMarginX, 0.5f, fixedZ);
        Vector3 bottomPoint = ViewportToPlanePoint(0.5f, visibleMarginY, fixedZ);
        Vector3 topPoint = ViewportToPlanePoint(0.5f, 1f - visibleMarginY, fixedZ);

        float minX = leftPoint.x;
        float maxX = rightPoint.x;
        float minY = Mathf.Max(bottomPoint.y, minWorldY);
        float maxY = topPoint.y;

        for (int i = 0; i < 40; i++)
        {
            float x = Random.Range(minX, maxX);
            float y = Random.Range(minY, maxY);

            Vector3 candidate = new Vector3(x, y, fixedZ);

            float dx = Mathf.Abs(candidate.x - currentPos.x);
            float dy = Mathf.Abs(candidate.y - currentPos.y);

            if (dx >= minWorldXChange && dy >= minWorldYChange)
                return candidate;
        }

        float fallbackX = currentPos.x < (minX + maxX) * 0.5f ? maxX : minX;
        float fallbackY = Mathf.Clamp(currentPos.y + (currentPos.y < (minY + maxY) * 0.5f ? minWorldYChange : -minWorldYChange), minY, maxY);

        return new Vector3(fallbackX, fallbackY, fixedZ);
    }

    private Vector3 ViewportToPlanePoint(float viewportX, float viewportY, float worldZ)
    {
        float camToPlane = worldZ - mainCamera.transform.position.z;
        Vector3 point = mainCamera.ViewportToWorldPoint(new Vector3(viewportX, viewportY, camToPlane));
        point.z = worldZ;
        return point;
    }
}