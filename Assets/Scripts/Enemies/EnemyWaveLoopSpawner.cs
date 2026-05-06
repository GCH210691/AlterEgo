using System.Collections.Generic;
using UnityEngine;

public class EnemyWaveLoopSpawner : MonoBehaviour
{
    public enum SpawnMode
    {
        Fixed,
        Random,
        Sequence
    }

    [Header("References")]
    public GameObject[] controllerPrefabs;

    [Header("Spawn Type")]
    public SpawnMode spawnMode = SpawnMode.Random;

    [Tooltip("Used when Spawn Mode = Fixed")]
    public int fixedIndex = 0;

    [Header("Spawn Control")]
    public bool autoSpawn = true;
    public bool loopSpawn = true;

    [Min(0.1f)]
    public float firstSpawnDelay = 1f;

    [Min(0.1f)]
    public float intervalBetweenWaves = 5f;

    [Header("Optional Limit")]
    public bool useSpawnLimit = false;
    public int maxSpawnCount = 10;

    [Header("Escalation (Endless Mode)")]
    public bool useEscalation = false;
    public int escalateEveryNWaves = 5;
    public float intervalReductionPerStep = 0.5f;
    public float minimumInterval = 2f;

    [Header("Endless — Per-Wave HP Bonus")]
    [Tooltip("HP added to every spawned enemy per wave step. Wave 1 = base HP, wave 2 = +bonus, wave 3 = +2*bonus, ... Bosses spawned by this spawner pick up the bonus too.")]
    public int hpBonusPerWave = 2;

    [Header("Endless — Run-Pick Upgrades")]
    [Tooltip("Optional. If assigned, the picker is shown every 'wavesPerUpgrade' waves while in endless mode.")]
    public RunUpgradePicker upgradePicker;
    [Min(1)] public int wavesPerUpgrade = 5;

    [Header("Endless — Boss Cycle")]
    [Tooltip("Bosses cycle through this list. Wave 10 spawns [0], wave 20 spawns [1], etc. (mod length). Leave empty to disable.")]
    public GameObject[] endlessBossPrefabs;
    [Tooltip("Where to instantiate bosses. If null, falls back to Vector3.zero.")]
    public Transform endlessBossSpawnPoint;
    [Min(1)] public int wavesPerBoss = 10;
    [Tooltip("If true, normal wave spawning pauses while a boss is alive.")]
    public bool pauseWavesDuringBoss = true;

    private float timer = 0f;
    private int spawnedCount = 0;
    private bool firstSpawnDone = false;
    private int sequenceIndex = 0;
    private GameObject activeEndlessBoss;
    private bool bossWasAlive = false;
    private int bossesSpawned = 0;

    void Update()
    {
        // Endless boss death detection: was alive last frame, gone this frame.
        if (bossWasAlive && activeEndlessBoss == null)
        {
            bossWasAlive = false;
            if (GameSession.IsEndlessMode)
                EndlessScoreTracker.NotifyBossKilled();
        }

        if (!autoSpawn)
            return;

        if (useSpawnLimit && spawnedCount >= maxSpawnCount)
            return;

        if (!HasValidPrefab())
            return;

        // Endless boss in progress → pause wave spawning until it dies.
        if (pauseWavesDuringBoss && GameSession.IsEndlessMode && activeEndlessBoss != null)
            return;

        timer += Time.deltaTime;

        float targetDelay = firstSpawnDone ? intervalBetweenWaves : firstSpawnDelay;

        if (timer >= targetDelay)
        {
            SpawnWave();
            timer = 0f;
            firstSpawnDone = true;

            if (!loopSpawn)
                autoSpawn = false;
        }
    }

