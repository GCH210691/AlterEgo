using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

public class GameOverUIManager : MonoBehaviour
{
    [Header("UI")]
    public GameObject gameOverPanel;

    [Header("Endless Score (optional)")]
    [SerializeField] private TMP_Text endlessScoreText;

    private void Start()
    {
        if (gameOverPanel != null)
            gameOverPanel.SetActive(false);
    }

    public void ShowGameOver()
    {
        if (gameOverPanel != null)
            gameOverPanel.SetActive(true);

        // Stop score tracking and show result if in endless mode
        if (GameSession.IsEndlessMode)
        {
            var tracker = FindObjectOfType<EndlessScoreTracker>();
            if (tracker != null) tracker.StopTracking();

            if (endlessScoreText != null)
                endlessScoreText.text =
                    "Waves: " + EndlessScoreTracker.WavesSpawned +
                    "  Best: " + EndlessScoreTracker.HighScore + "\n" +
                    "+" + EndlessScoreTracker.LastCoinAwarded + " coin   " +
                    "+" + EndlessScoreTracker.LastXpAwarded + " XP";
        }
    }

    public void RetryGame()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void BackToStageSelect()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene("StageSelect");
    }

    public void BackToMainMenu()
    {
        GameSession.ClearEndlessMode();
        Time.timeScale = 1f;
        SceneManager.LoadScene("MainMenu");
    }
}
