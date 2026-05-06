using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class EnemyHpBarUI : MonoBehaviour
{
    public static EnemyHpBarUI Instance { get; private set; }

    [Header("References")]
    [SerializeField] private CanvasGroup canvasGroup;
    [SerializeField] private Slider hpSlider;
    [SerializeField] private TMP_Text hpText;
    [SerializeField] private TMP_Text nameText;

    [Header("Behavior")]
    [SerializeField] private float hideDelayOnDeath = 0.15f;

    private DamageableTarget currentTarget;
    private Coroutine hideRoutine;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        HideImmediate();
    }

    public void ShowTarget(DamageableTarget target)
    {
        if (target == null)
            return;

        if (currentTarget != target)
        {
            UnsubscribeFromCurrentTarget();
            currentTarget = target;
            SubscribeToCurrentTarget();
        }

        if (hideRoutine != null)
        {
            StopCoroutine(hideRoutine);
            hideRoutine = null;
        }

        Refresh();
        SetVisible(true);
    }

    private void SubscribeToCurrentTarget()
    {
        if (currentTarget == null)
            return;

        currentTarget.HealthChanged += HandleHealthChanged;
        currentTarget.Died += HandleTargetDied;
    }

    private void UnsubscribeFromCurrentTarget()
    {
        if (currentTarget == null)
            return;

        currentTarget.HealthChanged -= HandleHealthChanged;
        currentTarget.Died -= HandleTargetDied;
    }

    private void HandleHealthChanged(DamageableTarget target)
    {
        if (target != currentTarget)
            return;

        Refresh();
    }

    private void HandleTargetDied(DamageableTarget target)
    {
        if (target != currentTarget)
            return;

        Refresh();
        Hide(hideDelayOnDeath);
    }

    public void Hide(float delay = 0f)
    {
        if (hideRoutine != null)
        {
            StopCoroutine(hideRoutine);
            hideRoutine = null;
        }

        if (delay <= 0f)
        {
            HideImmediate();
            return;
        }

        hideRoutine = StartCoroutine(HideRoutine(delay));
    }

    private IEnumerator HideRoutine(float delay)
    {
        yield return new WaitForSeconds(delay);
        HideImmediate();
    }

    private void HideImmediate()
    {
        SetVisible(false);
        UnsubscribeFromCurrentTarget();
        currentTarget = null;
        hideRoutine = null;
    }

    private void Refresh()
    {
        if (currentTarget == null)
            return;

        hpSlider.maxValue = Mathf.Max(1, currentTarget.MaxHP);
        hpSlider.value = Mathf.Clamp(currentTarget.CurrentHP, 0, currentTarget.MaxHP);

        if (hpText != null)
            hpText.text = $"{currentTarget.CurrentHP} / {currentTarget.MaxHP}";

        if (nameText != null)
            nameText.text = currentTarget.DisplayName;
    }

    private void SetVisible(bool visible)
    {
        if (canvasGroup == null)
            return;

        canvasGroup.alpha = visible ? 1f : 0f;
        canvasGroup.interactable = visible;
        canvasGroup.blocksRaycasts = visible;
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;

        UnsubscribeFromCurrentTarget();
    }
}