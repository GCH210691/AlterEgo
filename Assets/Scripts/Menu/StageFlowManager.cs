using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class StageFlowManager : MonoBehaviour
{
    [Header("Stage Content")]
    [SerializeField] private GameObject[] waveControllerPrefabs;
    [SerializeField] private GameObject bossPrefab;
    [SerializeField] private Transform bossSpawnPoint;

    [Header("Scene References")]
    [SerializeField] private PlayerHealth playerHealth;
    [SerializeField] private EnemyWaveLoopSpawner loopSpawnerToDisable;
    [SerializeField] private GameObject stageClearPanel;
    [SerializeField] private string resultSceneName = "Result";
    [Tooltip("Optional. If left empty, the manager will search the scene at Start.")]
    [SerializeField] private StageRunStats runStats;

    [Header("Timing")]
    [SerializeField] private bool playOnStart = false;
    [SerializeField] private float stageStartDelay = 1f;
    [SerializeField] private float delayBetweenWaves = 1.5f;
    [SerializeField] private float bossWarningDelay = 2f;

    [Header("Upgrades")]
    [Tooltip("Preferred — new ship-aware picker. If assigned, this is used and the legacy manager below is ignored.")]
    [SerializeField] private RunUpgradePicker upgradePicker;
    [Tooltip("Legacy. Kept for migration; leave null on new scenes once 'Upgrade Picker' above is wired up.")]
    [SerializeField] private RunUpgradeManager upgradeManager;
    [SerializeField] private int wavesPerUpgrade = 3;

    private GameObject activeWaveInstance;
    private Boss1Controller activeBoss;
    private bool stageEnded;
    private Coroutine stageRoutine;
    private void Start()
    {
        Time.timeScale = 1f;

        if (stageClearPanel != null)
            stageClearPanel.SetActive(false);

        if (loopSpawnerToDisable != null)
            loopSpawnerToDisable.StopSpawning();

        if (runStats == null)
        {
#if UNITY_2023_1_OR_NEWER
            runStats = FindAnyObjectByType<StageRunStats>();
#else
            runStats = FindObjectOfType<StageRunStats>();
#endif
        }

        if (playOnStart)
            stageRoutine = StartCoroutine(RunStageRoutine());
    }

    public void StartStage()
    {
        if (stageEnded || stageRoutine != null)
            return;

        stageRoutine = StartCoroutine(RunStageRoutine());
    }

    public void ConfigureStage(StageDefinition stageDefinition)
    {
        if (stageDefinition == null)
        {
            Debug.LogWarning("StageFlowManager: ConfigureStage received null stageDefinition.");
            return;
        }

        waveControllerPrefabs = stageDefinition.waveControllerPrefabs;
        bossPrefab = stageDefinition.bossPrefab;
    }

    private IEnumerator RunStageRoutine()
    {
        if (runStats != null) runStats.NotifyStageStarted();

        yield return new WaitForSeconds(stageStartDelay);

        for (int i = 0; i < waveControllerPrefabs.Length; i++)
        {
            if (HasPlayerLost())
                yield break;

            GameObject wavePrefab = waveControllerPrefabs[i];

            if (wavePrefab == null)
            {
                Debug.LogWarning($"StageFlowManager: Wave prefab at index {i} is missing.");
                continue;
            }

            activeWaveInstance = Instantiate(wavePrefab, Vector3.zero, Quaternion.identity);

            Debug.Log($"Started wave {i + 1}");

            while (activeWaveInstance != null)
            {
                if (HasPlayerLost())
                    yield break;

                yield return null;
            }
            bool hasUpgradeSource = upgradePicker != null || upgradeManager != null;
            bool shouldOfferUpgrade = hasUpgradeSource && (i + 1) % wavesPerUpgrade == 0;

            if (shouldOfferUpgrade)
            {
                if (upgradePicker != null)
                {
                    upgradePicker.ShowRandomChoices();
                    yield return new WaitUntil(() => !upgradePicker.IsChoosingUpgrade);
                }
                else
                {
                    upgradeManager.ShowRandomChoices();
                    yield return new WaitUntil(() => !upgradeManager.IsChoosingUpgrade);
                }
            }

            if (i < waveControllerPrefabs.Length - 1)
                yield return new WaitForSeconds(delayBetweenWaves);
        }

        if (HasPlayerLost())
            yield break;

        Debug.Log("Boss warning...");
        yield return new WaitForSeconds(bossWarningDelay);

        SpawnBoss();
        if (runStats != null) runStats.NotifyBossSpawned();

        while (activeBoss != null)
        {
            if (HasPlayerLost())
                yield break;

            yield return null;
        }

        if (!HasPlayerLost())
            StageClear();
    }

    private void SpawnBoss()
    {
        if (bossPrefab == null)
        {
            Debug.LogWarning("StageFlowManager: Boss prefab is missing.");
            return;
        }

        if (bossSpawnPoint == null)
        {
            Debug.LogWarning("StageFlowManager: Boss spawn point is missing.");
            return;
        }

        GameObject bossObject = Instantiate(
            bossPrefab,
            bossSpawnPoint.position,
            bossSpawnPoint.rotation
        );

        activeBoss = bossObject.GetComponent<Boss1Controller>();

        if (activeBoss == null)
        {
            Debug.LogWarning("StageFlowManager: Spawned boss has no Boss1Controller.");
            return;
        }

        activeBoss.OnBossDied += HandleBossDied;

        Debug.Log("Boss fight started.");
    }

    private void HandleBossDied(Boss1Controller deadBoss)
    {
        if (deadBoss != null)
            deadBoss.OnBossDied -= HandleBossDied;

        activeBoss = null;
    }

    private bool HasPlayerLost()
    {
        return playerHealth != null && playerHealth.IsDead;
    }

    private void StageClear()
    {
        stageEnded = true;
        Debug.Log("Stage Clear");
        if (runStats != null) runStats.NotifyStageCleared();
        GameSession.MarkSelectedStageCompleted();

        if (!string.IsNullOrEmpty(resultSceneName))
        {
            StartCoroutine(LoadResultAfterDelay(1.5f));
            return;
        }

        if (stageClearPanel != null)
            stageClearPanel.SetActive(true);
    }

    private System.Collections.IEnumerator LoadResultAfterDelay(float delay)
    {
        yield return new WaitForSecondsRealtime(delay);
        SceneManager.LoadScene(resultSceneName);
    }
}