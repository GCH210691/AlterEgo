using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Path-following chain link. Each follower records its own movement as a polyline of
/// waypoints. The next segment in the chain positions itself by walking backward along
/// the leader's polyline, accumulating arc length, until it has gone exactly
/// <see cref="segmentSpacing"/> units. This means a segment traces the exact same shape
/// its leader drew — corners are preserved, not cut.
///
/// Compared to a "stay D units behind in a straight line" model, this is what makes the
/// body of the worm visually follow the curve of an arc instead of collapsing toward the
/// leader on the chord. Compared to a frame-indexed history buffer, no parameter tuning is
/// needed — the spatial spacing IS the spacing.
///
/// At idle the path is seeded with a virtual line in a chosen direction (e.g. straight down)
/// so segments have somewhere to "be" before the leader has actually traveled. As the leader
/// moves, real waypoints replace the virtual ones from the front of the buffer outward.
///
/// Hold mode freezes both motion and recording during the surface idle phase.
/// </summary>
public class SandwormFollower : MonoBehaviour
{
    [Header("Chain")]
    [SerializeField] private bool isLeader;
    [SerializeField] private SandwormFollower targetToFollow;
    [Tooltip("Arc-length distance kept behind the target along its recorded path.")]
    [SerializeField] private float segmentSpacing = 10.2f;

    [Header("Path Buffer")]
    [Tooltip("Maximum recorded waypoints. Should comfortably exceed " +
             "(chain length / minMoveToRecord) so the tail always finds path data.")]
    [SerializeField] private int maxPathLength = 2000;
    [Tooltip("Minimum distance from the last recorded waypoint before recording a new one. " +
             "Smaller = smoother polyline, more memory.")]
    [SerializeField] private float minMoveToRecord = 0.1f;

    [Header("Rotation")]
    [SerializeField] private bool rotateToTravelDirection = true;
    [SerializeField] private float rotateSpeed = 8f;
    [Tooltip("Applied AFTER LookRotation. Default capsule mesh has its long axis on +Y, so " +
             "(90, 0, 0) makes the capsule lie along the travel direction.")]
    [SerializeField] private Vector3 rotationOffsetEuler = new Vector3(90f, 0f, 0f);

    // path[0] = oldest waypoint, path[Count-1] = newest. Iterate Count-1 -> 0 to walk backward in time.
    private readonly List<Vector3> path = new();
    private Vector3 lastPos;
    private bool isHeld;

    public bool IsLeader => isLeader;

    public void EnterHold() { isHeld = true; }
    public void ExitHold() { isHeld = false; }
    public void SetIsLeader(bool v) { isLeader = v; }
    public void SetTargetToFollow(SandwormFollower t) { targetToFollow = t; }
    public void SetSegmentSpacing(float s) { segmentSpacing = s; }

    /// <summary>
    /// Seed the path with a virtual straight line extending in <paramref name="backwardDir"/>
    /// from the current transform position out to <paramref name="totalDistance"/>. The chain
    /// uses these virtual waypoints to define an idle pose before any real motion exists.
    /// </summary>
    public void SeedPath(Vector3 backwardDir, float totalDistance, int waypoints = 100)
    {
        path.Clear();
        Vector3 here = transform.position;
        if (waypoints < 2) waypoints = 2;
        for (int i = waypoints - 1; i >= 0; i--)
        {
            float d = (i / (float)(waypoints - 1)) * totalDistance;
            path.Add(here + backwardDir * d);
        }
        // After this loop:
        //   path[0]            = farthest back along backwardDir
        //   path[Count - 1]    = current transform position (i = 0)
    }

    /// <summary>
    /// Walk backward from the newest waypoint, accumulating arc length, and return the point
    /// at exactly <paramref name="distance"/> along the polyline. If the path is shorter than
    /// the requested distance, returns the oldest waypoint.
    /// </summary>
    public Vector3 GetPositionAtDistance(float distance)
    {
        if (path.Count == 0) return transform.position;
        if (path.Count == 1 || distance <= 0f) return path[path.Count - 1];

        float accum = 0f;
        for (int i = path.Count - 1; i > 0; i--)
        {
            Vector3 a = path[i];
            Vector3 b = path[i - 1];
            float seg = Vector3.Distance(a, b);
            if (accum + seg >= distance)
            {
                float t = (distance - accum) / seg;
                return Vector3.Lerp(a, b, t);
            }
            accum += seg;
        }
        return path[0]; // ran out of recorded path
    }

    // ---- Backward-compat shims for SandwormController ----
    // The old buffer model used PreFillHistory(); now it just delegates to SeedPath with a
    // generous total length. GetHistoryPoint is no longer meaningful — return current pos.
    public void PreFillHistory(Vector3 backwardDir, float spacing)
    {
        // Generous upper bound: 16 segments * spacing. SandwormController.PreFillAllHistory
        // overrides this with chain-aware values, but this fallback keeps the API stable.
        SeedPath(backwardDir, spacing * 16f);
    }
    public Vector3 GetHistoryPoint(int index) => transform.position;

    private void Awake()
    {
        lastPos = transform.position;
    }

    private void Update()
    {
        if (isHeld)
        {
            lastPos = transform.position;
            return;
        }

        if (!isLeader && targetToFollow != null)
        {
            // Snap directly to the path point — no smoothing — so we faithfully trace the
            // leader's polyline. Smoothing would cut corners and re-introduce the bug.
            transform.position = targetToFollow.GetPositionAtDistance(segmentSpacing);
        }

        if (rotateToTravelDirection)
        {
            Vector3 delta = transform.position - lastPos;
            if (delta.sqrMagnitude > 0.0001f)
            {
                Quaternion target = Quaternion.LookRotation(delta.normalized, Vector3.up)
                                    * Quaternion.Euler(rotationOffsetEuler);
                transform.rotation = Quaternion.Slerp(
                    transform.rotation, target, rotateSpeed * Time.deltaTime);
            }
        }

        lastPos = transform.position;
    }

    private void LateUpdate()
    {
        if (isHeld) return; // freeze recording during idle so the seeded column persists

        Vector3 pos = transform.position;
        float thresholdSq = minMoveToRecord * minMoveToRecord;
        if (path.Count == 0 || (path[path.Count - 1] - pos).sqrMagnitude > thresholdSq)
        {
            path.Add(pos);
            if (path.Count > maxPathLength) path.RemoveAt(0);
        }
    }
}
