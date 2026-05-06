using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Drives the Result scene UI.
///
/// On Start: reads <see cref="StageRunStats.Final"/>, runs it through
/// <see cref="StageRewardCalculator"/>, persists the rewards via
/// <see cref="PlayerProfileService"/>, and populates the on-screen widgets.
///
/// All UI fields are optional — the controller no-ops on any that are unwired,
/// so a partially-built scene still functions.
///
/// Wire up in inspector:
/// - 3 star icons (any GameObject; controller calls SetActive on them by index).
/// - Stage name TMP, time TMP, damage-taken TMP, coin-earned TMP.
/// - "Continue" button → goes to <see cref="continueSceneName"/> (default main menu).
/// - "Retry" button → reloads the gameplay scene (<see cref="retrySceneName"/>).
/// </summary>
public class ResultSceneController : MonoBehaviour
{
    [Header("Star Icons (wire 3, in order)")]
    [SerializeField] private GameObject[] starIcons;

    [Header("Text Widgets (TMP)")]
    [SerializeField] private TMP_Text stageNameText;
    [SerializeField] private TMP_Text stageTimeText;
    [SerializeField] private TMP_Text bossTimeText;
    [SerializeField] private TMP_Text damageTakenText;
    [SerializeField] private TMP_Text coinEarnedText;
    [SerializeField] private TMP_Text coinTotalText;

    [Header("Buttons")]
    [SerializeField] private Button continueButton;
    [SerializeField] private Button retryButton;
    [SerializeField] private string continueSceneName = "MainMenu";
    [SerializeField] private string retrySceneName = "Gameplay";

    [Header("Behavior")]
    [Tooltip("If true, the result scene will award coins + record stars on Start. Disable for preview.")]
    [SerializeField] private bool applyRewardsOnStart = true;

    private void Start()
    {
        var snapshot = StageRunStats.Final;
        var def      = GameSession.SelectedStage;

        var (stars, coin) = StageRewardCalculator.CalculateAll(snapshot, def);

        if (applyRewardsOnStart && snapshot.cleared && def != null)
        {
            if (coin > 0) PlayerProfileService.AddCoin(coin);
            PlayerProfileService.TryImproveStageStars(def.stageId, stars);

            // Award ship XP based on stars at the ship's CURRENT level
            // (3★=1.5×, 2★=1×, 1★=0.5× of the next-level bar).
            var ship = GameSession.SelectedShip;
            if (ship != null && stars > 0)
            {
                int curLevel = PlayerProfileService.GetShipProgress(ship.shipId).level;
                if (curLevel < 1) curLevel = 1;
                int xpReward = ShipXpCalculator.RewardForStars(stars, curLevel);
                if (xpReward > 0)
                {
                    int gained = PlayerProfileService.AddShipXp(ship.shipId, xpReward);
                    Debug.Log($"[ResultSceneController] Ship {ship.shipId} +{xpReward} xp " +
                              $"({gained} level(s) gained).");
                }
            }
        }

        PopulateUI(snapshot, def, stars, coin);
        WireButtons();
    }

    private void PopulateUI(StageRunStatsSnapshot s, StageDefinition def, int stars, int coin)
    {
        // Stars: enable [0..stars-1], disable the rest.
        if (starIcons != null)
        {
            for (int i = 0; i < starIcons.Length; i++)
            {
                if (starIcons[i] != null)
                    starIcons[i].SetActive(i < stars);
            }
        }

        if (stageNameText   != null) stageNameText.text   = !string.IsNullOrEmpty(s.stageName) ? s.stageName : (def != null ? def.stageName : "");
        if (stageTimeText   != null) stageTimeText.text   = FormatTime(s.stageDurationSec);
        if (bossTimeText    != null) bossTimeText.text    = s.bossDurationSec > 0f ? FormatTime(s.bossDurationSec) : "—";
        if (damageTakenText != null) damageTakenText.text = s.damageTaken.ToString();
        if (coinEarnedText  != null) coinEarnedText.text  = "+" + coin;
        if (coinTotalText   != null) coinTotalText.text   = PlayerProfileService.Coin.ToString();
    }

    private void WireButtons()
    {
        if (continueButton != null)
        {
            continueButton.onClick.RemoveAllListeners();
            continueButton.onClick.AddListener(OnContinue);
        }
        if (retryButton != null)
        {
            retryButton.onClick.RemoveAllListeners();
            retryButton.onClick.AddListener(OnRetry);
        }
    }

    private void OnContinue()
    {
        StageRunStats.ClearFinal();
        if (!string.IsNullOrEmpty(continueSceneName))
            SceneManager.LoadScene(continueSceneName);
    }

    private void OnRetry()
    {
        StageRunStats.ClearFinal();
        if (!string.IsNullOrEmpty(retrySceneName))
            SceneManager.LoadScene(retrySceneName);
    }

    private static string FormatTime(float seconds)
    {
        if (seconds < 0f) return "—";
        int total = Mathf.FloorToInt(seconds);
        int m = total / 60;
        int s = total % 60;
        return $"{m:00}:{s:00}";
    }
}
