using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Component attached to every enemy prefab. When <see cref="Freeze"/> is
/// invoked, it temporarily disables movement / shooting MonoBehaviours on the
/// same GameObject, then re-enables them on expiry. Used by Ship 2 Slot 1
/// (heavy bullet explode-immobilize).
///
/// Design rules
/// ─────────────
/// • State change is a single boolean flip on each affected component
///   (<c>enabled = false</c>) — no coroutines killed, no transforms snapshotted,
///   so resuming is automatic and safe.
/// • Bosses / boss-parts have <see cref="DamageableTarget.IsBossLike"/> = true
///   and the caller is expected to skip them. This script does not check that
///   itself; it freezes whatever is asked.
/// • Stacking: a second <see cref="Freeze"/> while frozen does NOT re-snapshot
///   (the original list is still suspended). The unfreeze timer is reset to
///   the larger of (remaining, new duration) — i.e. it never shortens an
///   existing freeze.
/// • To extend the freeze list to new enemy types in the future, just add the
///   type to <see cref="MoverTypes"/>; no other code changes needed.
/// </summary>
[DisallowMultipleComponent]
public class EnemyImmobilizer : MonoBehaviour
{
    /// <summary>
    /// MonoBehaviour types that should be suspended during a freeze. Enemy-
    /// authored mover / shooter components only — keep DamageableTarget and
    /// EnemyImmobilizer out of this list.
    /// </summary>
    private static readonly System.Type[] MoverTypes =
    {
        typeof(EnemyFollower),
        typeof(EnemyDropMover),
        typeof(EnemySideTrackerMover),
        typeof(EnemyKamikazeUnit),
        typeof(EnemyMissilePatrolMover),
        typeof(EnemyParryShooter),
        typeof(SnakeEnemyShooter),
        typeof(EnemyTrackingMissileShooter),
    };

    private readonly List<Behaviour> suspended = new();
    private Coroutine unfreezeCo;
    private float unfreezeAtTime;

    public bool IsFrozen { get; private set; }

    /// <summary>
    /// Disable mover / shooter behaviours for <paramref name="duration"/>
    /// seconds. Re-applying while already frozen extends — never shortens —
    /// the timer.
    /// </summary>
    public void Freeze(float duration)
    {
        if (duration <= 0f) return;

        if (!IsFrozen)
        {
            SnapshotAndDisable();
            IsFrozen = true;
        }

        float newEnd = Time.time + duration;
        if (newEnd <= unfreezeAtTime) return;        // never shorten
        unfreezeAtTime = newEnd;

        if (unfreezeCo != null) StopCoroutine(unfreezeCo);
        unfreezeCo = StartCoroutine(UnfreezeAtTimer());
    }

    private IEnumerator UnfreezeAtTimer()
    {
        while (Time.time < unfreezeAtTime) yield return null;
        Unfreeze();
    }

    /// <summary>Restore all suspended components immediately.</summary>
    public void Unfreeze()
    {
        if (!IsFrozen) return;
        for (int i = 0; i < suspended.Count; i++)
        {
            var b = suspended[i];
            if (b != null) b.enabled = true;
        }
        suspended.Clear();
        IsFrozen = false;
        unfreezeCo = null;
        unfreezeAtTime = 0f;
    }

    private void SnapshotAndDisable()
    {
        suspended.Clear();
        for (int i = 0; i < MoverTypes.Length; i++)
        {
            var comps = GetComponents(MoverTypes[i]);
            for (int j = 0; j < comps.Length; j++)
            {
                if (comps[j] is Behaviour b && b.enabled)
                {
                    suspended.Add(b);
                    b.enabled = false;
                }
            }
        }
    }

    private void OnDisable()
    {
        // If the GameObject is being disabled (death / despawn) the suspended
        // list goes with it — no work to do. Reset state so a future Freeze
        // on a pooled object behaves cleanly.
        suspended.Clear();
        IsFrozen = false;
        unfreezeCo = null;
        unfreezeAtTime = 0f;
    }
}
