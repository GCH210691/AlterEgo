using UnityEngine;

public enum SkillChoice
{
    EmpPulse,
    ShieldBurst,
    FireRateBoost
}

public static class GameSession
{
    private const string HighestUnlockedStageKey = "HighestUnlockedStage";
    private static bool initialized;

    public static StageDefinition SelectedStage { get; private set; }
    public static PlayerWeaponManager.WeaponType SelectedWeapon { get; private set; } = PlayerWeaponManager.WeaponType.Projectile;
    public static SkillChoice SelectedSkill { get; private set; } = SkillChoice.EmpPulse;
    public static ShipDefinition SelectedShip { get; private set; }
    public static int HighestUnlockedStage { get; private set; }

    public static void Initialize()
    {
        if (initialized)
            return;

        HighestUnlockedStage = PlayerPrefs.GetInt(HighestUnlockedStageKey, 1);
        initialized = true;
    }

    public static bool IsStageUnlocked(StageDefinition stage)
    {
        Initialize();

        if (stage == null)
            return false;

        if (stage.unlockedByDefault)
            return true;

        return stage.stageId <= HighestUnlockedStage;
    }

    public static void SelectStage(StageDefinition stage)
    {
        Initialize();
        SelectedStage = stage;
    }

    public static void SetSelectedWeapon(PlayerWeaponManager.WeaponType weaponType)
    {
        SelectedWeapon = weaponType;
    }

    public static void SetSelectedSkill(SkillChoice skillChoice)
    {
        SelectedSkill = skillChoice;
    }

    public static void SetSelectedShip(ShipDefinition ship)
    {
        SelectedShip = ship;
        if (ship != null)
            SelectedWeapon = ship.defaultWeapon;
        // Skill is not overridden — EMP is a universal skill for all ships
    }

    public static void MarkSelectedStageCompleted()
    {
        Initialize();

        if (SelectedStage == null)
            return;

        int nextUnlock = SelectedStage.stageId + 1;

        if (nextUnlock > HighestUnlockedStage)
        {
            HighestUnlockedStage = nextUnlock;
            PlayerPrefs.SetInt(HighestUnlockedStageKey, HighestUnlockedStage);
            PlayerPrefs.Save();
        }
    }

    public static void ResetProgressForTesting()
    {
        HighestUnlockedStage = 1;
        PlayerPrefs.SetInt(HighestUnlockedStageKey, HighestUnlockedStage);
        PlayerPrefs.Save();
    }

    // ── Endless Mode ──────────────────────────────────────────
    public static bool IsEndlessMode { get; private set; } = false;

    public static void StartEndlessMode()
    {
        Initialize();
        IsEndlessMode = true;
        SelectedStage = null;
    }

    public static void ClearEndlessMode()
    {
        IsEndlessMode = false;
    }
}