using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Ship-aware run upgrade picker. Replaces <see cref="RunUpgradeManager"/>.
///
/// At a "pick" moment (every-N-floors, end-of-stage, etc.) the caller invokes
/// <see cref="ShowRandomChoices"/>. The picker:
///   1. Filters the catalog by IsCompatible (ship type) AND CanOffer (pool not full).
///   2. Picks 3 distinct effects using rarity weights (default 50 / 30 / 20).
///   3. Shows them via the assigned <see cref="UpgradeOptionUI"/> slots.
///   4. On selection, calls effect.Pick(loadout, state) and unfreezes time.
///
/// Run-scoped pool tracking lives in <see cref="RunUpgradeState"/> on this component.
/// Call <see cref="ResetRunState"/> when starting a fresh run.
///
/// Same external API as the old manager (<c>ShowRandomChoices</c>,
/// <c>IsChoosingUpgrade</c>, <c>SelectChoice</c>) so call sites swap cleanly.
/// </summary>
public class RunUpgradePicker : MonoBehaviour
{
    [Header("References")]
    [Tooltip("Resolved automatically at runtime if left empty.")]
    [SerializeField] private ShipLoadout loadout;

    [Header("UI")]
    [SerializeField] private GameObject upgradePanel;
    [SerializeField] private UpgradeOptionUI[] optionSlots;

    [Header("Catalog")]
    [Tooltip("All UpgradeEffect SOs eligible for this run. Drag from Assets/Content/Upgrades/.")]
    [SerializeField] private UpgradeEffect[] catalog;

    [Header("Offer Weights (any positive ints; need not sum to 100)")]
    [SerializeField] private int weight1Star = 50;
    [SerializeField] private int weight2Star = 30;
    [SerializeField] private int weight3Star = 20;

    [Header("Rarity Frame Colors")]
    [SerializeField] private Color color1Star = new Color(0.85f, 0.85f, 0.85f);
    [SerializeField] private Color color2Star = new Color(0.40f, 0.75f, 1.00f);
    [SerializeField] private Color color3Star = new Color(1.00f, 0.70f, 0.20f);

    public bool IsChoosingUpgrade { get; private set; }

    private readonly RunUpgradeState state = new RunUpgradeState();
    private UpgradeEffect[] currentChoices;

    private void Start()
    {
        if (upgradePanel != null) upgradePanel.SetActive(false);
        ResolveLoadoutIfMissing();
    }

    /// <summary>Call at run start to wipe pool tracking. Called by external lifecycle code.</summary>
    public void ResetRunState() => state.Reset();

    public void ShowRandomChoices()
    {
        ResolveLoadoutIfMissing();

        if (catalog == null || catalog.Length == 0)
        {
            Debug.LogWarning("RunUpgradePicker: catalog is empty — assign UpgradeEffect assets in inspector.");
            return;
        }
        if (upgradePanel == null || optionSlots == null || optionSlots.Length < 3)
        {
            Debug.LogWarning("RunUpgradePicker: upgrade UI is not set up (need panel + 3 slots).");
            return;
        }
        if (loadout == null)
        {
            Debug.LogWarning("RunUpgradePicker: no ShipLoadout in scene — cannot offer ship-aware upgrades.");
            return;
        }

        currentChoices = PickThree();
        if (currentChoices == null)
        {
            Debug.LogWarning("RunUpgradePicker: not enough offerable upgrades remaining (pools exhausted?).");
            return;
        }

        IsChoosingUpgrade = true;
        Time.timeScale = 0f;
        upgradePanel.SetActive(true);

        for (int i = 0; i < optionSlots.Length && i < currentChoices.Length; i++)
        {
            int idx = i;
            var e = currentChoices[i];
            optionSlots[i].Setup(
                title: e.DisplayName,
                description: e.GetPreviewText(),
                icon: e.Icon,
                frameColor: RarityColor(e.Rarity),
                onClick: () => SelectChoice(idx)
            );
        }
    }

    public void SelectChoice(int index)
    {
        if (!IsChoosingUpgrade || currentChoices == null) return;
        if (index < 0 || index >= currentChoices.Length) return;

        var picked = currentChoices[index];
        if (picked != null && loadout != null)
            picked.Pick(loadout, state);

        if (upgradePanel != null) upgradePanel.SetActive(false);
        IsChoosingUpgrade = false;
        currentChoices = null;
        Time.timeScale = 1f;
    }

    // ── Picking ──────────────────────────────────────────────────────────────

    private UpgradeEffect[] PickThree()
    {
        var result = new UpgradeEffect[3];
        var picked = new HashSet<UpgradeEffect>();
        for (int i = 0; i < 3; i++)
        {
            var e = PickOne(picked);
            if (e == null) return null;
            result[i] = e;
            picked.Add(e);
        }
        return result;
    }

    private UpgradeEffect PickOne(HashSet<UpgradeEffect> exclude)
    {
        // Roll rarity by weight; if that bucket is empty (after filters), retry a few times,
        // then fall back to "any rarity that has something offerable".
        for (int attempt = 0; attempt < 6; attempt++)
        {
            var rarity = RollRarity();
            var pool = FilterByRarityAndAvail(rarity, exclude);
            if (pool.Count > 0) return pool[Random.Range(0, pool.Count)];
        }
        var any = FilterAvail(exclude);
        return any.Count > 0 ? any[Random.Range(0, any.Count)] : null;
    }

    private UpgradeRarity RollRarity()
    {
        int total = Mathf.Max(1, weight1Star + weight2Star + weight3Star);
        int r = Random.Range(0, total);
        if (r < weight1Star) return UpgradeRarity.OneStar;
        if (r < weight1Star + weight2Star) return UpgradeRarity.TwoStar;
        return UpgradeRarity.ThreeStar;
    }

    private List<UpgradeEffect> FilterByRarityAndAvail(UpgradeRarity rarity, HashSet<UpgradeEffect> exclude)
    {
        var list = new List<UpgradeEffect>();
        foreach (var e in catalog)
        {
            if (e == null || exclude.Contains(e)) continue;
            if (e.Rarity != rarity) continue;
            if (!e.CanOffer(loadout, state)) continue;
            list.Add(e);
        }
        return list;
    }

    private List<UpgradeEffect> FilterAvail(HashSet<UpgradeEffect> exclude)
    {
        var list = new List<UpgradeEffect>();
        foreach (var e in catalog)
        {
            if (e == null || exclude.Contains(e)) continue;
            if (!e.CanOffer(loadout, state)) continue;
            list.Add(e);
        }
        return list;
    }

    private Color RarityColor(UpgradeRarity r)
    {
        switch (r)
        {
            case UpgradeRarity.OneStar:   return color1Star;
            case UpgradeRarity.TwoStar:   return color2Star;
            case UpgradeRarity.ThreeStar: return color3Star;
            default: return Color.white;
        }
    }

    private void ResolveLoadoutIfMissing()
    {
        if (loadout != null) return;
#if UNITY_2023_1_OR_NEWER
        loadout = FindAnyObjectByType<ShipLoadout>();
#else
        loadout = FindObjectOfType<ShipLoadout>();
#endif
    }
}
