using System.Collections;
using UnityEngine;

public class EnemySideTrackerMover : MonoBehaviour
{
    private Camera mainCamera;
    private Transform playerTarget;

    private float activeZ;
    private float entryDuration;
    private float retargetInterval;
    private float retargetMoveDuration;
    private float visibleMarginX;
    private float visibleMarginY;
    private float followRangeX;
    private float followRangeY;

    private Vector3 firstEntryTarget;

    public void Initialize(
        Camera camera,
        Transform player,
        float finalZ,
        Vector3 entryTarget,
        float firstMoveDuration,
        float targetInterval,
        float moveDuration,
        float marginX,
        float marginY,
        float randomRangeX,
        float randomRangeY)
    {
        mainCamera = camera;
        playerTarget = player;
        activeZ = finalZ;
        firstEntryTarget = entryTarget;
        entryDuration = firstMoveDuration;
        retargetInterval = targetInterval;
        retargetMoveDuration = moveDuration;
        visibleMarginX = marginX;
        visibleMarginY = marginY;
        followRangeX = randomRangeX;
        followRangeY = randomRangeY;

        StartCoroutine(MovementRoutine());
    }

    private IEnumerator MovementRoutine()
    {
        yield return MoveToPointSmooth(firstEntryTarget, entryDuration);

        while (true)
        {
            float stayTime = Mathf.Max(0f, retargetInterval - retargetMoveDuration);
            if (stayTime > 0f)
                yield return new WaitForSeconds(stayTime);

            Vector3 nextTarget = GetTrackingTarget();
            yield return MoveToPointSmooth(nextTarget, retargetMoveDuration);
        }
    }

    private Vector3 GetTrackingTarget()
    {
        if (mainCamera == null)
            return transform.position;

        float viewportX;
        float viewportY;

        if (playerTarget != null)
        {
            Vector3 playerView = mainCamera.WorldToViewportPoint(playerTarget.position);

            viewportX = Mathf.Clamp(
                playerView.x + Random.Range(-followRangeX, followRangeX),
                visibleMarginX,
                1f - visibleMarginX
            );

            viewportY = Mathf.Clamp(
                playerView.y + Random.Range(-followRangeY, followRangeY),
                visibleMarginY,
                1f - visibleMarginY
            );
        }
        else
        {
            viewportX = Random.Range(visibleMarginX, 1f - visibleMarginX);
            viewportY = Random.Range(visibleMarginY, 1f - visibleMarginY);
        }

        return ViewportToPlanePoint(viewportX, viewportY, activeZ);
    }

    private IEnumerator MoveToPointSmooth(Vector3 target, float duration)
    {
        Vector3 start = transform.position;
        target.z = activeZ;

        if (duration <= 0f)
        {
            transform.position = target;
            yield break;
        }

        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);

            // Smooth ease in/out
            float eased = t * t * (3f - 2f * t);

            transform.position = Vector3.Lerp(start, target, eased);
            yield return null;
        }

        transform.position = target;
    }

    private Vector3 ViewportToPlanePoint(float viewportX, float viewportY, float worldZ)
    {
        float camToPlane = worldZ - mainCamera.transform.position.z;
        Vector3 point = mainCamera.ViewportToWorldPoint(new Vector3(viewportX, viewportY, camToPlane));
        point.z = worldZ;
        return point;
    }
}