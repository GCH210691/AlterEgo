using System.Collections;
using UnityEngine;

/// <summary>
/// Phase 2 behavior for the Sandworm boss. Activates once
/// <see cref="SandwormController.OnEnterPhase2"/> fires (i.e. all body segments are dead and only
/// the head remains).
///
/// Spec:
///   * Head is already in this mode during the 10s invulnerability window — the player gets a
///     visible tell without the head being a free target.
///   * Movement: stop the path-following loop, fly the head to random points in an air zone.
///   * Aim: head always looks at the player (reuses <see cref="SandwormHeadAim.BeginAimingAtPlayer"/>).
///   * Attack: rapid bursts of 1, 2 or 3 big fast bullets, non-parryable.
///   * Continues until <see cref="SandwormHead"/> dies. No separate HP — phase 2 HP IS the head's HP,
///     and the 10s invuln is enforced by collider-disable inside <see cref="SandwormController"/>,
///     so there's no conflict with the existing damage routing.
/// </summary>
public class SandwormPhase2Behavior : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private SandwormController controller;
    [Tooltip("Movement script to stop when phase 2 begins. Auto-located if null.")]
    [SerializeField] private SandwormMovement movement;
    [SerializeField] private SandwormHeadAim headAim;
    [SerializeField] private PlayerHitReceiver playerHitReceiver;
    [SerializeField] private string playerTag = "Player";

    [Header("Flight Zone")]
    [Tooltip("Camera used to keep flight targets on-screen. Defaults to Camera.main if null.")]
    [SerializeField] private Camera flightCamera;
    [Tooltip("Viewport margin (0..0.5) — keeps the head this far in from each screen edge so it " +
             "doesn't fly to the very corners. 0.1 = 10% margin on every side.")]
    [SerializeField, Range(0f, 0.45f)] private float viewportMargin = 0.12f;
    [Tooltip("World Z the head's flight path is locked to (the boss's gameplay plane).")]
    [SerializeField] private float fixedZ = 60f;
    [Tooltip("Fallback flight AABB used only if no camera is available. Otherwise ignored.")]
    [SerializeField] private float fallbackXMin = -100f;
    [SerializeField] private float fallbackXMax = 100f;
    [SerializeField] private float fallbackYMin = 12f;
    [SerializeField] private float fallbackYMax = 32f;
    [Tooltip("Head fly speed (units/sec).")]
    [SerializeField] private float flySpeed = 22f;
    [Tooltip("Min distance between consecutive flight targets so the head doesn't pick a point " +
             "too close to where it already is. Expressed as a fraction of the viewport diagonal " +
             "in world units when a camera is used (0.25 = quarter of the visible diagonal).")]
    [SerializeField, Range(0.05f, 0.6f)] private float minHopViewportFraction = 0.25f;
    [Tooltip("Once the head is within this distance of its target, pick a new one.")]
    [SerializeField] private float arriveThreshold = 1.5f;
    [Tooltip("Optional pause between hops, on top of arrival.")]
    [SerializeField] private float hopPauseMin = 0.15f;
    [SerializeField] private float hopPauseMax = 0.45f;

    [Header("Bullets")]
    [SerializeField] private EnemyProjectile bulletPrefab;
    [Tooltip("Distance ahead of the head's snout where bullets spawn. The head's forward is its " +
             "+up axis (muzzle.up) due to the rotationOffsetEuler convention used for the head visual.")]
    [SerializeField] private float muzzleOffset = 2f;
    [SerializeField] private float bulletSpeed = 95f;
    [SerializeField] private float bulletLifetime = 4f;
    [Tooltip("Random spread (degrees) added to each bullet so a multi-bullet burst fans out a touch.")]
    [SerializeField] private float bulletSpreadDegrees = 3f;
    [SerializeField] private EnemyAttackInfo bulletAttackInfo = new EnemyAttackInfo
    {
        attackName = "Sandworm Big Bullet",
        damage = 2,
        isParryable = false,
        ignoreDashInvulnerability = false
    };

    [Header("Burst Pacing")]
    [Tooltip("Burst sizes the boss will randomly pick from. Default favors 1s and 2s with occasional 3s.")]
    [SerializeField] private int[] burstSizes = new int[] { 1, 1, 2, 2, 3 };
    [Tooltip("Delay between bullets within a single burst.")]
    [SerializeField] private float intraBurstDelay = 0.12f;
    [Tooltip("Random pause between bursts.")]
    [SerializeField] private float burstGapMin = 0.55f;
    [SerializeField] private float burstGapMax = 1.1f;

    [Header("Debug")]
    [SerializeField] private bool logEvents = true;

    private bool active;
    private Coroutine flyRoutine;
    private Coroutine shootRoutine;

    private void Awake()
    {
        if (controller == null) controller = GetComponent<SandwormController>();
        if (movement == null) movement = GetComponent<SandwormMovement>();
        if (playerHitReceiver == null && !string.IsNullOrEmpty(playerTag))
        {
            var go = GameObject.FindGameObjectWithTag(playerTag);
            if (go != null) playerHitReceiver = go.GetComponentInChildren<PlayerHitReceiver>();
        }
        if (controller != null) controller.OnEnterPhase2 += HandleEnterPhase2;
    }

    private void OnDestroy()
    {
        if (controller != null) controller.OnEnterPhase2 -= HandleEnterPhase2;
    }

    private void HandleEnterPhase2(SandwormController _)
    {
        if (active) return;
        active = true;

        // Resolve aim component lazily — head is set on the controller.
        if (headAim == null && controller != null && controller.Head != null)
            headAim = controller.Head.GetComponent<SandwormHeadAim>();

        // Stop the path-following main loop. We fly the head ourselves now.
        if (movement != null) movement.StopAllCoroutines();

        // Make sure the chain isn't held; the body is gone so this is a no-op for segments,
        // but it also clears any held-state on the head's own follower.
        if (controller != null) controller.ExitHold();

        if (headAim != null) headAim.BeginAimingAtPlayer();

        if (logEvents) Debug.Log("[Sandworm] Phase 2 behavior engaged. Head is flying + shooting.");

        flyRoutine = StartCoroutine(FlyLoop());
        shootRoutine = StartCoroutine(ShootLoop());
    }

    private IEnumerator FlyLoop()
    {
        if (controller == null || controller.Head == null) yield break;
        Transform headT = controller.Head.transform;

        while (true)
        {
            Vector3 target = PickFlightTarget(headT.position);
            yield return FlyTo(headT, target);

            float pause = Random.Range(hopPauseMin, hopPauseMax);
            if (pause > 0f) yield return new WaitForSeconds(pause);
        }
    }

    private Vector3 PickFlightTarget(Vector3 from)
    {
        // Resolve camera lazily — Camera.main can become valid mid-game (e.g. after scene load).
        if (flightCamera == null) flightCamera = Camera.main;

        // Compute the world-space bounds of the on-screen region at z = fixedZ. Using the camera
        // ensures the flight zone matches whatever the player actually sees, instead of relying
        // on hand-tuned AABBs that drift out of sync with the framing.
        float xMin, xMax, yMin, yMax;
        if (flightCamera != null && TryGetViewportBounds(out xMin, out xMax, out yMin, out yMax))
        {
            // shrink by margin
            float w = xMax - xMin;
            float h = yMax - yMin;
            xMin += w * viewportMargin;
            xMax -= w * viewportMargin;
            yMin += h * viewportMargin;
            yMax -= h * viewportMargin;
        }
        else
        {
            xMin = fallbackXMin; xMax = fallbackXMax;
            yMin = fallbackYMin; yMax = fallbackYMax;
        }

        // Min hop distance scales with the visible diagonal so the boss feels like it traverses
        // a meaningful portion of the screen each hop, regardless of camera framing.
        float diag = Mathf.Sqrt((xMax - xMin) * (xMax - xMin) + (yMax - yMin) * (yMax - yMin));
        float minHop = diag * minHopViewportFraction;
        float minHopSq = minHop * minHop;

        Vector3 candidate = from;
        for (int i = 0; i < 8; i++)
        {
            float x = Random.Range(xMin, xMax);
            float y = Random.Range(yMin, yMax);
            candidate = new Vector3(x, y, fixedZ);
            if ((candidate - from).sqrMagnitude >= minHopSq)
                return candidate;
        }
        // If we couldn't find a far-enough point in 8 tries (e.g. boss is mid-screen and the
        // viewport is small), force a hop in a random direction at exactly minHop distance,
        // then clamp into the on-screen rectangle so we don't shoot off the side.
        float ang = Random.Range(0f, Mathf.PI * 2f);
        float fx = Mathf.Cos(ang) * minHop;
        float fy = Mathf.Sin(ang) * minHop;
        return new Vector3(
            Mathf.Clamp(from.x + fx, xMin, xMax),
            Mathf.Clamp(from.y + fy, yMin, yMax),
            fixedZ);
    }

    /// <summary>
    /// Project the four screen corners onto the z = fixedZ plane and return their XY bounds.
    /// Works for both perspective and orthographic cameras.
    /// </summary>
    private bool TryGetViewportBounds(out float xMin, out float xMax, out float yMin, out float yMax)
    {
        xMin = xMax = yMin = yMax = 0f;
        if (flightCamera == null) return false;

        float zDist = fixedZ - flightCamera.transform.position.z;
        if (zDist <= 0.01f) return false; // camera is at/behind the gameplay plane

        Vector3 bl = flightCamera.ViewportToWorldPoint(new Vector3(0f, 0f, zDist));
        Vector3 br = flightCamera.ViewportToWorldPoint(new Vector3(1f, 0f, zDist));
        Vector3 tl = flightCamera.ViewportToWorldPoint(new Vector3(0f, 1f, zDist));
        Vector3 tr = flightCamera.ViewportToWorldPoint(new Vector3(1f, 1f, zDist));

        xMin = Mathf.Min(Mathf.Min(bl.x, br.x), Mathf.Min(tl.x, tr.x));
        xMax = Mathf.Max(Mathf.Max(bl.x, br.x), Mathf.Max(tl.x, tr.x));
        yMin = Mathf.Min(Mathf.Min(bl.y, br.y), Mathf.Min(tl.y, tr.y));
        yMax = Mathf.Max(Mathf.Max(bl.y, br.y), Mathf.Max(tl.y, tr.y));
        return true;
    }

    private IEnumerator FlyTo(Transform headT, Vector3 target)
    {
        // Constant-speed fly with a soft arrival so we never overshoot the threshold.
        while (true)
        {
            Vector3 p = headT.position;
            Vector3 delta = target - p;
            float distSq = delta.sqrMagnitude;
            if (distSq <= arriveThreshold * arriveThreshold) yield break;

            float step = flySpeed * Time.deltaTime;
            if (step * step >= distSq)
            {
                headT.position = target;
                yield break;
            }
            headT.position = p + delta.normalized * step;
            yield return null;
        }
    }

    private IEnumerator ShootLoop()
    {
        if (bulletPrefab == null)
        {
            Debug.LogWarning("[SandwormPhase2Behavior] bulletPrefab not assigned — phase 2 won't shoot.");
            yield break;
        }
        if (controller == null || controller.Head == null) yield break;

        Transform muzzle = controller.Head.transform;

        while (true)
        {
            int burst = PickBurstSize();
            for (int i = 0; i < burst; i++)
            {
                FireOne(muzzle);
                if (i < burst - 1 && intraBurstDelay > 0f)
                    yield return new WaitForSeconds(intraBurstDelay);
            }

            float gap = Random.Range(burstGapMin, burstGapMax);
            yield return new WaitForSeconds(gap);
        }
    }

    private int PickBurstSize()
    {
        if (burstSizes == null || burstSizes.Length == 0) return 1;
        return Mathf.Max(1, burstSizes[Random.Range(0, burstSizes.Length)]);
    }

    private void FireOne(Transform muzzle)
    {
        if (playerHitReceiver == null) return;

        // muzzle.up is the head's forward (head visual uses rotationOffsetEuler=(90,0,0)).
        Vector3 origin = muzzle.position + muzzle.up * muzzleOffset;
        Vector3 dir = (playerHitReceiver.transform.position - origin).normalized;

        if (bulletSpreadDegrees > 0f)
        {
            Vector3 right = Vector3.Cross(dir, Vector3.up).normalized;
            if (right.sqrMagnitude < 0.0001f) right = Vector3.right;
            Vector3 up = Vector3.Cross(right, dir).normalized;
            float yaw = Random.Range(-bulletSpreadDegrees, bulletSpreadDegrees);
            float pitch = Random.Range(-bulletSpreadDegrees, bulletSpreadDegrees);
            dir = Quaternion.AngleAxis(yaw, up) * Quaternion.AngleAxis(pitch, right) * dir;
            dir.Normalize();
        }

        var bullet = Object.Instantiate(bulletPrefab, origin, Quaternion.identity);
        bullet.Initialize(dir, bulletSpeed, bulletLifetime, bulletAttackInfo, controller.transform);
    }
}
