using System.Collections;
using TMPro;
using UnityEngine;

/// <summary>
/// Ship 2 (Phantom) exclusive skill — temporarily multiplies fire rate for a fixed duration.
/// Talks directly to <see cref="TrackingProjectileWeapon"/>; no longer routes through
/// PlayerWeaponManager (Ship 2 doesn't need the multi-weapon coordinator).
/// Bootstrap wires the cooldown label at runtime via <see cref="SetCooldownDisplay"/>.
/// </summary>
public class FireRateBoostSkill : MonoBehaviour
{
    [Header("Fire Rate Boost")]
    [SerializeField] private float duration   = 5f;
    [SerializeField] private float cooldown   = 12f;
    [Tooltip("Multiplier applied to the weapon's fire cooldown. 0.35 = fires ~3× faster.")]
    [SerializeField] private float multiplier = 0.35f;
    [SerializeField] private TrackingProjectileWeapon trackingWeapon;

    [Header("Debug")]
    [SerializeField] private bool logUsage = true;

    private float    cooldownRemaining;
    private TMP_Text cooldownDisplay;

    private void Start()
    {
        if (trackingWeapon == null) trackingWeapon = GetComponent<TrackingProjectileWeapon>();
    }

    private void Update()
    {
        if (cooldownRemaining > 0f)
        {
            cooldownRemaining -= Time.deltaTime;
            if (cooldownRemaining < 0f) cooldownRemaining = 0f;
        }
        UpdateUI();
    }

    /// <summary>Activate the boost. Silently ignored if still on cooldown.</summary>
    public void TryUseFireRateBoost()
    {
        if (cooldownRemaining > 0f) return;

        if (trackingWeapon == null)
        {
            Debug.LogWarning("FireRateBoostSkill: TrackingProjectileWeapon not found.");
            return;
        }

        StartCoroutine(DoBoost());
    }

    /// <summary>Called by Bootstrap (via Ship2Loadout) to wire the Skill 1 label as cooldown display.</summary>
    public void SetCooldownDisplay(TMP_Text label)
    {
        cooldownDisplay = label;
    }

    private IEnumerator DoBoost()
    {
        cooldownRemaining = cooldown;

        float original = trackingWeapon.GetFireCooldown();
        float boosted  = original * multiplier;
        trackingWeapon.SetFireCooldown(boosted);

        if (logUsage)
            Debug.Log($"[FireRateBoost] {original:F2}s → {boosted:F2}s for {duration}s");

        yield return new WaitForSeconds(duration);

        trackingWeapon.SetFireCooldown(original);

        if (logUsage)
            Debug.Log("[FireRateBoost] Ended — fire rate restored.");
    }

    private void UpdateUI()
    {
        if (cooldownDisplay == null) return;
        cooldownDisplay.text = cooldownRemaining <= 0f
            ? "BOOST"
            : Mathf.CeilToInt(cooldownRemaining).ToString();
    }
}
