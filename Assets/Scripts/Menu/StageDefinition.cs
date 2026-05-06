using UnityEngine;

[CreateAssetMenu(fileName = "StageDefinition", menuName = "Game/Stage Definition")]
public class StageDefinition : ScriptableObject
{
    [Header("Identity")]
    public int stageId = 1;
    public string stageName = "Stage 1";
    [TextArea] public string shortDescription;
    public Sprite previewImage;
    public bool unlockedByDefault = false;

    [Header("Gameplay Content")]
    public GameObject[] waveControllerPrefabs;
    public GameObject bossPrefab;

    [Header("Rewards")]
    [Tooltip("Base coin reward for clearing the stage. Multiplied by the star multiplier.")]
    public int coinReward = 100;

    [Header("Star Thresholds")]
    [Tooltip("How the player earns 2★ and 3★ on this stage. 1★ is granted automatically on clear.")]
    public StageStarThresholds starThresholds = StageStarThresholds.Default();
}

/// <summary>
/// Per-stage thresholds feeding <see cref="StageRewardCalculator"/>.
///
/// Star count = 1 (clear) + (1 if no-damage condition met) + (1 if boss-time condition met).
/// Capped at 3.
/// </summary>
[System.Serializable]
public struct StageStarThresholds
{
    [Tooltip("Maximum damage the player can take across the entire run and still earn the no-damage star. Set to 0 for true 'no-hit'.")]
    public int noDamageStarMaxDamage;

    [Tooltip("Maximum boss-fight duration (seconds, from boss spawn to boss death) to earn the speed star.")]
    public float speedStarMaxBossSeconds;

    public static StageStarThresholds Default() => new StageStarThresholds
    {
        noDamageStarMaxDamage    = 0,
        speedStarMaxBossSeconds  = 30f,
    };
}
