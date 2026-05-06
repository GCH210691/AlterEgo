using System.Collections;
using UnityEngine;

/// <summary>
/// Controls the head's rotation during the SurfaceIdle phase. The boss surfaces, holds for a
/// short delay, then slowly turns its head to track the player. Just before idle ends the
/// movement controller calls <see cref="ReturnToDiveDirection"/> so the head smoothly reorients
/// toward the X direction it's about to dive in — that way the dive animation starts from a
/// natural pose instead of snapping.
///
/// Driving rotation here is independent of SandwormFollower (which is configured with
/// rotateToTravelDirection=false on the head, so nothing else writes to head.rotation).
/// </summary>
[DisallowMultipleComponent]
public class SandwormHeadAim : MonoBehaviour
{
    [Header("Target")]
    [Tooltip("Player transform. Auto-located via tag \"Player\" if left null.")]
    [SerializeField] private Transform player;
    [SerializeField] private string playerTag = "Player";

    [Header("Aim")]
    [Tooltip("Delay between SurfaceIdle starting and the head beginning to track the player.")]
    [SerializeField] private float aimStartDelay = 0.4f;
    [Tooltip("Slerp speed while tracking. Lower = slower / heavier feel.")]
    [SerializeField] private float trackSlerpSpeed = 1.6f;
    [Tooltip("Slerp speed while returning to dive direction. Slightly faster so the boss is " +
             "facing forward by the time the dive starts.")]
    [SerializeField] private float returnSlerpSpeed = 3.0f;
    [Tooltip("Slerp speed while following the head's travel direction (dive, underground, " +
             "above-ground arc, rise). Higher = head reorients quickly with the path.")]
    [SerializeField] private float travelSlerpSpeed = 8.0f;
    [Tooltip("Minimum per-frame movement (squared) before travel direction is updated. Avoids " +
             "jitter when the head is held in place.")]
    [SerializeField] private float travelMinDeltaSq = 0.0001f;

    [Header("Rotation Offset")]
    [Tooltip("Applied AFTER LookRotation. The head's mesh \"forward\" face may not be +Z. " +
             "Default (90,0,0) maps mesh +Y onto the look-target direction — correct when the " +
             "head's fangs/snout point along +Y on the visual prefab (as in Sphere.prefab).")]
    [SerializeField] private Vector3 rotationOffsetEuler = new Vector3(90f, 0f, 0f);

    private enum AimMode { Off, TrackingPlayer, FollowingTravel }

    private AimMode mode = AimMode.Off;
    private Coroutine activeRoutine;
    private Vector3 lastPos;
    private Vector3 lastTravelDir = Vector3.forward; // cached so we keep facing where we last went

    private void Awake()
    {
        if (player == null && !string.IsNullOrEmpty(playerTag))
        {
            var go = GameObject.FindGameObjectWithTag(playerTag);
            if (go != null) player = go.transform;
        }
        lastPos = transform.position;
    }

    private void LateUpdate()
    {
        // FollowingTravel runs in LateUpdate so we read the head's position AFTER SandwormMovement
        // has moved it for this frame (movement coroutines run during Update).
        if (mode == AimMode.FollowingTravel)
        {
            Vector3 delta = transform.position - lastPos;
            if (delta.sqrMagnitude > travelMinDeltaSq)
                lastTravelDir = delta.normalized;

            Quaternion target = Quaternion.LookRotation(lastTravelDir, Vector3.up)
                                * Quaternion.Euler(rotationOffsetEuler);
            transform.rotation = Quaternion.Slerp(
                transform.rotation, target, travelSlerpSpeed * Time.deltaTime);
        }
        lastPos = transform.position;
    }

    /// <summary>
    /// Called by SandwormMovement at the start of SurfaceIdle. After a short delay the head
    /// begins slowly tracking the player and continues until <see cref="ReturnToDiveDirection"/>
    /// or <see cref="StopAiming"/> is invoked.
    /// </summary>
    public void BeginAimingAtPlayer()
    {
        StopAiming();
        activeRoutine = StartCoroutine(TrackRoutine());
    }

    /// <summary>
    /// Make the head's rotation follow its own travel direction every frame. Should be the
    /// default mode whenever the boss is in motion (dive, underground, arc, rise).
    /// </summary>
    public void BeginFollowingTravel()
    {
        StopAiming();
        mode = AimMode.FollowingTravel;
    }

    /// <summary>
    /// Cancels any tracking and slerps the head toward the dive direction. Owns its own
    /// coroutine so callers don't accidentally race with travel-following.
    /// </summary>
    public void BeginReturnToDiveDirection(Vector3 diveDir, float maxSeconds = 1.0f)
    {
        StopAiming();
        activeRoutine = StartCoroutine(ReturnRoutine(diveDir, maxSeconds));
    }

    private IEnumerator ReturnRoutine(Vector3 diveDir, float maxSeconds)
    {
        if (diveDir.sqrMagnitude < 0.0001f) { activeRoutine = null; yield break; }

        Quaternion target = Quaternion.LookRotation(diveDir.normalized, Vector3.up)
                            * Quaternion.Euler(rotationOffsetEuler);

        float t = 0f;
        while (t < maxSeconds)
        {
            transform.rotation = Quaternion.Slerp(
                transform.rotation, target, returnSlerpSpeed * Time.deltaTime);
            if (Quaternion.Angle(transform.rotation, target) < 1.5f) break;
            t += Time.deltaTime;
            yield return null;
        }
        activeRoutine = null;
    }

    public void StopAiming()
    {
        mode = AimMode.Off;
        if (activeRoutine != null) { StopCoroutine(activeRoutine); activeRoutine = null; }
    }

    private IEnumerator TrackRoutine()
    {
        if (aimStartDelay > 0f) yield return new WaitForSeconds(aimStartDelay);

        mode = AimMode.TrackingPlayer;
        while (mode == AimMode.TrackingPlayer)
        {
            if (player != null)
            {
                Vector3 dir = PlayerTargetProvider.ResolvePosition(player) - transform.position;
                if (dir.sqrMagnitude > 0.01f)
                {
                    Quaternion target = Quaternion.LookRotation(dir.normalized, Vector3.up)
                                        * Quaternion.Euler(rotationOffsetEuler);
                    transform.rotation = Quaternion.Slerp(
                        transform.rotation, target, trackSlerpSpeed * Time.deltaTime);
                }
            }
            yield return null;
        }
        activeRoutine = null;
    }
}
