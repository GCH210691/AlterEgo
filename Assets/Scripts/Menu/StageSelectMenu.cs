using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class StageSelectMenu : MonoBehaviour
{
    [Header("Stage Data")]
    [SerializeField] private StageDefinition[] stageDefinitions;

    [Header("UI")]
    [SerializeField] private Transform buttonContainer;
    [SerializeField] private StageSelectButtonUI buttonPrefab;

    [Header("Navigation")]
    [SerializeField] private string nextSceneName = "Loadout";
    [SerializeField] private bool sortByStageId = true;

    private void Start()
    {
        GameSession.Initialize();
        BuildStageButtons();
    }

    private void BuildStageButtons()
    {
        if (buttonContainer == null || buttonPrefab == null)
        {
            Debug.LogWarning("StageSelectMenu: buttonContainer or buttonPrefab is missing.");
            return;
        }

        for (int i = buttonContainer.childCount - 1; i >= 0; i--)
        {
            Destroy(buttonContainer.GetChild(i).gameObject);
        }

        if (stageDefinitions == null || stageDefinitions.Length == 0)
            return;

        StageDefinition[] stagesToBuild = (StageDefinition[])stageDefinitions.Clone();

        if (sortByStageId)
        {
            Array.Sort(stagesToBuild, (a, b) =>
            {
                if (a == null && b == null) return 0;
                if (a == null) return 1;
                if (b == null) return -1;
                return a.stageId.CompareTo(b.stageId);
            });
        }

        for (int i = 0; i < stagesToBuild.Length; i++)
        {
            StageDefinition stage = stagesToBuild[i];
            if (stage == null)
                continue;

            bool unlocked = GameSession.IsStageUnlocked(stage);

            StageSelectButtonUI button = Instantiate(buttonPrefab, buttonContainer);
            button.Setup(stage, unlocked, this);
        }

        LayoutRebuilder.ForceRebuildLayoutImmediate(buttonContainer as RectTransform);
    }

    public void TrySelectStage(StageDefinition stage)
    {
        if (stage == null)
            return;

        if (!GameSession.IsStageUnlocked(stage))
            return;

        GameSession.SelectStage(stage);
        SceneManager.LoadScene(nextSceneName);
    }
}