using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Drives the Upgrade scene: ship-tab switcher, programmatically built node
/// buttons laid out from the <see cref="SkillTreeDefinition"/>, prereq-line
/// drawing, detail panel, and purchase flow.
///
/// Required scene wiring (see Phase A setup notes):
///   * <see cref="treeRoot"/>          — RectTransform centered in canvas; nodes spawn here.
///   * <see cref="shipTrees"/>         — one SkillTreeDefinition per ship.
///   * <see cref="shipTabButtons"/>    — parallel array; clicking switches active tree.
///   * <see cref="coinText"/>          — TMP text reflecting <see cref="PlayerProfileService.Coin"/>.
///   * <see cref="nodeNameText"/>, <see cref="nodeDescText"/>, <see cref="nodeCostText"/> —
///     details panel; updated when a node is selected.
///   * <see cref="purchaseButton"/>    — clickable when selection is affordable + prereq-met.
///   * <see cref="backButton"/>        — returns to <see cref="loadoutSceneName"/>.
///
/// Node buttons are constructed programmatically (Image + TMP child + Button)
/// so no per-node prefab is required.
/// </summary>
public class UpgradeScreenController : MonoBehaviour
{
    [Header("Navigation")]
    [SerializeField] private string loadoutSceneName = "Loadout";
    [SerializeField] private Button backButton;

    [Header("Trees")]
    [Tooltip("One per ship. Index parallel to shipTabButtons.")]
    [SerializeField] private SkillTreeDefinition[] shipTrees;
    [SerializeField] private Button[] shipTabButtons;

    [Header("Layout")]
    [SerializeField] private RectTransform treeRoot;
    [SerializeField] private float smallNodeSize = 80f;
    [SerializeField] private float bigNodeSize   = 140f;
    [SerializeField] private float lineThickness = 4f;
    [SerializeField] private Color lineColor = new Color(0.6f, 0.6f, 0.6f, 1f);

    [Header("Coin Display")]
    [SerializeField] private TMP_Text coinText;

    [Header("Details Panel")]
    [SerializeField] private TMP_Text nodeNameText;
    [SerializeField] private TMP_Text nodeDescText;
    [SerializeField] private TMP_Text nodeCostText;
    [SerializeField] private Button   purchaseButton;

    private SkillTreeDefinition activeTree;
    private string selectedNodeId;

    private readonly List<UpgradeNodeButton> spawnedNodes = new List<UpgradeNodeButton>();
    private readonly List<GameObject>        spawnedLines = new List<GameObject>();

    private void Start()
    {
        if (backButton != null)
        {
            backButton.onClick.RemoveAllListeners();
            backButton.onClick.AddListener(OnBack);
        }

        if (purchaseButton != null)
        {
            purchaseButton.onClick.RemoveAllListeners();
            purchaseButton.onClick.AddListener(OnPurchaseClicked);
        }

        if (shipTabButtons != null)
        {
            for (int i = 0; i < shipTabButtons.Length; i++)
            {
                int idx = i; // capture
                if (shipTabButtons[i] == null) continue;
                shipTabButtons[i].onClick.RemoveAllListeners();
                shipTabButtons[i].onClick.AddListener(() => SelectShipTab(idx));
            }
        }

        PlayerProfileService.OnCoinChanged += HandleCoinChanged;
        SkillTreeService.OnNodeUnlocked    += HandleNodeUnlocked;

        RefreshCoinUI();
        ClearDetails();

        // Default to the currently selected ship if it matches a tab; else tab 0.
        int defaultTab = 0;
        int selShipId = GameSession.SelectedShip != null ? GameSession.SelectedShip.shipId : 1;
        if (shipTrees != null)
        {
            for (int i = 0; i < shipTrees.Length; i++)
                if (shipTrees[i] != null && shipTrees[i].shipId == selShipId) { defaultTab = i; break; }
        }
        SelectShipTab(defaultTab);
    }

