using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Static API for skill-tree state queries and purchases. Wraps
/// <see cref="PlayerProfileService"/>'s node-level storage with per-ship
/// namespacing, prereq enforcement, and coin spend.
///
/// Persistence key format: <c>"ship{shipId}.{nodeId}"</c>.
/// Level is stored as 0 (locked) or 1 (unlocked). The service keeps the
/// existing int-level storage so a future "tiered" rework (e.g. multi-level
/// nodes) can reuse the same backing field without migration.
/// </summary>
public static class SkillTreeService
{
    public static event System.Action<int, string> OnNodeUnlocked; // shipId, nodeId

    public static string MakeStorageKey(int shipId, string nodeId) => $"ship{shipId}.{nodeId}";

    /// <summary>True if the node has been purchased.</summary>
    public static bool IsUnlocked(int shipId, string nodeId)
    {
        if (string.IsNullOrEmpty(nodeId)) return false;
        return PlayerProfileService.GetNodeLevel(MakeStorageKey(shipId, nodeId)) > 0;
    }

    /// <summary>True if every prereq listed on the node is already unlocked.</summary>
    public static bool ArePrereqsMet(SkillTreeDefinition def, in SkillNode node)
    {
        if (def == null) return false;
        if (node.prereqNodeIds == null || node.prereqNodeIds.Length == 0) return true;
        for (int i = 0; i < node.prereqNodeIds.Length; i++)
        {
            if (!IsUnlocked(def.shipId, node.prereqNodeIds[i])) return false;
        }
        return true;
    }

    /// <summary>Whether the player could purchase this node right now (not unlocked, prereqs met, ship level OK, can afford).</summary>
    public static bool CanPurchase(SkillTreeDefinition def, in SkillNode node)
    {
        if (def == null) return false;
        if (IsUnlocked(def.shipId, node.nodeId)) return false;
        if (!ArePrereqsMet(def, node)) return false;
        if (!IsShipLevelMet(def.shipId, node)) return false;
        return PlayerProfileService.Coin >= node.cost;
    }

    /// <summary>True if the active ship is at or above the node's required level (or the node has no requirement).</summary>
    public static bool IsShipLevelMet(int shipId, in SkillNode node)
    {
        if (node.requiredShipLevel <= 1) return true;
        var ship = PlayerProfileService.GetShipProgress(shipId);
        int level = ship.level < 1 ? 1 : ship.level;
        return level >= node.requiredShipLevel;
    }

    /// <summary>
    /// Atomic purchase: validates state, spends coin, marks node unlocked, fires events.
    /// Returns true on success.
    /// </summary>
    public static bool TryPurchase(SkillTreeDefinition def, string nodeId)
    {
        if (def == null || string.IsNullOrEmpty(nodeId)) return false;
        if (!def.TryGetNode(nodeId, out SkillNode node))
        {
            Debug.LogWarning($"SkillTreeService: node '{nodeId}' not found in tree '{def.name}'.");
            return false;
        }
        if (IsUnlocked(def.shipId, nodeId)) return false;
        if (!ArePrereqsMet(def, node))     return false;
        if (!IsShipLevelMet(def.shipId, node)) return false;
        if (!PlayerProfileService.TrySpendCoin(node.cost)) return false;

        PlayerProfileService.SetNodeLevel(MakeStorageKey(def.shipId, nodeId), 1);
        OnNodeUnlocked?.Invoke(def.shipId, nodeId);
        return true;
    }

    /// <summary>All unlocked nodes in this tree (in definition order).</summary>
    public static List<SkillNode> GetUnlockedNodes(SkillTreeDefinition def)
    {
        var result = new List<SkillNode>();
        if (def == null || def.nodes == null) return result;
        for (int i = 0; i < def.nodes.Length; i++)
        {
            if (IsUnlocked(def.shipId, def.nodes[i].nodeId))
                result.Add(def.nodes[i]);
        }
        return result;
    }
}
