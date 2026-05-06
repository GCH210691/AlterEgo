using UnityEngine;

/// <summary>
/// Collects per-run stats during a stage and hands a snapshot off to the result scene.
///
/// Lives in the gameplay scene; <see cref="StageFlowManager"/> drives the lifecycle
/// (NotifyStageStarted / NotifyBossSpawned / NotifyStageCleared). Damage taken is
/// auto-tracked by subscribing to <see cref="PlayerHealth.OnDamageTaken"/>.
///
/// On stage clear, a snapshot is published to the static <see cref="Final"/> field.
/// The result scene reads from there (the gameplay scene unloads before the result
/// scene loads, so we can't pass the live MonoBehaviour through).
/// </summary>
public class StageRunStats : MonoBehaviour
{
    [SerializeField] private PlayerHealth playerHealth;

    /// <summary>Snapshot exposed to the result scene. Cleared when a new stage starts.</summary>
    public static StageRunStatsSnapshot Final { get; private set; }

    private float stageStartTime;
    private float bossSpawnTime;
    private float stageEndTime;
    private bool  bossSpawned;
    private bool  stageEnded;

    private int totalDamageTaken;

    private void Awake()
    {
        if (playerHealth == null)
        {
#if UNITY_2023_1_OR_NEWER
            playerHealth = FindAnyObjectByType<PlayerHealth>();
#else
            playerHealth = FindObjectOfType<PlayerHealth>();
#endif
        }
        if (playerHealth != null)
            playerHealth.OnDamageTaken += HandleDamageTaken;
    }

    private void OnDestroy()
    {
        if (playerHealth != null)
            playerHealth.OnDamageTaken -= HandleDamageTaken;
    }

    private void HandleDamageTaken(int amount)
    {
        if (stageEnded) return;
        totalDamageTaken += Mathf.Max(0, amount);
    }

    // ── Lifecycle hooks called by StageFlowManager ──────────────────────────

    public void NotifyStageStarted()
    {
        stageStartTime   = Time.time;
        totalDamageTaken = 0;
        bossSpawned      = false;
        stageEnded       = false;
        bossSpawnTime    = 0f;
        stageEndTime     = 0f;
    }

    public void NotifyBossSpawned()
    {
        if (bossSpawned) return;
        bossSpawned   = true;
        bossSpawnTime = Time.time;
    }

    public void NotifyStageCleared()
    {
        if (stageEnded) return;
        stageEnded   = true;
        stageEndTime = Time.time;

        Final = new StageRunStatsSnapshot
        {
            stageId            = GameSession.SelectedStage != null ? GameSession.SelectedStage.stageId : 0,
            stageName          = GameSession.SelectedStage != null ? GameSession.SelectedStage.stageName : "",
            damageTaken        = totalDamageTaken,
            stageDurationSec   = stageEndTime - stageStartTime,
            bossDurationSec    = bossSpawned ? (stageEndTime - bossSpawnTime) : -1f,
            cleared            = true,
        };
    }

    /// <summary>Manual reset (e.g. retry on result scene before re-entering gameplay).</summary>
    public static void ClearFinal() => Final = default;
}

/// <summary>Plain-data snapshot — survives the scene transition.</summary>
public struct StageRunStatsSnapshot
{
    public int    stageId;
    public string stageName;
    public int    damageTaken;
    public float  stageDurationSec;
    public float  bossDurationSec;  // -1 if boss never spawned
    public bool   cleared;
}
