#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

/// <summary>
/// Editor-only shortcuts for granting/clearing coin during development so the
/// upgrade screen and skill-tree behaviors can be exercised without grinding
/// missions. Lives under <c>AlterEgo → Debug</c> in the menu bar.
/// </summary>
public static class DebugCoinMenu
{
    private const string MenuRoot = "AlterEgo/Debug/";

    [MenuItem(MenuRoot + "Grant 1,000 Coin")]
    public static void Grant1k() => Grant(1000);

    [MenuItem(MenuRoot + "Grant 10,000 Coin")]
    public static void Grant10k() => Grant(10000);

    [MenuItem(MenuRoot + "Grant 100,000 Coin")]
    public static void Grant100k() => Grant(100000);

    [MenuItem(MenuRoot + "Clear All Coin")]
    public static void ClearCoin()
    {
        int current = PlayerProfileService.Coin;
        if (current > 0) PlayerProfileService.TrySpendCoin(current);
        Debug.Log($"[DebugCoinMenu] Cleared {current} coin → balance: {PlayerProfileService.Coin}");
    }

    [MenuItem(MenuRoot + "Reset All Skill Tree Unlocks")]
    public static void ResetSkillTrees()
    {
        // Skill-tree unlocks live in PlayerProfile.nodeLevels under keys of the
        // form "ship{shipId}.{nodeId}" (see SkillTreeService.MakeStorageKey).
        // Walk every namespaced entry and reset it to 0; SetNodeLevel fires
        // OnNodeLevelChanged so any live UpgradeScreenController repaints.
        var profile = PlayerProfileService.Current;
        if (profile == null || profile.nodeLevels == null)
        {
            Debug.Log("[DebugCoinMenu] No profile loaded — nothing to reset.");
            return;
        }

        // Snapshot ids first; SetNodeLevel mutates the list as it goes.
        var ids = new System.Collections.Generic.List<string>(profile.nodeLevels.Count);
        for (int i = 0; i < profile.nodeLevels.Count; i++)
        {
            string id = profile.nodeLevels[i].nodeId;
            if (!string.IsNullOrEmpty(id) && id.StartsWith("ship"))
                ids.Add(id);
        }

        int cleared = 0;
        for (int i = 0; i < ids.Count; i++)
        {
            if (PlayerProfileService.GetNodeLevel(ids[i]) > 0)
            {
                PlayerProfileService.SetNodeLevel(ids[i], 0);
                cleared++;
            }
        }
        PlayerProfileService.Save();

        // Legacy fallback in case any old PlayerPrefs key was lying around.
        PlayerPrefs.DeleteKey("skilltree_unlocked");
        PlayerPrefs.Save();

        Debug.Log($"[DebugCoinMenu] Reset {cleared} skill-tree unlock(s) " +
                  $"across {ids.Count} known node key(s). " +
                  "Reopen the Upgrade screen to see it refreshed.");
    }

    private static void Grant(int amount)
    {
        PlayerProfileService.AddCoin(amount);
        Debug.Log($"[DebugCoinMenu] +{amount} coin → balance: {PlayerProfileService.Coin}");
    }

    // ── Ship XP / level shortcuts ───────────────────────────────────────────
    // Helpers, then per-ship menu items. All paths share one implementation so
    // adding ship 3+ later is one line each.

    [MenuItem(MenuRoot + "Ship 1/Max Level (50)")]
    public static void Ship1Max()   => SetLevel(1, ShipXpCalculator.MaxLevel);

    [MenuItem(MenuRoot + "Ship 1/+1 Level")]
    public static void Ship1Plus1() => BumpLevel(1, 1);

    [MenuItem(MenuRoot + "Ship 1/Reset to Lv1")]
    public static void Ship1Reset() => SetLevel(1, 1);

    [MenuItem(MenuRoot + "Ship 2/Max Level (50)")]
    public static void Ship2Max()   => SetLevel(2, ShipXpCalculator.MaxLevel);

    [MenuItem(MenuRoot + "Ship 2/+1 Level")]
    public static void Ship2Plus1() => BumpLevel(2, 1);

    [MenuItem(MenuRoot + "Ship 2/Reset to Lv1")]
    public static void Ship2Reset() => SetLevel(2, 1);

    [MenuItem(MenuRoot + "Reset Both Ships to Lv1")]
    public static void ResetBothShips()
    {
        SetLevel(1, 1);
        SetLevel(2, 1);
    }

    private static void SetLevel(int shipId, int level)
    {
        // Setting xp = 0 puts the ship cleanly at the start of the level bar
        // (or at the cap if level == MaxLevel). Fires OnShipProgressChanged
        // so any open Loadout/Upgrade screen repaints.
        level = Mathf.Clamp(level, 1, ShipXpCalculator.MaxLevel);
        PlayerProfileService.SetShipProgress(shipId, level, 0);
        PlayerProfileService.Save();
        var p = PlayerProfileService.GetShipProgress(shipId);
        Debug.Log($"[DebugCoinMenu] Ship {shipId} → level {p.level} (xp 0).");
    }

    private static void BumpLevel(int shipId, int delta)
    {
        var p = PlayerProfileService.GetShipProgress(shipId);
        SetLevel(shipId, (p.level < 1 ? 1 : p.level) + delta);
    }
}
#endif
