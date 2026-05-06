using System.Collections;
using UnityEngine;

/// <summary>
/// Drives the head's transform through a fixed movement cycle:
///
///   RiseToIdle -> SurfaceIdle -> DiveDown -> [UndergroundTravel -> Arc] x N -> UndergroundTravel -> (loop)
///
/// The body segments follow the head's position history via SandwormFollower, so we only ever
/// move the head — segments track automatically.
///
/// At Start() we snap the entire worm to a vertical column underground (head at top, body
/// extending downward). That seed shape is chosen so that:
///   - During RiseToIdle, the body trails the head straight up.
///   - During SurfaceIdle the body sits in a vertical column from head=y20 down through y=0
///     into the underground — automatically producing the "half submerged" idle pose.
///   - During Dive/Arc the body follows the head's path with the standard snake delay.
/// </summary>
public class SandwormMovement : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private SandwormController controller;
    [SerializeField] private Transform headTransform;

    [Header("Plane")]
    [SerializeField] private float groundY = 0f;
    [SerializeField] private float fixedZ = 60f;

    [Header("Idle")]
    [SerializeField] private float surfaceIdleHeight = 20f;
    [SerializeField] private float surfaceIdleDuration = 10.5f;

    [Header("Underground")]
    [SerializeField] private float undergroundDepth = 8f;
    [SerializeField] private float undergroundDuration = 3.0f;
    // Body length is ~ segments * segmentSpacing = 8 * 10.2 = 82 units. Per-arc head travel
    // must exceed this for segments to spread out along the path instead of bunching.
    [SerializeField] private float minXShift = 80f;
    [SerializeField] private float maxXShift = 120f;
    [SerializeField] private float xMin = -120f;
    [SerializeField] private float xMax = 120f;

    [Header("Dive / Rise")]
    [SerializeField] private float diveDuration = 2.5f;
    [SerializeField] private float riseDuration = 2.5f;

    [Header("Arc")]
    [SerializeField] private float arcDuration = 3.0f;
    [SerializeField] private float arcPeakHeight = 25f;
    [SerializeField] private int arcsBetweenIdle = 2;

    [Header("Body Layout")]
    [Tooltip("World-space distance between consecutive segments. Used to seed the initial " +
             "underground column and pre-fill follower history. Must equal the prefab's LOCAL " +
             "spacing × root scale (1.7 × 6 ≈ 10.2 for the default Sandworm prefab).")]
    [SerializeField] private float segmentSpacing = 10.2f;

    [Header("Aim")]
    [Tooltip("Reference to the head's SandwormHeadAim component. Auto-located on Start if null.")]
    [SerializeField] private SandwormHeadAim headAim;
    [Tooltip("Attack coordinator. Auto-located on Start if null. If null, idle phases just hold.")]
    [SerializeField] private SandwormAttacks attacks;
    [Tooltip("Seconds before SurfaceIdle ends to start returning the head toward the dive direction.")]
    [SerializeField] private float lookBackBeforeDive = 1.2f;

    [Header("Debug")]
    [SerializeField] private bool logStateChanges = true;

    private Coroutine routine;
    private float pendingDiveDirSign = 1f; // +1 or -1; resolved at idle start, consumed at dive

    private void Start()
    {
        if (controller == null) controller = GetComponent<SandwormController>();
        if (headTransform == null && controller != null && controller.Head != null)
            headTransform = controller.Head.transform;
        if (headAim == null && controller != null && controller.Head != null)
            headAim = controller.Head.GetComponent<SandwormHeadAim>();
        if (attacks == null) attacks = GetComponent<SandwormAttacks>();

        if (controller == null || headTransform == null)
        {
            Debug.LogError("[SandwormMovement] Missing references — disabling.");
            enabled = false;
            return;
        }

        SeedUndergroundColumn();
        PropagateSpacingToFollowers();
        // PreFillAllHistory is now a no-op on the new SandwormFollower (rigid-distance follow
        // model has no history buffer). Kept for backward compatibility.
        controller.PreFillAllHistory(Vector3.down, segmentSpacing);

        // Default head rotation mode: follow travel direction. SurfaceIdleRoutine swaps in
        // player-tracking + dive-pre-aim, then swaps back when idle ends.
        if (headAim != null) headAim.BeginFollowingTravel();

        routine = StartCoroutine(MainLoop());
    }

    /// <summary>
    /// Push this script's segmentSpacing into every follower so the whole chain agrees on
    /// rigid distance. Without this the follower's per-component default would override the
    /// movement script's intent.
    /// </summary>
    private void PropagateSpacingToFollowers()
    {
        var head = controller.Head;
        if (head != null)
        {
            var hf = head.GetComponent<SandwormFollower>();
            if (hf != null) hf.SetSegmentSpacing(segmentSpacing);
        }
        var segs = controller.GetBodySegments();
        for (int i = 0; i < segs.Count; i++)
        {
            if (segs[i] == null) continue;
            var sf = segs[i].GetComponent<SandwormFollower>();
            if (sf != null) sf.SetSegmentSpacing(segmentSpacing);
        }
    }

    /// <summary>
    /// Snap head + all body segments into a vertical column at the head's current XZ,
    /// underground. This is the canonical "spawn" pose; the rise routine pulls them up.
    /// </summary>
    private void SeedUndergroundColumn()
    {
        Vector3 baseXZ = headTransform.position;
        float topY = groundY - undergroundDepth;
        headTransform.position = new Vector3(baseXZ.x, topY, fixedZ);

        var segs = controller.GetBodySegments();
        for (int i = 0; i < segs.Count; i++)
        {
            if (segs[i] == null) continue;
            float y = topY - (i + 1) * segmentSpacing;
            segs[i].transform.position = new Vector3(baseXZ.x, y, fixedZ);
        }
    }

    private IEnumerator MainLoop()
    {
        while (true)
        {
            Log("RiseToIdle");
            yield return RiseToIdleRoutine();

            Log("SurfaceIdle");
            yield return SurfaceIdleRoutine();

            Log("DiveDown");
            yield return DiveDownRoutine();
            yield return WaitForTailUnderground();

            for (int i = 0; i < arcsBetweenIdle; i++)
            {
                Log($"UndergroundTravel ({i + 1}/{arcsBetweenIdle + 1})");
                yield return UndergroundTravelRoutine();
                yield return WaitForTailUnderground();

                Log($"ArcAboveGround ({i + 1}/{arcsBetweenIdle})");
                yield return ArcAboveGroundRoutine();
            }

            Log("UndergroundTravel (final)");
            yield return UndergroundTravelRoutine();
            yield return WaitForTailUnderground();
        }
    }

    private IEnumerator RiseToIdleRoutine()
    {
        Vector3 start = headTransform.position;
        Vector3 end = new Vector3(start.x, surfaceIdleHeight, fixedZ);
        yield return MoveSmooth(start, end, riseDuration);
    }

    private IEnumerator SurfaceIdleRoutine()
    {
        // The follower chain lags by ~ (segments × historySpacing) frames, so by the time the
        // head finishes rising the tail hasn't propagated yet — segments are scattered along
        // the rise path. Snap them into a clean column below the head, then re-prefill history
        // so the upcoming dive transitions smoothly.
        SnapSegmentsToIdleColumn();

        controller.EnterHold();

        // Pick the next dive direction NOW so the head can pre-aim there before idle ends.
        pendingDiveDirSign = PickDiveDirection(headTransform.position.x);

        // Start tracking the player after the aim component's internal delay.
        if (headAim != null) headAim.BeginAimingAtPlayer();

        // Run an attack in parallel with the hold-loop. The attack coordinator schedules its own
        // start delay and termination so it always fits inside the idle window.
        Coroutine attackRoutine = null;
        if (attacks != null) attackRoutine = StartCoroutine(attacks.PerformIdleAttack(surfaceIdleDuration));

        Vector3 holdPos = headTransform.position;
        float elapsed = 0f;
        bool returnedToDive = false;
        while (elapsed < surfaceIdleDuration)
        {
            elapsed += Time.deltaTime;
            headTransform.position = holdPos; // belt-and-suspenders; movement is held by SandwormFollower too

            // When we're within lookBackBeforeDive of idle ending, kick off the slerp back to
            // the dive direction. Runs as its own coroutine so the idle timing isn't blocked.
            if (!returnedToDive && elapsed >= surfaceIdleDuration - lookBackBeforeDive)
            {
                returnedToDive = true;
                if (headAim != null)
                {
                    Vector3 diveDir = new Vector3(pendingDiveDirSign, 0f, 0f);
                    headAim.BeginReturnToDiveDirection(diveDir, lookBackBeforeDive);
                }
            }
            yield return null;
        }

        if (attackRoutine != null) StopCoroutine(attackRoutine); // safety: end any leftover attack
        if (headAim != null) headAim.BeginFollowingTravel();
        controller.ExitHold();
    }

    /// <summary>
    /// Returns +1 or -1 — the X-axis sign the boss will dive toward. Biases away from level edges.
    /// </summary>
    private float PickDiveDirection(float currentX)
    {
        float dir = Random.value > 0.5f ? 1f : -1f;
        if (currentX > xMax - 5f) dir = -1f;
        else if (currentX < xMin + 5f) dir = 1f;
        return dir;
    }

    private IEnumerator DiveDownRoutine()
    {
        // Leap-and-dive: small upward bump, then arc to a new X underground. This makes the
        // dive feel like a "jump to a new spot" instead of sliding straight down on the same X,
        // and lets the body trail along the curved path instead of stacking vertically.
        Vector3 start = headTransform.position;
        // Use the direction picked at idle-start so the head's pre-aim matches the actual dive.
        // If for any reason it's stale (e.g. boss spawned mid-loop), fall back to bias-by-edge.
        float dir = pendingDiveDirSign;
        if (start.x > xMax - 5f) dir = -1f;
        else if (start.x < xMin + 5f) dir = 1f;

        float dist = Random.Range(minXShift, maxXShift);
        float endX = Mathf.Clamp(start.x + dir * dist, xMin, xMax);
        Vector3 end = new Vector3(endX, groundY - undergroundDepth, fixedZ);

        // Peak slightly above the idle height — a quick "rear-up" before diving.
        float midBaseY = (start.y + end.y) * 0.5f;
        float peakDelta = (start.y + 3f) - midBaseY;

        float elapsed = 0f;
        while (elapsed < diveDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / diveDuration);
            float x = Mathf.Lerp(start.x, end.x, t);
            float baseY = Mathf.Lerp(start.y, end.y, t);
            float y = baseY + Mathf.Sin(t * Mathf.PI) * peakDelta;
            headTransform.position = new Vector3(x, y, fixedZ);
            yield return null;
        }
        headTransform.position = end;
    }

    private IEnumerator UndergroundTravelRoutine()
    {
        Vector3 start = headTransform.position;
        float dir = Random.value > 0.5f ? 1f : -1f;
        // bias away from edges
        if (start.x > xMax - 5f) dir = -1f;
        else if (start.x < xMin + 5f) dir = 1f;

        float shift = Random.Range(minXShift, maxXShift) * dir;
        float targetX = Mathf.Clamp(start.x + shift, xMin, xMax);

        Vector3 end = new Vector3(targetX, groundY - undergroundDepth, fixedZ);
        yield return MoveSmooth(start, end, undergroundDuration);
    }

    /// <summary>
    /// After any underground phase, the body tail may still be tracing the previous above-ground
    /// arc — i.e. visibly hovering in mid-air. Keep nudging the head along its current X direction
    /// (reversing at the level edges) until the geometric tail is fully below ground. This guards
    /// the visual contract: when the head is supposed to be hidden, no body segment is showing.
    /// </summary>
    private IEnumerator WaitForTailUnderground()
    {
        const float margin = 1f;       // tail must be at least this far below groundY
        const float speedPerSec = 70f; // X-units / sec while extending travel
        const float maxExtraTime = 8f; // safety: never block forever

        var tail = controller.GetCurrentTail();
        if (tail == null) yield break; // no body left → nothing to hide

        float elapsed = 0f;
        // Pick a starting direction based on which side of the level we're nearer to.
        float dir = headTransform.position.x >= 0f ? -1f : 1f;

        while (elapsed < maxExtraTime)
        {
            tail = controller.GetCurrentTail();
            if (tail == null) yield break;
            if (tail.transform.position.y < groundY - margin) yield break;

            Vector3 p = headTransform.position;
            // Reverse if we hit a level edge so we don't wall-hug.
            if (p.x >= xMax - 1f) dir = -1f;
            else if (p.x <= xMin + 1f) dir = 1f;

            float newX = Mathf.Clamp(p.x + dir * speedPerSec * Time.deltaTime, xMin, xMax);
            // Force head fully underground — no surface peeking while we wait for the tail.
            headTransform.position = new Vector3(newX, groundY - undergroundDepth, fixedZ);

            elapsed += Time.deltaTime;
            yield return null;
        }
    }

    private IEnumerator ArcAboveGroundRoutine()
    {
        Vector3 start = headTransform.position;
        float dir = Random.value > 0.5f ? 1f : -1f;
        if (start.x > xMax - 5f) dir = -1f;
        else if (start.x < xMin + 5f) dir = 1f;

        float arcDist = Random.Range(minXShift, maxXShift);
        float endX = Mathf.Clamp(start.x + dir * arcDist, xMin, xMax);
        Vector3 end = new Vector3(endX, groundY - undergroundDepth, fixedZ);

        float midBaseY = (start.y + end.y) * 0.5f;
        float peakDelta = arcPeakHeight - midBaseY;

        float elapsed = 0f;
        while (elapsed < arcDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / arcDuration);
            float x = Mathf.Lerp(start.x, end.x, t);
            float baseY = Mathf.Lerp(start.y, end.y, t);
            float y = baseY + Mathf.Sin(t * Mathf.PI) * peakDelta;
            headTransform.position = new Vector3(x, y, fixedZ);
            yield return null;
        }
        headTransform.position = end;
    }

    /// <summary>
    /// Force every body segment into a vertical column directly below the head, and re-prefill
    /// each follower's history so the chain looks like a clean snake plunging straight down.
    /// Called at the start of every SurfaceIdle.
    /// </summary>
    private void SnapSegmentsToIdleColumn()
    {
        Vector3 head = headTransform.position;
        var segs = controller.GetBodySegments();
        for (int i = 0; i < segs.Count; i++)
        {
            if (segs[i] == null) continue;
            float y = head.y - (i + 1) * segmentSpacing;
            segs[i].transform.position = new Vector3(head.x, y, fixedZ);
        }
        controller.PreFillAllHistory(Vector3.down, segmentSpacing);
    }

    private IEnumerator MoveSmooth(Vector3 start, Vector3 end, float duration)
    {
        if (duration <= 0f) { headTransform.position = end; yield break; }

        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float eased = 1f - Mathf.Pow(1f - t, 3f); // ease-out cubic
            headTransform.position = Vector3.Lerp(start, end, eased);
            yield return null;
        }
        headTransform.position = end;
    }

    private void Log(string msg)
    {
        if (logStateChanges) Debug.Log($"[Sandworm] {msg}");
    }
}
