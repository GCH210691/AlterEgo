using System;
using UnityEngine;

public class Boss1Controller : MonoBehaviour
{
    [Header("Boss Parts")]
    [SerializeField] private Boss1Part leftWing;
    [SerializeField] private Boss1Part rightWing;
    [SerializeField] private Boss1Part nose;
    [SerializeField] private Boss1Part core;

    [Header("Boss Death")]
    [SerializeField] private GameObject bossDeathVFX;

    private bool bossDead;
    private bool coreUnlocked;
    public bool IsCoreUnlocked => coreUnlocked;

    public event Action<Boss1Controller> OnBossDied;

    private void Awake()
    {
        AssignPart(leftWing);
        AssignPart(rightWing);
        AssignPart(nose);
        AssignPart(core);
    }

    private void Start()
    {
        LockCore();
    }

    private void AssignPart(Boss1Part part)
    {
        if (part != null)
            part.Boss = this;
    }

    public bool CanPartTakeDamage(Boss1Part part)
    {
        if (bossDead || part == null || part.IsDestroyed)
            return false;

        if (part == core)
            return coreUnlocked;

        return true;
    }

    public void NotifyPartDestroyed(Boss1Part part)
    {
        if (bossDead || part == null)
            return;

        if (part == core)
        {
            Die();
            return;
        }

        CheckCoreUnlock();
    }

    private void CheckCoreUnlock()
    {
        if (coreUnlocked)
            return;

        if (leftWing == null || rightWing == null || nose == null || core == null)
        {
            Debug.LogError("Boss1Controller: One or more part references are missing.");
            return;
        }

        if (leftWing.IsDestroyed && rightWing.IsDestroyed && nose.IsDestroyed)
        {
            UnlockCore();
        }
    }

    private void LockCore()
    {
        coreUnlocked = false;

        if (core != null)
        {
            core.SetCollidersEnabled(false);
            Debug.Log("Core locked.");
        }
    }

    private void UnlockCore()
    {
        coreUnlocked = true;

        if (core != null)
        {
            core.SetCollidersEnabled(true);
            Debug.Log("Core unlocked.");
        }
    }

    private void Die()
    {
        if (bossDead)
            return;

        bossDead = true;

        Debug.Log("Boss destroyed.");

        OnBossDied?.Invoke(this);

        if (bossDeathVFX != null)
            Instantiate(bossDeathVFX, transform.position, transform.rotation);

        Destroy(gameObject);
    }
}