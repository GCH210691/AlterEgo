using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

public class LoadoutMenu : MonoBehaviour
{
    [Header("Navigation")]
    [SerializeField] private string gameplaySceneName = "demoscene";
    [SerializeField] private string stageSelectSceneName = "StageSelect";
    [SerializeField] private string upgradeSceneName = "Upgrade";

    [Header("Ship Selection")]
    [SerializeField] private ShipDefinition[] availableShips;
    [SerializeField] private GameObject[] shipSelectedMarkers; // parallel to availableShips

    [Header("Ship Info Display (read-only, updated by ship selection)")]
    [SerializeField] private TMP_Text shipWeaponText;       // e.g. "STANDARD BULLET" / "HOMING BULLET"
    [SerializeField] private TMP_Text shipUniqueSkillText;  // e.g. "WEAPON SWITCH" / "FIRE RATE BOOST"
    [Tooltip("Optional. Format: 'VANGUARD LVL: 12/50 - 12400/20000 xp'.")]
    [SerializeField] private TMP_Text shipLevelText;

    [Header("Optional UI")]
    [SerializeField] private TMP_Text selectedStageText;
    [SerializeField] private TMP_Text selectedShipNameText;
    [Tooltip("Optional coin balance display in the loadout's top bar.")]
    [SerializeField] private TMP_Text coinText;

    private void Start()
    {
        GameSession.Initialize();

        // Default to first ship if none selected yet
        if (GameSession.SelectedShip == null && availableShips != null && availableShips.Length > 0)
            GameSession.SetSelectedShip(availableShips[0]);

        if (selectedStageText != null)
        {
            if (GameSession.IsEndlessMode)
                selectedStageText.text = "ENDLESS";
            else
                selectedStageText.text = GameSession.SelectedStage != null
                    ? GameSession.SelectedStage.stageName
                    : "No Stage Selected";
        }

        PlayerProfileService.OnCoinChanged += HandleCoinChanged;
        RefreshCoinUI();

        RefreshVisuals();
    }

    private void OnDestroy()
    {
        PlayerProfileService.OnCoinChanged -= HandleCoinChanged;
    }

    private void HandleCoinChanged(int newTotal) => RefreshCoinUI();

    private void RefreshCoinUI()
    {
        if (coinText != null) coinText.text = PlayerProfileService.Coin.ToString();
    }

    public void SelectShip(int index)
    {
        if (availableShips == null || index < 0 || index >= availableShips.Length)
            return;

        GameSession.SetSelectedShip(availableShips[index]);
        RefreshVisuals();
    }

    public void StartMission()
    {
        if (!GameSession.IsEndlessMode && GameSession.SelectedStage == null)
        {
            Debug.LogWarning("LoadoutMenu: No stage selected.");
            return;
        }

        SceneManager.LoadScene(gameplaySceneName);
    }

    /// <summary>
    /// Wire this to the loadout scene's "Upgrades" button to enter the
    /// skill-tree upgrade screen. Returns to this scene when the user backs out.
    /// </summary>
    public void GoToUpgradeScreen()
    {
        if (string.IsNullOrEmpty(upgradeSceneName))
        {
            Debug.LogWarning("LoadoutMenu: upgradeSceneName is empty.");
            return;
        }
        SceneManager.LoadScene(upgradeSceneName);
    }

    public void BackToStageSelect()
    {
        if (GameSession.IsEndlessMode)
        {
            GameSession.ClearEndlessMode();
            SceneManager.LoadScene("MainMenu");
        }
        else
        {
            SceneManager.LoadScene(stageSelectSceneName);
        }
    }

    private void RefreshVisuals()
    {
        var ship = GameSession.SelectedShip;

        // Ship selection markers (highlight the chosen ship button)
        if (shipSelectedMarkers != null)
        {
            for (int i = 0; i < shipSelectedMarkers.Length; i++)
            {
                if (shipSelectedMarkers[i] != null)
                    shipSelectedMarkers[i].SetActive(
                        ship != null && availableShips != null &&
                        i < availableShips.Length && availableShips[i] == ship);
            }
        }

        // Ship name label
        if (selectedShipNameText != null)
            selectedShipNameText.text = ship != null ? ship.shipName : "";

        // Ship weapon info (read-only display — determined by ship, not player choice)
        if (shipWeaponText != null)
        {
            shipWeaponText.text = ship == null ? "" : ship.defaultWeapon switch
            {
                PlayerWeaponManager.WeaponType.Projectile        => "STANDARD BULLET",
                PlayerWeaponManager.WeaponType.Laser             => "LASER BEAM",
                PlayerWeaponManager.WeaponType.TrackingProjectile => "HOMING BULLET",
                _                                                 => ship.defaultWeapon.ToString()
            };
        }

        // Ship unique skill info (read-only display — determined by ship)
        if (shipUniqueSkillText != null)
        {
            shipUniqueSkillText.text = ship == null ? "" : ship.shipId switch
            {
                1 => "LASER",
                2 => "FIRE RATE BOOST",
                _ => "—"
            };
        }

        // Ship level + xp ("VANGUARD LVL: 12/50 - 12400/20000 xp")
        if (shipLevelText != null)
        {
            if (ship == null)
            {
                shipLevelText.text = "";
            }
            else
            {
                var prog  = PlayerProfileService.GetShipProgress(ship.shipId);
                int level = prog.level < 1 ? 1 : prog.level;
                int xp    = Mathf.Max(0, prog.xp);
                int cap   = ShipXpCalculator.MaxLevel;
                string upper = (ship.shipName ?? "").ToUpperInvariant();

                if (level >= cap)
                    shipLevelText.text = $"{upper} LVL: {cap}/{cap} - MAX";
                else
                    shipLevelText.text = $"{upper} LVL: {level}/{cap} - {xp}/{ShipXpCalculator.XpForNext(level)} xp";
            }
        }
    }
}
