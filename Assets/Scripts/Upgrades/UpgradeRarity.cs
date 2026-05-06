/// <summary>
/// Rarity of a run-pick upgrade. Drives offer-table weighting and UI color.
/// Skill-tree nodes do NOT use this — rarity is for in-run picks only.
///
/// Offer weights (current design): 1★ = 50%, 2★ = 30%, 3★ = 20%.
/// 4★ reserved for unique run buffs (future work, not yet implemented).
/// </summary>
public enum UpgradeRarity
{
    OneStar = 1,
    TwoStar = 2,
    ThreeStar = 3,
    FourStar = 4,
}
