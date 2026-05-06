using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// One card on the upgrade-pick screen. Generic — knows nothing about which manager
/// drives it. Callers fill in the title/description/icon/frame-color/click-handler.
///
/// Backwards-compat overload kept so the legacy <see cref="RunUpgradeManager"/> still
/// drives scenes that haven't been migrated to <see cref="RunUpgradePicker"/> yet.
/// </summary>
public class UpgradeOptionUI : MonoBehaviour
{
    [Header("UI")]
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text descriptionText;
    [SerializeField] private Image iconImage;     // optional
    [SerializeField] private Image rarityFrame;   // optional — tinted by rarity
    [SerializeField] private Button selectButton;

    private Action onSelected;

    /// <summary>Generic setup. Used by <see cref="RunUpgradePicker"/>.</summary>
    public void Setup(string title, string description, Sprite icon, Color frameColor, Action onClick)
    {
        onSelected = onClick;

        if (titleText != null) titleText.text = title;
        if (descriptionText != null) descriptionText.text = description;

        if (iconImage != null)
        {
            iconImage.sprite = icon;
            iconImage.enabled = icon != null;
        }
        if (rarityFrame != null) rarityFrame.color = frameColor;

        if (selectButton != null)
        {
            selectButton.onClick.RemoveAllListeners();
            selectButton.onClick.AddListener(OnSelected);
        }
    }

    /// <summary>
    /// Legacy setup for the old <see cref="RunUpgradeManager"/> + <see cref="UpgradeDefinition"/>
    /// pipeline. Kept until all scenes have migrated to the new picker.
    /// </summary>
    public void Setup(RunUpgradeManager manager, UpgradeDefinition data, int index)
    {
        Setup(
            data != null ? data.title : "?",
            data != null ? data.description : "",
            null,
            Color.white,
            () => { if (manager != null) manager.SelectChoice(index); });
    }

    private void OnSelected()
    {
        onSelected?.Invoke();
    }
}
