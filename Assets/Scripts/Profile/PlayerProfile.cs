using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Persistent player profile. Serialized as a single JSON blob in PlayerPrefs
/// at key <see cref="PlayerProfileService.SaveKey"/>.
///
/// Schema is forward-extensible: new fields can be added with default values and
/// older saves will load fine (JsonUtility ignores unknown fields and leaves
/// missing fields at their default-initialized values). The
/// <see cref="schemaVersion"/> field exists for explicit migrations when a field
/// changes meaning rather than being added.
///
/// JsonUtility doesn't support Dictionary directly, so map-shaped data is stored
/// as Lists of small [Serializable] entry structs, with cached dictionaries
/// rebuilt on load (see <see cref="PlayerProfileService"/>).
///
/// Step 4 of the upgrade rework: schema is fully defined here; only
/// <see cref="coin"/> is actively read/written in this step.
/// Skill tree (Step 6), ship XP (Step 8), stage stars (Step 5) populate the rest.
/// </summary>
[Serializable]
public class PlayerProfile
{
    public const int CurrentSchemaVersion = 1;

    public int schemaVersion = CurrentSchemaVersion;

    [Tooltip("Soft coin currency for skill tree purchases.")]
    public int coin;

    [Tooltip("Per-skill-tree-node owned level. Key = UpgradeNode id (string).")]
    public List<NodeLevelEntry> nodeLevels = new List<NodeLevelEntry>();

    [Tooltip("Per-ship level + accumulated XP toward next level. Key = ship id (int).")]
    public List<ShipProgressEntry> shipProgress = new List<ShipProgressEntry>();

    [Tooltip("Highest stage the player has unlocked (1-based).")]
    public int highestUnlockedStage = 1;

    [Tooltip("Best score in endless mode.")]
    public int endlessHighScore;

    [Tooltip("Best star rating achieved per stage. Key = stage id (int), value = 0..3.")]
    public List<StageStarsEntry> stageStars = new List<StageStarsEntry>();

    [Serializable]
    public struct NodeLevelEntry
    {
        public string nodeId;
        public int level;
    }

    [Serializable]
    public struct ShipProgressEntry
    {
        public int shipId;
        public int level;
        public int xp;
    }

    [Serializable]
    public struct StageStarsEntry
    {
        public int stageId;
        public int stars; // 0..3
    }
}
