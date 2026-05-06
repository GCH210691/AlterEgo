using UnityEngine;

/// <summary>
/// Abstract base for all run-pick upgrade effects.
/// One asset = one effect. Subclasses define the actual stat change & rolling.
///
/// Step 1 architecture (validated by FlatHpRollEffect):
///   - Each effect declares its rarity (1★/2★/3★).
///   - Each effect declares an optional pool key + cap. The picker filters
///     out effects whose pool is full (e.g. once you've added +100 flat HP,
///     "1★ HP" effects stop appearing in the offer pool).
///   - Each effect implements Pick(loadout, state): rolls a value if applicable,
///     applies it to the loadout, and reports back to the run state.
///
/// Skill-tree nodes are a SEPARATE system — they wrap UpgradeEffects but
/// use deterministic, persistent leveling (no rarity, no rolls, no run pools).
/// </summary>
public abstract class UpgradeEffect : ScriptableObject
{
    [Header("Display")]
    [SerializeField] private string displayName;
    [SerializeField, TextArea(2, 4)] private string description;
    [SerializeField] private Sprite icon;

    [Header("Identity")]
    [Tooltip("Stable string id used as the save key. NEVER change this once content has shipped.")]
    [SerializeField] private string effectId;

    [Header("Rarity")]
    [SerializeField] private UpgradeRarity rarity = UpgradeRarity.OneStar;

    public string DisplayName => displayName;
    public string Description => description;
    public Sprite Icon => icon;
    public string EffectId => effectId;
    public UpgradeRarity Rarity => rarity;

    /// <summary>
    /// Stable pool id this effect contributes to (e.g. "hp_flat_1star").
    /// Empty/null means the effect is uncapped & not pool-tracked (heals).
    /// </summary>
    public abstract string PoolKey { get; }

    /// <summary>
    /// Maximum value of the pool (e.g. 100 for 1★ HP, 100 for 2★ HP%, 30 for 3★ hitbox-%).
    /// Ignored if PoolKey is empty.
    /// </summary>
    public abstract int PoolMax { get; }

    /// <summary>
    /// Returns true if this effect makes sense for the given ship/loadout.
    /// Universal effects (e.g. flat HP) return true unconditionally.
    /// Weapon-conditional effects ("laser radius") return true only if the
    /// loadout actually owns that weapon type.
    /// </summary>
    public abstract bool IsCompatible(ShipLoadout loadout);

    /// <summary>
    /// Default: offerable if compatible AND pool isn't full.
    /// Override if an effect needs a custom condition (e.g. "only offer once").
    /// </summary>
    public virtual bool CanOffer(ShipLoadout loadout, RunUpgradeState state)
    {
        if (!IsCompatible(loadout)) return false;
        if (string.IsNullOrEmpty(PoolKey) || PoolMax <= 0) return true; // uncapped
        if (state == null) return true;
        return state.GetPoolValue(PoolKey) < PoolMax;
    }

    /// <summary>
    /// Roll-and-apply once. Implementations:
    ///   - roll the per-pick value if applicable (1★/2★ rolled effects)
    ///   - clamp to remaining pool capacity via state.AddToPool
    ///   - call into ShipLoadout / PlayerHealth / etc. to apply
    /// </summary>
    public abstract void Pick(ShipLoadout loadout, RunUpgradeState state);

    /// <summary>
    /// Optional — preview text for offer-card / tooltip UI.
    /// For rolled effects this is typically the range (e.g. "+1–5 Max HP").
    /// </summary>
    public virtual string GetPreviewText() => description;

#if UNITY_EDITOR
    private void OnValidate()
    {
        if (string.IsNullOrWhiteSpace(effectId))
            effectId = name;
    }
#endif
}