    public void SpawnWave()
    {
        GameObject selectedPrefab = GetNextControllerPrefab();

        if (selectedPrefab == null)
            return;

        bool endless = GameSession.IsEndlessMode;

        // Endless: set the per-wave HP bonus BEFORE instantiating, so the
        // wave's enemies pick it up in their Awake. Wave 1 = +0, wave 2 = +N,
        // wave 3 = +2N, ... (use the current count, which is the index of the
        // wave we're about to spawn).
        if (endless)
            EnemyDifficulty.SetWaveHpBonus(hpBonusPerWave * EndlessScoreTracker.WavesSpawned);
        else
            EnemyDifficulty.Reset();

        Instantiate(selectedPrefab, Vector3.zero, Quaternion.identity);
        spawnedCount++;

        // Notify score tracker if in endless mode
        if (endless)
        {
            EndlessScoreTracker.NotifyWaveSpawned();
            HandleEndlessMilestones(EndlessScoreTracker.WavesSpawned);
        }

        // Escalate difficulty every N waves
        if (useEscalation && spawnedCount > 0 && spawnedCount % escalateEveryNWaves == 0)
        {
            intervalBetweenWaves = Mathf.Max(minimumInterval, intervalBetweenWaves - intervalReductionPerStep);
            Debug.Log($"Endless escalation: interval now {intervalBetweenWaves:F1}s");
        }
    }

    /// <summary>
    /// After a wave is spawned in endless mode: trigger run-pick upgrades and
    /// cycle in a boss on the right wave numbers.
    /// </summary>
    private void HandleEndlessMilestones(int waveJustSpawned)
    {
        // Run-pick every N waves.
        if (upgradePicker != null && waveJustSpawned > 0 && waveJustSpawned % wavesPerUpgrade == 0)
            upgradePicker.ShowRandomChoices();

        // Boss every M waves. Bosses cycle through the configured array.
        if (endlessBossPrefabs != null && endlessBossPrefabs.Length > 0
            && waveJustSpawned > 0 && waveJustSpawned % wavesPerBoss == 0)
        {
            SpawnEndlessBoss();
        }
    }

    private void SpawnEndlessBoss()
    {
        // Same HP-bonus pattern: bosses inherit the current wave's bonus too.
        EnemyDifficulty.SetWaveHpBonus(hpBonusPerWave * EndlessScoreTracker.WavesSpawned);

        var prefab = endlessBossPrefabs[bossesSpawned % endlessBossPrefabs.Length];
        if (prefab == null)
        {
            Debug.LogWarning("[EnemyWaveLoopSpawner] Endless boss slot is null. Skipping.");
            return;
        }

        Vector3 pos = endlessBossSpawnPoint != null ? endlessBossSpawnPoint.position : Vector3.zero;
        Quaternion rot = endlessBossSpawnPoint != null ? endlessBossSpawnPoint.rotation : Quaternion.identity;

        activeEndlessBoss = Instantiate(prefab, pos, rot);
        bossWasAlive = true;
        bossesSpawned++;
        Debug.Log($"[EnemyWaveLoopSpawner] Endless boss #{bossesSpawned} ({prefab.name}) spawned at wave {EndlessScoreTracker.WavesSpawned}.");
    }

    public void StopSpawning()
    {
        autoSpawn = false;
    }

    public void StartSpawning()
    {
        autoSpawn = true;
    }

    public void ResetSpawnerCount()
    {
        spawnedCount = 0;
        timer = 0f;
        firstSpawnDone = false;
        sequenceIndex = 0;
        activeEndlessBoss = null;
        bossWasAlive = false;
        bossesSpawned = 0;
        EnemyDifficulty.Reset();
    }

    private bool HasValidPrefab()
    {
        if (controllerPrefabs == null || controllerPrefabs.Length == 0)
            return false;

        for (int i = 0; i < controllerPrefabs.Length; i++)
        {
            if (controllerPrefabs[i] != null)
                return true;
        }

        return false;
    }

    private GameObject GetNextControllerPrefab()
    {
        List<GameObject> validPrefabs = new List<GameObject>();

        for (int i = 0; i < controllerPrefabs.Length; i++)
        {
            if (controllerPrefabs[i] != null)
                validPrefabs.Add(controllerPrefabs[i]);
        }

        if (validPrefabs.Count == 0)
            return null;

        switch (spawnMode)
        {
            case SpawnMode.Fixed:
                return validPrefabs[Mathf.Clamp(fixedIndex, 0, validPrefabs.Count - 1)];

            case SpawnMode.Sequence:
                GameObject sequencePrefab = validPrefabs[sequenceIndex];
                sequenceIndex = (sequenceIndex + 1) % validPrefabs.Count;
                return sequencePrefab;

            case SpawnMode.Random:
            default:
                return validPrefabs[Random.Range(0, validPrefabs.Count)];
        }
    }
}