using UnityEngine;

/// <summary>
/// Reads the active ship's skill tree, finds the unlocked nodes, and applies
/// each one to the live <see cref="ShipLoadout"/> (small nodes) or spawns the
/// appropriate runtime behavior component (big nodes).
///
/// Phase A: small-node stat buffs are fully wired. Big-node behaviors log a
/// "TODO" and are no-ops until Phase B (Ship 1's three big skills are
/// gameplay-heavy and need PlayerTargetProvider + enemy-death events first).
///
/// Usage: call <see cref="Apply"/> from <see cref="GameplaySceneBootstrap"/>
/// after the active ship is bound. Static call so no scene component needed.
/// </summary>
public static class SkillTreeRunner
{
    /// <summary>
    /// Apply every unlocked node in <paramref name="tree"/> to the live ship.
    /// Safe to call with null arguments — logs and no-ops.
    /// </summary>
    public static void Apply(SkillTreeDefinition tree, ShipLoadout loadout)
    {
        if (tree == null)    { Debug.Log("[SkillTreeRunner] No tree assigned for active ship — skipping."); return; }
        if (loadout == null) { Debug.LogWarning("[SkillTreeRunner] Loadout is null — cannot apply nodes."); return; }

        if (tree.nodes == null) return;

        int applied = 0;
        for (int i = 0; i < tree.nodes.Length; i++)
        {
            var node = tree.nodes[i];
            if (!SkillTreeService.IsUnlocked(tree.shipId, node.nodeId)) continue;

            if (ApplyOne(node, loadout)) applied++;
        }

        Debug.Log($"[SkillTreeRunner] Applied {applied} unlocked node(s) for ship {tree.shipId}.");
    }

    private static bool ApplyOne(in SkillNode node, ShipLoadout loadout)
    {
        switch (node.kind)
        {
            // ── Small nodes — generic stat buffs through ShipLoadout ──────────
            case SkillNodeKind.PercentAtk:
                loadout.AddPercentAtk(node.magnitude);
                return true;

            case SkillNodeKind.PercentHp:
                loadout.AddPercentHp(node.magnitude);
                return true;

            case SkillNodeKind.PercentMoveSpeed:
                loadout.AddPercentMoveSpeed(node.magnitude);
                return true;

            case SkillNodeKind.PercentFireRate:
                loadout.AddPercentFireRate(node.magnitude);
                return true;

            // ── Big nodes — runtime behavior components attached to the ship ──
            case SkillNodeKind.BigKillFireRateBuff:
                EnsureBehavior<KillFireRateBuffBehavior>(loadout);
                return true;

            case SkillNodeKind.BigDodgeInvis:
                EnsureBehavior<DodgeInvisBehavior>(loadout);
                return true;

            case SkillNodeKind.BigLaserKillRefill:
                EnsureBehavior<LaserKillAmmoRefillBehavior>(loadout);
                return true;

            // Ship 2 big nodes — Phantom heavy-bullet upgrades.
            case SkillNodeKind.BigShip2Slot1:
                EnsureBehavior<Ship2HeavyExplodeImmobilizeBehavior>(loadout);
                return true;

            case SkillNodeKind.BigShip2Slot2:
                EnsureBehavior<Ship2HeavyHitDamageBuffBehavior>(loadout);
                return true;

            case SkillNodeKind.BigShip2Slot3:
                EnsureBehavior<Ship2HeavyFunnelBehavior>(loadout);
                return true;

            case SkillNodeKind.None:
            default:
                Debug.LogWarning($"[SkillTreeRunner] Node '{node.nodeId}' has kind None or unknown ({node.kind}). Skipped.");
                return false;
        }
    }

    /// <summary>
    /// Adds a behavior component to the ship's GameObject if it isn't already
    /// present. Idempotent — re-applying the tree is safe.
    /// </summary>
    private static void EnsureBehavior<T>(ShipLoadout loadout) where T : Component
    {
        if (loadout == null) return;
        var existing = loadout.gameObject.GetComponent<T>();
        if (existing == null) loadout.gameObject.AddComponent<T>();
    }
}
