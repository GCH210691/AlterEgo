#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Editor menu that generates the two default ship skill trees with the layout
/// the design calls for: leftmost big node = entry; left-side cluster of 3 small
/// (atk/hp/firerate) gates the middle big node; right-side cluster of 3 small
/// (atk/hp/movespeed) gates the rightmost big node. (Progression: left → right.)
/// Node IDs preserve their historical "right/left" suffixes for save-data
/// compatibility — only the visual x-positions are mirrored.
///
/// Costs: small = 100, big = 300 (entry) / 500 (mid) / 800 (final).
///
/// Run via the menu: <b>AlterEgo → Generate Default Skill Trees</b>.
/// Re-running overwrites the assets at <see cref="OutputDir"/>.
/// </summary>
public static class SkillTreeAssetGenerator
{
    private const string OutputDir = "Assets/ScriptableObjects/SkillTrees";

    [MenuItem("AlterEgo/Generate Default Skill Trees")]
    public static void Generate()
    {
        if (!Directory.Exists(OutputDir))
            Directory.CreateDirectory(OutputDir);

        CreateOrReplace(BuildShip1Tree(),  $"{OutputDir}/Ship1SkillTree.asset");
        CreateOrReplace(BuildShip2Tree(),  $"{OutputDir}/Ship2SkillTree.asset");

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log($"[SkillTreeAssetGenerator] Wrote default trees to {OutputDir}/.");
    }

    private static void CreateOrReplace(SkillTreeDefinition newAsset, string path)
    {
        var existing = AssetDatabase.LoadAssetAtPath<SkillTreeDefinition>(path);
        if (existing != null)
        {
            EditorUtility.CopySerialized(newAsset, existing);
            EditorUtility.SetDirty(existing);
            Object.DestroyImmediate(newAsset);
        }
        else
        {
            AssetDatabase.CreateAsset(newAsset, path);
        }
    }

    // ── Ship 1 ──────────────────────────────────────────────────────────────
    private static SkillTreeDefinition BuildShip1Tree()
    {
        var t = ScriptableObject.CreateInstance<SkillTreeDefinition>();
        t.shipId = 1;
        t.nodes  = new[]
        {
            // Right cluster (entry)
            BigNode("big_right", "Killing Spree",
                "On enemy or boss-part kill: +20% fire rate for 5s. Re-killing refreshes the buff.",
                cost: 300, layout: new Vector2(-480, 0),
                kind: SkillNodeKind.BigKillFireRateBuff, prereqs: System.Array.Empty<string>()),

            SmallNode("small_right_top", "+10% ATK",  "Increases all weapon damage by 10%.",
                cost: 100, layout: new Vector2(-240, 120),
                kind: SkillNodeKind.PercentAtk, magnitude: 0.10f,
                prereqs: new[] { "big_right" }),

            SmallNode("small_right_mid", "+10% HP",   "Increases max HP by 10% and heals by the same amount.",
                cost: 100, layout: new Vector2(-240, 0),
                kind: SkillNodeKind.PercentHp, magnitude: 0.10f,
                prereqs: new[] { "big_right" }),

            SmallNode("small_right_bot", "+5% Fire Rate", "Fire 5% faster.",
                cost: 100, layout: new Vector2(-240, -120),
                kind: SkillNodeKind.PercentFireRate, magnitude: 0.05f,
                prereqs: new[] { "big_right" }),

            // Middle big node (gated by right cluster)
            BigNode("big_mid", "Phantom Dodge",
                "When dodging: become near-invisible for 5s (10s cooldown). Enemies attack the last seen position.",
                cost: 500, layout: new Vector2(0, 0),
                kind: SkillNodeKind.BigDodgeInvis,
                prereqs: new[] { "small_right_top", "small_right_mid", "small_right_bot" }),

            // Left cluster (gated by middle big)
            SmallNode("small_left_top", "+10% ATK",  "Increases all weapon damage by 10%.",
                cost: 100, layout: new Vector2(240, 120),
                kind: SkillNodeKind.PercentAtk, magnitude: 0.10f,
                prereqs: new[] { "big_mid" }),

            SmallNode("small_left_mid", "+10% HP",   "Increases max HP by 10% and heals by the same amount.",
                cost: 100, layout: new Vector2(240, 0),
                kind: SkillNodeKind.PercentHp, magnitude: 0.10f,
                prereqs: new[] { "big_mid" }),

            SmallNode("small_left_bot", "+5% Move Speed", "Move 5% faster.",
                cost: 100, layout: new Vector2(240, -120),
                kind: SkillNodeKind.PercentMoveSpeed, magnitude: 0.05f,
                prereqs: new[] { "big_mid" }),

            // Leftmost big (final)
            BigNode("big_left", "Magazine Surge",
                "Killing an enemy with the laser fully refills the magazine.",
                cost: 800, layout: new Vector2(480, 0),
                kind: SkillNodeKind.BigLaserKillRefill,
                prereqs: new[] { "small_left_top", "small_left_mid", "small_left_bot" }),
        };
        return t;
    }

