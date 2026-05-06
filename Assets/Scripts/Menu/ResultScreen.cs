using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

public class ResultScreen : MonoBehaviour
{
    [Header("UI")]
    [SerializeField] private TMP_Text resultTitleText;
    [SerializeField] private TMP_Text stageNameText;
    [SerializeField] private GameObject nextStageButton;

    [Header("Stage List (for Next Stage check)")]
    [SerializeField] private StageDefinition[] stageDefinitions;

    [Header("Navigation")]
    [SerializeField] private string stageSelectSceneName = "StageSelect";
    [SerializeField] private string gameplaySceneName    = "demoscene";

    private void Start()
    {
        if (resultTitleText != null)
            resultTitleText.text = "STAGE CLEAR";

        if (stageNameText != null && GameSession.SelectedStage != null)
            stageNameText.text = GameSession.SelectedStage.stageName;

        // Show Next Stage button only if a next unlocked stage exists in the definitions list
        if (nextStageButton != null)
            nextStageButton.SetActive(HasNextStage());
    }

    private bool HasNextStage()
    {
        if (GameSession.SelectedStage == null || stageDefinitions == null)
            return false;

        int nextId = GameSession.SelectedStage.stageId + 1;

        foreach (var stage in stageDefinitions)
        {
            if (stage != null && stage.stageId == nextId && GameSession.IsStageUnlocked(stage))
                return true;
        }

        return false;
    }

    public void GoToNextStage()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(stageSelectSceneName);
    }

    public void Retry()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(gameplaySceneName);
    }

    public void BackToStageSelect()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(stageSelectSceneName);
    }
}
