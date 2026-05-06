using System.Collections;
using UnityEngine;

public class PlayerParryController : MonoBehaviour
{
    [Header("Parry Settings")]
    [SerializeField] private float parryWindowDuration = 0.28f;
    [SerializeField] private float parryCooldown = 0.5f;

    [Header("Optional Visual")]
    [SerializeField] private GameObject parryVisual;

    [Header("Debug")]
    [SerializeField] private bool logParryEvents = true;

    private bool isParryWindowActive;
    private bool isOnCooldown;
    private bool parryConsumed;
    private Coroutine currentParryRoutine;

    public bool IsParryWindowActive => isParryWindowActive;
    public bool IsOnCooldown => isOnCooldown;

    /// <summary>Run-pick buff: extend parry window. fraction=0.02 = +2%.</summary>
    public void AddWindowFraction(float fraction)
    {
        if (fraction <= 0f) return;
        parryWindowDuration *= (1f + fraction);
    }

    private void Start()
    {
        if (parryVisual != null)
            parryVisual.SetActive(false);
    }

    public void TryStartParry()
    {
        if (isParryWindowActive || isOnCooldown)
            return;

        currentParryRoutine = StartCoroutine(ParryRoutine());
    }

    public bool TryParry(EnemyAttackInfo attackInfo, GameObject source = null)
    {
        if (!isParryWindowActive)
            return false;

        if (parryConsumed)
            return false;

        if (attackInfo == null || !attackInfo.isParryable)
            return false;

        parryConsumed = true;
        isParryWindowActive = false;
        isOnCooldown = false;

        if (parryVisual != null)
            parryVisual.SetActive(false);

        if (currentParryRoutine != null)
        {
            StopCoroutine(currentParryRoutine);
            currentParryRoutine = null;
        }

        if (logParryEvents)
        {
            string sourceName = source != null ? source.name : "Unknown Source";
            Debug.Log($"Successful parry: {attackInfo.attackName} from {sourceName}");
        }

        return true;
    }

    private IEnumerator ParryRoutine()
    {
        isParryWindowActive = true;
        isOnCooldown = true;
        parryConsumed = false;

        if (parryVisual != null)
            parryVisual.SetActive(true);

        if (logParryEvents)
            Debug.Log("Parry started.");

        yield return new WaitForSeconds(parryWindowDuration);

        isParryWindowActive = false;

        if (parryVisual != null)
            parryVisual.SetActive(false);

        yield return new WaitForSeconds(parryCooldown);

        isOnCooldown = false;
        currentParryRoutine = null;
    }
}