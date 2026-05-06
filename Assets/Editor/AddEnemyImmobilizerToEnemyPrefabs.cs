#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// One-shot editor utility: scans every prefab under <c>Assets/Prefabs</c>,
/// and on every prefab whose root carries any enemy mover/shooter component,
/// attaches an <see cref="EnemyImmobilizer"/> if one isn't already there.
///
/// Idempotent — re-running adds nothing if all targets are already wired.
///
/// Run via: <b>AlterEgo → Build → Add EnemyImmobilizer to Enemy Prefabs</b>.
/// </summary>
public static class AddEnemyImmobilizerToEnemyPrefabs
{
    /// <summary>
    /// A prefab counts as "an immobilizable enemy" if its root carries any of
    /// these markers. <see cref="EnemyHealth"/> is the catch-all — it's the
    /// only non-boss <see cref="DamageableTarget"/>, so it cleanly excludes
    /// boss / boss-part prefabs (those use Boss1Part / SandwormHead /
    /// SandwormSegment which are NOT in this list).
    ///
    /// Several enemy prefabs are bare <see cref="EnemyHealth"/> shells whose
    /// movers/shooters are added at runtime by spawner controllers (see
    /// EnemySideTrackerController, EnemyKamikazePackController, etc.). The
    /// immobilizer's freeze list re-queries components dynamically, so adding
    /// it to the shell is enough.
    /// </summary>
    private static readonly System.Type[] EnemyMarkers =
    {
        typeof(EnemyHealth),
        typeof(EnemyFollower),
        typeof(EnemyDropMover),
        typeof(EnemySideTrackerMover),
        typeof(EnemyKamikazeUnit),
        typeof(EnemyMissilePatrolMover),
        typeof(EnemyParryShooter),
        typeof(SnakeEnemyShooter),
        typeof(EnemyTrackingMissileShooter),
    };

    [MenuItem("AlterEgo/Build/Add EnemyImmobilizer to Enemy Prefabs")]
    public static void Run()
    {
        int added = 0, skipped = 0, scanned = 0;
        var touched = new List<string>();

        var guids = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Prefabs" });
        foreach (var guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var root = PrefabUtility.LoadPrefabContents(path);
            if (root == null) continue;

            try
            {
                if (!IsEnemyRoot(root)) continue;

                scanned++;
                if (root.GetComponent<EnemyImmobilizer>() != null) { skipped++; continue; }

                Undo.AddComponent<EnemyImmobilizer>(root);
                PrefabUtility.SaveAsPrefabAsset(root, path);
                added++;
                touched.Add(path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        Debug.Log($"[AddEnemyImmobilizer] Scanned={scanned}, Added={added}, Skipped(already had)={skipped}.");
        foreach (var p in touched)
            Debug.Log($"[AddEnemyImmobilizer]   + {p}");
    }

    private static bool IsEnemyRoot(GameObject root)
    {
        for (int i = 0; i < EnemyMarkers.Length; i++)
            if (root.GetComponent(EnemyMarkers[i]) != null) return true;
        return false;
    }
}
#endif
