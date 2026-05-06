using System;
using UnityEngine;

/// <summary>
/// Discriminator for what a skill node does once unlocked.
/// "Percent*" kinds are small-node stat buffs handled generically by the runner.
/// "Big*" kinds are bespoke runtime behaviors per ship; the runner spawns the
/// matching component (Phase B). Keep this enum stable — values are persisted
/// indirectly via the SO that references them.
/// </summary>
public enum SkillNodeKind
{
    None = 0,

    // Small-node stat buffs (route through ShipLoadout virtual hooks).
    PercentAtk        = 1,   // magnitude e.g. 0.10 = +10% atk
    PercentHp         = 2,   // 0.10 = +10% max HP (also heals)
    PercentMoveSpeed  = 3,
    PercentFireRate   = 4,

    // Big-node bespoke behaviors. Phase A: runner logs a TODO; Phase B implements.
    // Ship 1
    BigKillFireRateBuff = 100, // +20% firerate 5s on kill, refreshable
    BigDodgeInvis       = 101, // 5s invis on dodge, 10s cooldown
    BigLaserKillRefill  = 102, // laser kill refills magazine
    // Ship 2 — slots reserved; user will spec these later.
    BigShip2Slot1       = 200,
    BigShip2Slot2       = 201,
    BigShip2Slot3       = 202,
}

/// <summary>
/// One node in a ship's skill tree.
///
/// Identity is the <see cref="nodeId"/> string (unique within a tree). Persistence
/// uses a per-ship namespaced key — see <see cref="SkillTreeService.MakeStorageKey"/>.
/// </summary>
[Serializable]
public struct SkillNode
{
    [Tooltip("Unique within this tree, e.g. 'big_right' or 'small_left_top'. Stable — used as persistence key.")]
    public string nodeId;

    public string displayName;
    [TextArea] public string description;

    [Tooltip("Coin cost to unlock.")]
    public int cost;

    [Tooltip("All listed nodes must be unlocked before this one can be purchased.")]
    public string[] prereqNodeIds;

    [Tooltip("Anchored UI position (pixels) inside the tree root container.")]
    public Vector2 layoutPosition;

    [Tooltip("Visual / size flag. Big nodes draw larger and may carry bespoke behaviors.")]
    public bool isBigNode;

    public SkillNodeKind kind;

    [Tooltip("Magnitude for percent-stat kinds (e.g. 0.10 = +10%). Ignored for big-node kinds.")]
    public float magnitude;

    [Tooltip("Minimum ship level required before this node can be purchased. " +
             "0 or 1 means no extra requirement (always available once prereqs met).")]
    public int requiredShipLevel;
}

/// <summary>
/// Per-ship skill tree authoring asset. One asset per ship — referenced by
/// <see cref="UpgradeScreenController"/> (UI) and <see cref="SkillTreeRunner"/> (gameplay).
/// </summary>
[CreateAssetMenu(fileName = "SkillTree", menuName = "AlterEgo/Skill Tree Definition")]
public class SkillTreeDefinition : ScriptableObject
{
    [Tooltip("Matches ShipDefinition.shipId — used to namespace persistence and pair with the right ship.")]
    public int shipId = 1;

    public SkillNode[] nodes;

    /// <summary>O(n) lookup by node id. Returns true and outputs the node, or false.</summary>
    public bool TryGetNode(string nodeId, out SkillNode node)
    {
        if (nodes != null && !string.IsNullOrEmpty(nodeId))
        {
            for (int i = 0; i < nodes.Length; i++)
            {
                if (nodes[i].nodeId == nodeId) { node = nodes[i]; return true; }
            }
        }
        node = default;
        return false;
    }
}