    private void OnDestroy()
    {
        PlayerProfileService.OnCoinChanged -= HandleCoinChanged;
        SkillTreeService.OnNodeUnlocked    -= HandleNodeUnlocked;
    }

    // ── Tab / tree switching ────────────────────────────────────────────────
    public void SelectShipTab(int tabIndex)
    {
        if (shipTrees == null || tabIndex < 0 || tabIndex >= shipTrees.Length)
        {
            Debug.LogWarning($"UpgradeScreenController: invalid tab index {tabIndex}.");
            return;
        }

        activeTree     = shipTrees[tabIndex];
        selectedNodeId = null;
        ClearSpawned();
        BuildTree();
        ClearDetails();
    }

    // ── Tree construction ───────────────────────────────────────────────────
    private void BuildTree()
    {
        if (activeTree == null || treeRoot == null) return;
        if (activeTree.nodes == null) return;

        // Build a quick id→node lookup for line drawing.
        var byId = new Dictionary<string, SkillNode>(activeTree.nodes.Length);
        foreach (var n in activeTree.nodes) byId[n.nodeId] = n;

        // Draw connection lines first so they sit underneath buttons.
        foreach (var n in activeTree.nodes)
        {
            if (n.prereqNodeIds == null) continue;
            foreach (var prereqId in n.prereqNodeIds)
            {
                if (!byId.TryGetValue(prereqId, out var prereq)) continue;
                CreateLine(prereq.layoutPosition, n.layoutPosition);
            }
        }

        // Then spawn nodes on top.
        foreach (var n in activeTree.nodes)
            CreateNodeButton(n);

        RefreshAllNodeStates();
    }

    private void CreateLine(Vector2 from, Vector2 to)
    {
        var go = new GameObject("Line", typeof(RectTransform), typeof(Image));
        go.transform.SetParent(treeRoot, false);

        var rt    = (RectTransform)go.transform;
        var image = go.GetComponent<Image>();
        image.color = lineColor;
        image.raycastTarget = false;

        Vector2 mid    = (from + to) * 0.5f;
        Vector2 delta  = to - from;
        float   length = delta.magnitude;
        float   angle  = Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg;

        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot     = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = mid;
        rt.sizeDelta        = new Vector2(length, lineThickness);
        rt.localRotation    = Quaternion.Euler(0, 0, angle);

        spawnedLines.Add(go);
    }

    private void CreateNodeButton(SkillNode node)
    {
        float size = node.isBigNode ? bigNodeSize : smallNodeSize;

        // Root with Image + Button.
        var go = new GameObject($"Node_{node.nodeId}", typeof(RectTransform), typeof(Image), typeof(Button), typeof(UpgradeNodeButton));
        go.transform.SetParent(treeRoot, false);
        var rt  = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot     = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = node.layoutPosition;
        rt.sizeDelta        = new Vector2(size, size);

        // Label child (TMP).
        var labelGo = new GameObject("Label", typeof(RectTransform));
        labelGo.transform.SetParent(go.transform, false);
        var labelRt = (RectTransform)labelGo.transform;
        labelRt.anchorMin = Vector2.zero;
        labelRt.anchorMax = Vector2.one;
        labelRt.offsetMin = labelRt.offsetMax = Vector2.zero;
        var label = labelGo.AddComponent<TextMeshProUGUI>();
        label.alignment = TextAlignmentOptions.Center;
        label.fontSize  = node.isBigNode ? 18 : 12;
        label.color     = Color.black;
        label.text      = node.displayName;
        label.raycastTarget = false;

        var nodeView = go.GetComponent<UpgradeNodeButton>();
        string capturedId = node.nodeId;
        nodeView.Init(capturedId, node.displayName, node.isBigNode, () => SelectNode(capturedId));
        spawnedNodes.Add(nodeView);
    }

