using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class PlayerHealth : MonoBehaviour
{
    [Header("HP")]
    public int maxHP = 5;
    public int currentHP;

    [Header("UI")]
    public Slider hpSlider;

    [Header("Player Visual")]
    public GameObject playerVisualRoot;

    [Header("Game Over")]
    public GameOverUIManager gameOverUI;

    private bool isDead = false;

    public bool IsDead => isDead;

    /// <summary>Fires after the player takes damage. Argument = amount actually taken (post-clamp).</summary>
    public event System.Action<int> OnDamageTaken;

    /// <summary>Fires when the player's death routine starts.</summary>
    public event System.Action OnDied;

    private void Start()
    {
        currentHP = maxHP;
        RefreshUI();

        if (playerVisualRoot == null)
            playerVisualRoot = gameObject;
    }

    public void TakeDamage(int damage)
    {
        if (isDead) return;
        if (damage <= 0) return;

        int before = currentHP;
        currentHP -= damage;
        currentHP = Mathf.Max(currentHP, 0);
        int actuallyTaken = before - currentHP;

        RefreshUI();

        Debug.Log("Player HP = " + currentHP);

        OnDamageTaken?.Invoke(actuallyTaken);

        if (currentHP <= 0)
        {
            Die();
        }
    }

    public void Heal(int amount)
    {
        if (isDead || amount <= 0)
            return;

        currentHP = Mathf.Min(maxHP, currentHP + amount);
        RefreshUI();
    }

    public void IncreaseMaxHP(int amount, bool alsoHealByAmount = true)
    {
        if (amount <= 0)
            return;

        maxHP += amount;

        if (alsoHealByAmount)
            currentHP = Mathf.Min(maxHP, currentHP + amount);
        else
            currentHP = Mathf.Min(currentHP, maxHP);

        RefreshUI();
    }

    private void RefreshUI()
    {
        if (hpSlider != null)
        {
            hpSlider.maxValue = maxHP;
            hpSlider.value = currentHP;
        }
    }

    private void Die()
    {
        if (isDead) return;
        isDead = true;

        OnDied?.Invoke();
        StartCoroutine(DeathRoutine());
    }

    private IEnumerator DeathRoutine()
    {
        float duration = 1f;
        float startTimeScale = Time.timeScale;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);

            Time.timeScale = Mathf.Lerp(startTimeScale, 0f, t);
            yield return null;
        }

        Time.timeScale = 0f;

        if (playerVisualRoot != null)
            playerVisualRoot.SetActive(false);

        if (gameOverUI != null)
            gameOverUI.ShowGameOver();
    }
}