    // ── Ship 2 (Phantom heavy-bullet upgrades) ──────────────────────────────
    private static SkillTreeDefinition BuildShip2Tree()
    {
        var t = ScriptableObject.CreateInstance<SkillTreeDefinition>();
        t.shipId = 2;
        t.nodes  = new[]
        {
            BigNode("big_right", "Concussive Burst",
                "Heavy bullet's blast radius is doubled. Normal enemies caught in the explosion are immobilized for 2s. Boss-like targets take +20% damage from the heavy bullet (immune to immobilize).",
                cost: 300, layout: new Vector2(-480, 0),
                kind: SkillNodeKind.BigShip2Slot1, prereqs: System.Array.Empty<string>()),

            SmallNode("small_right_top", "+10% ATK",  "Increases all weapon damage by 10%.",
                cost: 100, layout: new Vector2(-240, 120),
                kind: SkillNodeKind.PercentAtk, magnitude: 0.10f,
                prereqs: new[] { "big_right" }),

            SmallNode("small_right_mid", "+10% HP",   "Increases max HP by 10%.",
                cost: 100, layout: new Vector2(-240, 0),
                kind: SkillNodeKind.PercentHp, magnitude: 0.10f,
                prereqs: new[] { "big_right" }),

            SmallNode("small_right_bot", "+5% Fire Rate", "Fire 5% faster.",
                cost: 100, layout: new Vector2(-240, -120),
                kind: SkillNodeKind.PercentFireRate, magnitude: 0.05f,
                prereqs: new[] { "big_right" }),

            BigNode("big_mid", "Pressure Surge",
                "Whenever the heavy bullet hits an enemy or boss part, all of your weapons gain +30% damage for 5s. Re-hits refresh the timer.",
                cost: 500, layout: new Vector2(0, 0),
                kind: SkillNodeKind.BigShip2Slot2,
                prereqs: new[] { "small_right_top", "small_right_mid", "small_right_bot" }),

            SmallNode("small_left_top", "+10% ATK",  "Increases all weapon damage by 10%.",
                cost: 100, layout: new Vector2(240, 120),
                kind: SkillNodeKind.PercentAtk, magnitude: 0.10f,
                prereqs: new[] { "big_mid" }),

            SmallNode("small_left_mid", "+10% HP",   "Increases max HP by 10%.",
                cost: 100, layout: new Vector2(240, 0),
                kind: SkillNodeKind.PercentHp, magnitude: 0.10f,
                prereqs: new[] { "big_mid" }),

            SmallNode("small_left_bot", "+5% Move Speed", "Move 5% faster.",
                cost: 100, layout: new Vector2(240, -120),
                kind: SkillNodeKind.PercentMoveSpeed, magnitude: 0.05f,
                prereqs: new[] { "big_mid" }),

            BigNode("big_left", "Funnel Barrage",
                "Pressing the heavy-shot button now fires 6 heavy bullets in a horizontal funnel spread. Each bullet keeps its homing and explosion. Cooldown is unchanged.",
                cost: 800, layout: new Vector2(480, 0),
                kind: SkillNodeKind.BigShip2Slot3,
                prereqs: new[] { "small_left_top", "small_left_mid", "small_left_bot" }),
        };
        return t;
    }

    // ── Builders ────────────────────────────────────────────────────────────
    // Ship-level gates per node id. Spreads progression across L1–L42 so a single
    // lucky run can't max the tree. Same shape for both ships.
    private static int GateForNode(string id) => id switch
    {
        "big_right"        => 1,   // entry — instantly available
        "small_right_top"  => 5,
        "small_right_mid"  => 5,
        "small_right_bot"  => 8,
        "big_mid"          => 12,
        "small_left_top"   => 20,
        "small_left_mid"   => 28,
        "small_left_bot"   => 35,
        "big_left"         => 42,
        _                  => 1,
    };

    private static SkillNode SmallNode(string id, string name, string desc, int cost, Vector2 layout,
                                       SkillNodeKind kind, float magnitude, string[] prereqs)
        => new SkillNode
        {
            nodeId            = id,
            displayName       = name,
            description       = desc,
            cost              = cost,
            prereqNodeIds     = prereqs,
            layoutPosition    = layout,
            isBigNode         = false,
            kind              = kind,
            magnitude         = magnitude,
            requiredShipLevel = GateForNode(id),
        };

    private static SkillNode BigNode(string id, string name, string desc, int cost, Vector2 layout,
                                     SkillNodeKind kind, string[] prereqs)
        => new SkillNode
        {
            nodeId            = id,
            displayName       = name,
            description       = desc,
            cost              = cost,
            prereqNodeIds     = prereqs,
            layoutPosition    = layout,
            isBigNode         = true,
            kind              = kind,
            magnitude         = 0f,
            requiredShipLevel = GateForNode(id),
        };
}
#endif
