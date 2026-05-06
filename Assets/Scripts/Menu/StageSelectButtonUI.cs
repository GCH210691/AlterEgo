using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class StageSelectButtonUI : MonoBehaviour
{
    [SerializeField] private Button selectButton;
    [SerializeField] private TMP_Text stageNameText;
    [SerializeField] private TMP_Text descriptionText;
    [SerializeField] private Image previewImage;
    [SerializeField] private GameObject lockedOverlay;
    [SerializeField] private TMP_Text lockedText;

    private StageDefinition stageDefinition;
    private StageSelectMenu ownerMenu;

    public void Setup(StageDefinition stageData, bool isUnlocked, StageSelectMenu menu)
    {
        stageDefinition = stageData;
        ownerMenu = menu;

        if (stageNameText != null)
            stageNameText.text = stageData != null ? stageData.stageName : "Missing Stage";

        if (descriptionText != null)
            descriptionText.text = stageData != null ? stageData.shortDescription : "";

        if (previewImage != null)
        {
            previewImage.sprite = stageData != null ? stageData.previewImage : null;
            previewImage.enabled = previewImage.sprite != null;
        }

        if (lockedOverlay != null)
            lockedOverlay.SetActive(!isUnlocked);

        if (lockedText != null)
            lockedText.text = isUnlocked ? "" : "Locked";

        if (selectButton != null)
        {
            selectButton.interactable = isUnlocked;
            selectButton.onClick.RemoveAllListeners();
            selectButton.onClick.AddListener(OnPressed);
        }
    }

    private void OnPressed()
    {
        if (ownerMenu != null && stageDefinition != null)
            ownerMenu.TrySelectStage(stageDefinition);
    }
}