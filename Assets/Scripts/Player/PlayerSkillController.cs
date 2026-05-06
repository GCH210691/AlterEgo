using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;

/// <summary>
/// Manages universal player skills: EMP Pulse and Shield Burst.
/// Ship-specific skills (Fire Rate Boost, Heavy Shot) live on their own components.
/// </summary>
public class PlayerSkillController : MonoBehaviour
{
    [Header("EMP Pulse")]
    [SerializeField] private float      empRadius    = 35f;
    [SerializeField] private float      empCooldown  = 8f;
    [SerializeField] private GameObject empVfxPrefab;

    [Header("Shield Burst")]
    [SerializeField] private float      shieldDuration     = 1.5f;
    [SerializeField] private float      shieldCooldown     = 18f;
    [SerializeField] private GameObject shieldVisualObject;

    [Header("Optional UI")]
    [SerializeField] private TMP_Text cooldownText;

    [Header("Debug")]
    [SerializeField] private bool logSkillUsage = true;

    private float       cooldownRemaining = 0f;
    private SkillChoice activeSkill       = SkillChoice.EmpPulse;

    public bool  IsSkillReady      => cooldownRemaining <= 0f;
    public float CooldownRemaining => cooldownRemaining;

    // ---------------------------------------------------------------
    private void Start()
    {
        if (shieldVisualObject != null)
            shieldVisualObject.SetActive(false);
    }

    private void Update()
    {
        if (cooldownRemaining > 0f)
        {
            cooldownRemaining -= Time.deltaTime;
            if (cooldownRemaining < 0f) cooldownRemaining = 0f;
        }

        UpdateCooldownUI();
    }

    // ---------------------------------------------------------------
    public void SetActiveSkill(SkillChoice skill)
    {
        activeSkill       = skill;
        cooldownRemaining = 0f;
        UpdateCooldownUI();
    }

    /// <summary>Unified entry point — called by the EMP/Skill button.</summary>
    public void TryUseSkill()
    {
        if (!IsSkillReady) return;

        switch (activeSkill)
        {
            case SkillChoice.EmpPulse:
                UseEmpPulse();
                break;
            case SkillChoice.ShieldBurst:
                StartCoroutine(DoShieldBurst());
                break;
        }
    }

    /// <summary>Kept for backward compatibility with any existing input wiring.</summary>
    public void TryUseEmpPulse() => TryUseSkill();

    public void ReduceCooldown(float amount)
    {
        if (amount <= 0f) return;
        cooldownRemaining -= amount;
        if (cooldownRemaining < 0f) cooldownRemaining = 0f;
        UpdateCooldownUI();
    }

    /// <summary>Run-pick buff: shorten EMP and Shield cooldown caps. fraction=0.05 = -5%.</summary>
    public void AddCooldownReduction(float fraction)
    {
        fraction = Mathf.Clamp(fraction, 0f, 0.95f);
        if (fraction <= 0f) return;
        empCooldown    = Mathf.Max(0.1f, empCooldown    * (1f - fraction));
        shieldCooldown = Mathf.Max(0.1f, shieldCooldown * (1f - fraction));
    }

    // ---------------------------------------------------------------
    private void UseEmpPulse()
    {
        var destroyedObjects = new HashSet<GameObject>();

        Collider[] hits = Physics.OverlapSphere(transform.position, empRadius);

        for (int i = 0; i < hits.Length; i++)
        {
            EnemyProjectile enemyProjectile = hits[i].GetComponentInParent<EnemyProjectile>();
            if (enemyProjectile != null)
            {
                GameObject obj = enemyProjectile.gameObject;
                if (destroyedObjects.Add(obj)) Destroy(obj);
                continue;
            }

            EnemyTrackingMissile missile = hits[i].GetComponentInParent<EnemyTrackingMissile>();
            if (missile != null)
            {
                GameObject obj = missile.gameObject;
                if (destroyedObjects.Add(obj)) Destroy(obj);
            }
        }

        if (empVfxPrefab != null)
        {
            GameObject vfxObject = Instantiate(empVfxPrefab, transform);
            vfxObject.transform.localPosition = Vector3.zero;
            vfxObject.transform.localRotation = Quaternion.identity;

            EmpPulseVfx pulseVfx = vfxObject.GetComponentInChildren<EmpPulseVfx>(true);
            if (pulseVfx != null) pulseVfx.Play(empRadius);
            else                  Destroy(vfxObject, 1f);
        }

        cooldownRemaining = empCooldown;
        UpdateCooldownUI();

        if (logSkillUsage)
            Debug.Log("EMP Pulse used. Destroyed: " + destroyedObjects.Count);
    }

    private IEnumerator DoShieldBurst()
    {
        cooldownRemaining = shieldCooldown;
        UpdateCooldownUI();

        var hitReceiver = GetComponent<PlayerHitReceiver>();
        if (hitReceiver != null) hitReceiver.SetSkillInvulnerable(true);
        if (shieldVisualObject != null) shieldVisualObject.SetActive(true);

        if (logSkillUsage) Debug.Log("Shield Burst activated.");

        yield return new WaitForSeconds(shieldDuration);

        if (hitReceiver != null) hitReceiver.SetSkillInvulnerable(false);
        if (shieldVisualObject != null) shieldVisualObject.SetActive(false);

        if (logSkillUsage) Debug.Log("Shield Burst ended.");
    }

    // ---------------------------------------------------------------
    private void UpdateCooldownUI()
    {
        if (cooldownText == null) return;

        cooldownText.text = cooldownRemaining <= 0f
            ? activeSkill switch
            {
                SkillChoice.EmpPulse    => "EMP",
                SkillChoice.ShieldBurst => "SHIELD",
                _                       => "SKILL"
            }
            : Mathf.CeilToInt(cooldownRemaining).ToString();
    }

    // ---------------------------------------------------------------
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, empRadius);
    }
}
