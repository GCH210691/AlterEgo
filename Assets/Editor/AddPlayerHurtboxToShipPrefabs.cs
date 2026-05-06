#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

/// <summary>
/// One-shot editor utility: adds a <see cref="PlayerHurtbox"/> component to the
/// same GameObject that owns <see cref="PlayerHitReceiver"/> on each ship prefab.
///
/// Idempotent — re-running does nothing if the component is already present.
/// PlayerHurtbox auto-discovers the collider on Awake, so no extra wiring is
/// required for the base case.
///
/// Run via: <b>AlterEgo → Build → Add PlayerHurtbox to Ship Prefabs</b>.
/// </summary>
public static class AddPlayerHurtboxToShipPrefabs
{
    private static readonly string[] PrefabPaths =
    {
        "Assets/Prefabs/Ships/Player1.prefab",
        "Assets/Prefabs/Ships/Player2.prefab",
    };

    [MenuItem("AlterEgo/Build/Add PlayerHurtbox to Ship Prefabs")]
    public static void Run()
    {
        int added = 0, skipped = 0, missing = 0;

        foreach (var path in PrefabPaths)
        {
            var root = PrefabUtility.LoadPrefabContents(path);
            if (root == null)
            {
                Debug.LogWarning($"[AddPlayerHurtbox] Prefab not found: {path}");
                missing++;
                continue;
            }

            try
            {
                var receiver = root.GetComponentInChildren<PlayerHitReceiver>(true);
                if (receiver == null)
                {
                    Debug.LogWarning($"[AddPlayerHurtbox] {path}: no PlayerHitReceiver. Skipped.");
                    missing++;
                    continue;
                }

                var go = receiver.gameObject;
                if (go.GetComponent<PlayerHurtbox>() != null)
                {
                    Debug.Log($"[AddPlayerHurtbox] {path}: '{go.name}' already has PlayerHurtbox. Skipped.");
                    skipped++;
                    continue;
                }

                Undo.AddComponent<PlayerHurtbox>(go);
                PrefabUtility.SaveAsPrefabAsset(root, path);
                Debug.Log($"[AddPlayerHurtbox] {path}: added PlayerHurtbox to '{go.name}'.");
                added++;
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        Debug.Log($"[AddPlayerHurtbox] Done. Added={added}, Skipped={skipped}, Missing={missing}.");
    }
}
#endif
