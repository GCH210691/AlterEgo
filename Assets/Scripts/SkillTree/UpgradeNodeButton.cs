using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Runtime view for one skill node on the upgrade screen. Spawned and laid out
/// by <see cref="UpgradeScreenController"/>. Holds a reference to its definition
/// node and reports clicks back to the controller for selection / purchase.
/// </summary>
public class UpgradeNodeButton : MonoBehaviour
{
    public string NodeId { get; private set; }
    public bool   IsBig  { get; private set; }

    private Button   button;
    private Image    background;
    private TMP_Text label;

    // Visual state colors (kept private — could be exposed later via ScriptableObject theme).
    private static readonly Color colorUnlocked   = new Color(0.30f, 0.85f, 0.40f, 1f); // green
    private static readonly Color colorAffordable = new Color(0.95f, 0.85f, 0.30f, 1f); // amber
    private static readonly Color colorLocked     = new Color(0.45f, 0.45f, 0.45f, 1f); // grey
    private static readonly Color colorPrereqFail = new Color(0.25f, 0.25f, 0.25f, 1f); // dark grey
    private static readonly Color colorLevelLock  = new Color(0.35f, 0.30f, 0.55f, 1f); // muted purple — "needs more ship level"

    public enum VisualState { Unlocked, Affordable, Locked, PrereqFail, LevelLocked }

    public void Init(string nodeId, string displayName, bool isBig, System.Action onClick)
    {
        NodeId = nodeId;
        IsBig  = isBig;

        button     = GetComponent<Button>();
        background = GetComponent<Image>();
        label      = GetComponentInChildren<TMP_Text>();

        if (label != null) label.text = displayName;

        if (button != null)
        {
            button.onClick.RemoveAllListeners();
            if (onClick != null) button.onClick.AddListener(() => onClick());
        }
    }

    public void SetVisualState(VisualState state)
    {
        if (background == null) return;

        background.color = state switch
        {
            VisualState.Unlocked    => colorUnlocked,
            VisualState.Affordable  => colorAffordable,
            VisualState.Locked      => colorLocked,
            VisualState.PrereqFail  => colorPrereqFail,
            VisualState.LevelLocked => colorLevelLock,
            _                       => colorLocked,
        };

        // Selecting a node should always work so the player can read why it's
        // locked. Only fully-blocking states (prereq missing) disable the click.
        if (button != null)
            button.interactable = state != VisualState.PrereqFail;
    }
}
