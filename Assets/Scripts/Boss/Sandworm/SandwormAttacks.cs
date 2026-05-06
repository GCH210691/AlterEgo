using System.Collections;
using UnityEngine;

/// <summary>
/// Attack coordinator for the Sandworm boss. Each time the boss enters SurfaceIdle,
/// <see cref="SandwormMovement"/> calls <see cref="PerformIdleAttack"/>. This script picks one
/// of the boss's available attacks (currently: laser, with rock barrage to be added in M6) and
/// runs it inside the idle window so it neither starts before the boss has settled nor lingers
/// past the dive.
///
/// Timing: each attack starts <see cref="startDelay"/> seconds after idle begins and ends
/// <see cref="endPad"/> seconds before idle would naturally end, leaving room for the head to
/// pre-aim toward the dive direction.
/// </summary>
public class SandwormAttacks : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private SandwormController controller;
    [Tooltip("Player hit receiver (for damage). Auto-located via tag if null.")]
    [SerializeField] private PlayerHitReceiver playerHitReceiver;
    [SerializeField] private string playerTag = "Player";

    [Header("Timing")]
    [Tooltip("Seconds after SurfaceIdle starts before the attack begins.")]
    [SerializeField] private float startDelay = 1.0f;
    [Tooltip("Seconds before SurfaceIdle ends to terminate the attack. Should be ≥ the head's " +
             "lookBackBeforeDive so the head can re-aim toward the dive without still firing.")]
    [SerializeField] private float endPad = 1.4f;

    [Header("Attack 0: Laser")]
    [SerializeField] private SandwormLaserBeam laserBeamPrefab;
    [SerializeField] private EnemyAttackInfo laserAttackInfo = new EnemyAttackInfo
    {
        attackName = "Sandworm Laser",
        damage = 2,
        isParryable = false,
        ignoreDashInvulnerability = false
    };

    [Header("Attack 1: Rock Barrage")]
    [SerializeField] private SandwormRock rockPrefab;
    [Tooltip("Total number of rocks fired across the attack window.")]
    [SerializeField] private int rockCount = 6;
    [Tooltip("World-space distance ahead of the head's snout where each rock spawns.")]
    [SerializeField] private float rockMuzzleOffset = 2.0f;
    [Tooltip("Initial rock speed (pre-reflect).")]
    [SerializeField] private float rockSpeed = 45f;
    [Tooltip("Each rock's lifetime if it never hits anything.")]
    [SerializeField] private float rockLifetime = 5f;
    [Tooltip("Random angular spread (degrees) added per rock so the barrage isn't a perfect line.")]
    [SerializeField] private float rockSpreadDegrees = 6f;
    [SerializeField] private EnemyAttackInfo rockAttackInfo = new EnemyAttackInfo
    {
        attackName = "Sandworm Rock",
        damage = 1,
        isParryable = true,
        ignoreDashInvulnerability = false
    };

    private void Awake()
    {
        if (controller == null) controller = GetComponent<SandwormController>();
        if (playerHitReceiver == null && !string.IsNullOrEmpty(playerTag))
        {
            var go = GameObject.FindGameObjectWithTag(playerTag);
            if (go != null) playerHitReceiver = go.GetComponentInChildren<PlayerHitReceiver>();
        }
    }

    /// <summary>
    /// Run one attack to fit inside an idle phase of <paramref name="idleDuration"/> seconds.
    /// Yields until the attack ends. Safe to call even if the picked attack isn't implemented
    /// yet — it just waits out the window.
    /// </summary>
    public IEnumerator PerformIdleAttack(float idleDuration)
    {
        float attackDuration = idleDuration - startDelay - endPad;
        if (attackDuration <= 0f) yield break; // idle too short; skip

        if (startDelay > 0f) yield return new WaitForSeconds(startDelay);

        int attack = Random.Range(0, 2);
        switch (attack)
        {
            case 0: yield return LaserAttack(attackDuration); break;
            case 1: yield return RockBarrageAttack(attackDuration); break;
            default: yield return new WaitForSeconds(attackDuration); break;
        }
    }

    private IEnumerator RockBarrageAttack(float duration)
    {
        if (rockPrefab == null || controller == null || controller.Head == null || rockCount <= 0)
        {
            yield return new WaitForSeconds(duration);
            yield break;
        }

        var muzzle = controller.Head.transform;
        // Spread the rocks evenly across the duration but leave a small tail so the last rock
        // fully spawns before the attack window closes.
        float interval = duration / Mathf.Max(1, rockCount);

        for (int i = 0; i < rockCount; i++)
        {
            FireOneRock(muzzle);
            yield return new WaitForSeconds(interval);
        }
    }

    private void FireOneRock(Transform muzzle)
    {
        if (playerHitReceiver == null) return; // no player → no aim

        Vector3 origin = muzzle.position + muzzle.up * rockMuzzleOffset;
        Vector3 dir = (PlayerTargetProvider.ResolvePosition(playerHitReceiver.transform) - origin).normalized;

        // Add a small random spread so a tight-packed barrage doesn't all converge on one point.
        if (rockSpreadDegrees > 0f)
        {
            // Build a perpendicular basis so the spread tilts around the aim axis.
            Vector3 right = Vector3.Cross(dir, Vector3.up).normalized;
            if (right.sqrMagnitude < 0.0001f) right = Vector3.right;
            Vector3 up = Vector3.Cross(right, dir).normalized;

            float yaw = Random.Range(-rockSpreadDegrees, rockSpreadDegrees);
            float pitch = Random.Range(-rockSpreadDegrees, rockSpreadDegrees);
            dir = Quaternion.AngleAxis(yaw, up) * Quaternion.AngleAxis(pitch, right) * dir;
            dir.Normalize();
        }

        var rock = Object.Instantiate(rockPrefab, origin, Quaternion.identity);
        rock.Initialize(
            dir,
            rockSpeed,
            rockLifetime,
            rockAttackInfo,
            controller.transform,
            muzzle); // reflect target = head: parried rocks fly back at the boss head
    }

    private IEnumerator LaserAttack(float duration)
    {
        if (laserBeamPrefab == null || controller == null || controller.Head == null)
            yield break;

        var muzzle = controller.Head.transform;
        var beam = Instantiate(laserBeamPrefab, muzzle.position, muzzle.rotation);
        // Parent so the beam moves with the head. The beam still re-reads muzzle.up each frame
        // for direction; parenting just keeps the scene hierarchy tidy.
        beam.transform.SetParent(muzzle, worldPositionStays: true);
        beam.Activate(muzzle, duration, laserAttackInfo, playerHitReceiver);

        yield return new WaitForSeconds(duration);
    }
}
