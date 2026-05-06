using System.Collections.Generic;
using UnityEngine;

public enum UpgradeType
{
    ProjectileCooldownReduction,
    LaserCooldownReduction,
    LaserDamageIncrease,
    LaserAmmoRegenIncrease,
    LaserMaxAmmoIncrease,
    MaxHPIncrease,
    Heal
}

[System.Serializable]
public class UpgradeDefinition
{
    public string title;
    [TextArea] public string description;
    public UpgradeType type;
    public float value;
}

public class RunUpgradeManager : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private PlayerWeaponManager playerWeaponManager;
    [SerializeField] private PlayerHealth playerHealth;

    [Header("UI")]
    [SerializeField] private GameObject upgradePanel;
    [SerializeField] private UpgradeOptionUI[] optionSlots;

    [Header("Upgrade Pool")]
    [SerializeField] private UpgradeDefinition[] upgradePool;

    private UpgradeDefinition[] currentChoices;
    public bool IsChoosingUpgrade { get; private set; }

    private void Start()
    {
        if (upgradePanel != null)
            upgradePanel.SetActive(false);
    }

    public void ShowRandomChoices()
    {
        if (upgradePool == null || upgradePool.Length < 3)
        {
            Debug.LogWarning("RunUpgradeManager: Need at least 3 upgrades in the pool.");
            return;
        }

        if (upgradePanel == null || optionSlots == null || optionSlots.Length < 3)
        {
            Debug.LogWarning("RunUpgradeManager: Upgrade UI is not set up correctly.");
            return;
        }

        currentChoices = PickRandomUniqueChoices(3);
        if (currentChoices == null || currentChoices.Length < 3)
            return;

        IsChoosingUpgrade = true;
        Time.timeScale = 0f;
        upgradePanel.SetActive(true);

        for (int i = 0; i < optionSlots.Length && i < currentChoices.Length; i++)
        {
            optionSlots[i].Setup(this, currentChoices[i], i);
        }
    }

    public void SelectChoice(int index)
    {
        if (!IsChoosingUpgrade)
            return;

        if (currentChoices == null || index < 0 || index >= currentChoices.Length)
            return;

        ApplyUpgrade(currentChoices[index]);

        upgradePanel.SetActive(false);
        IsChoosingUpgrade = false;
        Time.timeScale = 1f;
    }

    private UpgradeDefinition[] PickRandomUniqueChoices(int count)
    {
        List<int> availableIndices = new List<int>();
        for (int i = 0; i < upgradePool.Length; i++)
            availableIndices.Add(i);

        UpgradeDefinition[] result = new UpgradeDefinition[count];

        for (int i = 0; i < count; i++)
        {
            int randomListIndex = Random.Range(0, availableIndices.Count);
            int chosenPoolIndex = availableIndices[randomListIndex];
            availableIndices.RemoveAt(randomListIndex);

            result[i] = upgradePool[chosenPoolIndex];
        }

        return result;
    }

    private void ApplyUpgrade(UpgradeDefinition upgrade)
    {
        if (upgrade == null)
            return;

        ProjectileWeapon projectile = playerWeaponManager != null ? playerWeaponManager.Projectile : null;
        LaserWeapon laser = playerWeaponManager != null ? playerWeaponManager.Laser : null;

        switch (upgrade.type)
        {
            case UpgradeType.ProjectileCooldownReduction:
                if (projectile != null)
                    projectile.SetFireCooldown(projectile.GetFireCooldown() - upgrade.value);
                break;

            case UpgradeType.LaserCooldownReduction:
                if (laser != null)
                    laser.SetFireCooldown(laser.GetFireCooldown() - upgrade.value);
                break;

            case UpgradeType.LaserDamageIncrease:
                if (laser != null)
                    laser.SetDamage(laser.GetDamage() + Mathf.RoundToInt(upgrade.value));
                break;

            case UpgradeType.LaserAmmoRegenIncrease:
                if (laser != null)
                    laser.SetAmmoRefillPerSecond(laser.GetAmmoRefillPerSecond() + upgrade.value);
                break;

            case UpgradeType.LaserMaxAmmoIncrease:
                if (laser != null)
                    laser.AddMaxAmmo(Mathf.RoundToInt(upgrade.value), true);
                break;

            case UpgradeType.MaxHPIncrease:
                if (playerHealth != null)
                    playerHealth.IncreaseMaxHP(Mathf.RoundToInt(upgrade.value), true);
                break;

            case UpgradeType.Heal:
                if (playerHealth != null)
                    playerHealth.Heal(Mathf.RoundToInt(upgrade.value));
                break;
        }

        Debug.Log("Picked upgrade: " + upgrade.title);
    }
}