    private void ClearSpawned()
    {
        foreach (var n in spawnedNodes) if (n != null) Destroy(n.gameObject);
        spawnedNodes.Clear();
        foreach (var l in spawnedLines) if (l != null) Destroy(l);
        spawnedLines.Clear();
    }

    // ── Selection & details ─────────────────────────────────────────────────
    private void SelectNode(string nodeId)
    {
        selectedNodeId = nodeId;
        RefreshDetails();
    }

    private void RefreshDetails()
    {
        if (activeTree == null || string.IsNullOrEmpty(selectedNodeId))
        {
            ClearDetails();
            return;
        }
        if (!activeTree.TryGetNode(selectedNodeId, out var node))
        {
            ClearDetails();
            return;
        }

        if (nodeNameText != null) nodeNameText.text = node.displayName;

        bool unlocked     = SkillTreeService.IsUnlocked(activeTree.shipId, node.nodeId);
        bool prereqMet    = SkillTreeService.ArePrereqsMet(activeTree, node);
        bool levelMet     = SkillTreeService.IsShipLevelMet(activeTree.shipId, node);

        // Append a one-line reason to the description if the node is gated.
        string desc = node.description;
        if (!unlocked && prereqMet && !levelMet)
            desc += $"\n\n<color=#A88FE3>Requires Ship Lv. {node.requiredShipLevel}.</color>";
        if (nodeDescText != null) nodeDescText.text = desc;

        if (nodeCostText != null)
            nodeCostText.text = unlocked ? "OWNED" : $"{node.cost}";

        if (purchaseButton != null)
            purchaseButton.interactable = SkillTreeService.CanPurchase(activeTree, node);
    }

    private void ClearDetails()
    {
        if (nodeNameText != null) nodeNameText.text = "";
        if (nodeDescText != null) nodeDescText.text = "Tap a node to inspect.";
        if (nodeCostText != null) nodeCostText.text = "";
        if (purchaseButton != null) purchaseButton.interactable = false;
    }

    private void OnPurchaseClicked()
    {
        if (activeTree == null || string.IsNullOrEmpty(selectedNodeId)) return;
        if (SkillTreeService.TryPurchase(activeTree, selectedNodeId))
        {
            // OnNodeUnlocked event will refresh visuals.
        }
    }

    // ── Visual state refresh ────────────────────────────────────────────────
    private void RefreshAllNodeStates()
    {
        if (activeTree == null) return;
        foreach (var view in spawnedNodes)
        {
            if (view == null) continue;
            if (!activeTree.TryGetNode(view.NodeId, out var node)) continue;

            UpgradeNodeButton.VisualState state;
            if (SkillTreeService.IsUnlocked(activeTree.shipId, node.nodeId))
                state = UpgradeNodeButton.VisualState.Unlocked;
            else if (!SkillTreeService.ArePrereqsMet(activeTree, node))
                state = UpgradeNodeButton.VisualState.PrereqFail;
            else if (!SkillTreeService.IsShipLevelMet(activeTree.shipId, node))
                state = UpgradeNodeButton.VisualState.LevelLocked;
            else if (PlayerProfileService.Coin >= node.cost)
                state = UpgradeNodeButton.VisualState.Affordable;
            else
                state = UpgradeNodeButton.VisualState.Locked;

            view.SetVisualState(state);
        }
    }

    // ── Event handlers ──────────────────────────────────────────────────────
    private void HandleCoinChanged(int newTotal)
    {
        RefreshCoinUI();
        RefreshAllNodeStates();
        RefreshDetails();
    }

    private void HandleNodeUnlocked(int shipId, string nodeId)
    {
        RefreshAllNodeStates();
        RefreshDetails();
    }

    private void RefreshCoinUI()
    {
        if (coinText != null) coinText.text = PlayerProfileService.Coin.ToString();
    }

    private void OnBack()
    {
        if (!string.IsNullOrEmpty(loadoutSceneName))
            SceneManager.LoadScene(loadoutSceneName);
    }
}
