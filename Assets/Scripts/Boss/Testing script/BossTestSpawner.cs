using System.Collections.Generic;
using UnityEngine;
using TMPro;

public class BossTestSpawner : MonoBehaviour
{
    [Header("Boss List")]
    [SerializeField] private List<GameObject> bossPrefabs = new List<GameObject>();

    [Header("Spawn Setup")]
    [SerializeField] private Transform spawnPoint;
    [SerializeField] private bool destroyOldBossBeforeSpawn = true;

    [Header("Optional UI")]
    [SerializeField] private TMP_Dropdown bossDropdown;

    private GameObject currentBossInstance;
    private int selectedBossIndex = 0;

    private void Start()
    {
        RefreshDropdown();
    }

    public void RefreshDropdown()
    {
        if (bossDropdown == null)
            return;

        bossDropdown.ClearOptions();

        List<TMP_Dropdown.OptionData> options = new List<TMP_Dropdown.OptionData>();

        for (int i = 0; i < bossPrefabs.Count; i++)
        {
            string bossName = bossPrefabs[i] != null ? bossPrefabs[i].name : $"Missing Boss {i}";
            options.Add(new TMP_Dropdown.OptionData(bossName));
        }

        bossDropdown.AddOptions(options);

        if (bossPrefabs.Count > 0)
        {
            selectedBossIndex = Mathf.Clamp(selectedBossIndex, 0, bossPrefabs.Count - 1);
            bossDropdown.value = selectedBossIndex;
            bossDropdown.RefreshShownValue();
        }
    }

    public void SetSelectedBoss(int index)
    {
        if (bossPrefabs == null || bossPrefabs.Count == 0)
            return;

        selectedBossIndex = Mathf.Clamp(index, 0, bossPrefabs.Count - 1);
    }

    public void SpawnSelectedBoss()
    {
        if (bossPrefabs == null || bossPrefabs.Count == 0)
        {
            Debug.LogWarning("BossTestSpawner: No boss prefabs assigned.");
            return;
        }

        if (spawnPoint == null)
        {
            Debug.LogWarning("BossTestSpawner: No spawn point assigned.");
            return;
        }

        GameObject selectedPrefab = bossPrefabs[selectedBossIndex];

        if (selectedPrefab == null)
        {
            Debug.LogWarning("BossTestSpawner: Selected boss prefab is missing.");
            return;
        }

        if (destroyOldBossBeforeSpawn && currentBossInstance != null)
        {
            Destroy(currentBossInstance);
        }

        currentBossInstance = Instantiate(
            selectedPrefab,
            spawnPoint.position,
            spawnPoint.rotation
        );

        Debug.Log("Spawned boss: " + selectedPrefab.name);
    }

    public void ClearCurrentBoss()
    {
        if (currentBossInstance != null)
        {
            Destroy(currentBossInstance);
            currentBossInstance = null;
        }
    }

    public void SpawnBossByIndex(int index)
    {
        SetSelectedBoss(index);
        SpawnSelectedBoss();
    }
}