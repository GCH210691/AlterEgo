using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Top-level coordinator for the Sandworm boss.
/// Owns the segment chain (head + body) and applies the inverse-chain damage rule:
/// any damage delivered to the head while body segments exist is rerouted to the
/// current tail segment. When the last body segment dies the boss enters Phase 2
/// (head invulnerable for a configurable window, then damageable directly).
///
/// Movement and attack patterns are NOT handled here — that's split into
/// SandwormMovement / SandwormAttacks (later milestones).
/// </summary>
public class SandwormController : MonoBehaviour
{
    [Header("Segments")]
    [SerializeField] private SandwormHead head;
    [Tooltip("Body segments ordered from closest-to-head (index 0) to tail (last index). " +
             "Damage is routed to the LAST entry that's still alive.")]
    [SerializeField] private List<SandwormSegment> bodySegments = new();

    [Header("Phase 2")]
    [Tooltip("After the final body segment dies, the head stays invulnerable for this many seconds " +
             "before Phase 2 starts (gives the player time to read the transition).")]
    [SerializeField] private float headInvulnDuration = 10f;

    [Header("Debug")]
    [SerializeField] private bool logEvents = true;

    public bool HasBodySegments
    {
        get
        {
            for (int i = 0; i < bodySegments.Count; i++)
            {
                if (bodySegments[i] != null && !bodySegments[i].IsDead)
                    return true;
            }
            return false;
        }
    }

    public bool IsHeadInvulnerable { get; private set; }
    public SandwormHead Head => head;

    public event Action<SandwormController> OnEnterPhase2;
    public event Action<SandwormController> OnHeadVulnerable;
    public event Action<SandwormController> OnBossDied;

    private void Awake()
    {
        if (head != null)
            head.SetController(this);

        for (int i = 0; i < bodySegments.Count; i++)
        {
            if (bodySegments[i] != null)
                bodySegments[i].SetController(this);
        }
    }

    /// <summary>Returns the underlying body segment list (live reference). Used by movement to
    /// seed positions; do not mutate from outside.</summary>
    public List<SandwormSegment> GetBodySegments() => bodySegments;

    /// <summary>Pre-fill the position history of every follower (head + each segment) with a
    /// straight line extending in <paramref name="backwardDir"/> from each follower's current
    /// position. This avoids the chain visually collapsing on frame 1.</summary>
    public void PreFillAllHistory(Vector3 backwardDir, float spacing)
    {
        // Total path length needed = (segments + buffer) * spacing so each follower in the
        // chain can resolve GetPositionAtDistance(spacing) without running off the polyline.
        float chainLen = (bodySegments.Count + 2) * spacing;

        if (head != null)
        {
            var hf = head.GetComponent<SandwormFollower>();
            if (hf != null) hf.SeedPath(backwardDir, chainLen);
        }

        for (int i = 0; i < bodySegments.Count; i++)
        {
            if (bodySegments[i] == null) continue;
            var sf = bodySegments[i].GetComponent<SandwormFollower>();
            // Each segment only needs path data long enough for the NEXT segment to query
            // GetPositionAtDistance(spacing). Use chainLen as a generous upper bound.
            if (sf != null) sf.SeedPath(backwardDir, chainLen);
        }
    }

    /// <summary>Freeze every follower in place (no movement, no history recording). Used during
    /// the surface idle phase so the half-submerged column pose is preserved.</summary>
    public void EnterHold()
    {
        if (head != null)
        {
            var hf = head.GetComponent<SandwormFollower>();
            if (hf != null) hf.EnterHold();
        }
        for (int i = 0; i < bodySegments.Count; i++)
        {
            if (bodySegments[i] == null) continue;
            var sf = bodySegments[i].GetComponent<SandwormFollower>();
            if (sf != null) sf.EnterHold();
        }
    }

    /// <summary>Resume normal follower behaviour after an EnterHold.</summary>
    public void ExitHold()
    {
        if (head != null)
        {
            var hf = head.GetComponent<SandwormFollower>();
            if (hf != null) hf.ExitHold();
        }
        for (int i = 0; i < bodySegments.Count; i++)
        {
            if (bodySegments[i] == null) continue;
            var sf = bodySegments[i].GetComponent<SandwormFollower>();
            if (sf != null) sf.ExitHold();
        }
    }

    /// <summary>Returns the last alive body segment, or null if all are dead.</summary>
    public SandwormSegment GetCurrentTail()
    {
        for (int i = bodySegments.Count - 1; i >= 0; i--)
        {
            if (bodySegments[i] != null && !bodySegments[i].IsDead)
                return bodySegments[i];
        }
        return null;
    }

    /// <summary>Called by a SandwormSegment when its HP reaches zero.</summary>
    public void NotifySegmentDied(SandwormSegment seg)
    {
        if (seg == null) return;

        bodySegments.Remove(seg);

        if (logEvents)
            Debug.Log($"[Sandworm] Segment died ({seg.name}). Remaining body segments: {bodySegments.Count}");

        if (!HasBodySegments)
        {
            EnterPhase2();
        }
    }

    /// <summary>Called by SandwormHead when its own HP is depleted (Phase 2 only).</summary>
    public void NotifyHeadDied(SandwormHead h)
    {
        if (logEvents)
            Debug.Log("[Sandworm] Head destroyed — boss dead.");

        OnBossDied?.Invoke(this);
        Destroy(gameObject);
    }

    private void EnterPhase2()
    {
        if (logEvents)
            Debug.Log($"[Sandworm] Entering Phase 2. Head invulnerable for {headInvulnDuration}s.");

        OnEnterPhase2?.Invoke(this);

        IsHeadInvulnerable = true;
        if (head != null)
            head.SetCollidersEnabled(false);

        StartCoroutine(HeadInvulnRoutine());
    }

    private IEnumerator HeadInvulnRoutine()
    {
        yield return new WaitForSeconds(headInvulnDuration);

        IsHeadInvulnerable = false;
        if (head != null)
            head.SetCollidersEnabled(true);

        if (logEvents)
            Debug.Log("[Sandworm] Head is now vulnerable.");

        OnHeadVulnerable?.Invoke(this);
    }
}
