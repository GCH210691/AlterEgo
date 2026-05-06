using UnityEngine;

public class PlayerHitReceiver : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private PlayerHealth playerHealth;
    [SerializeField] private PlayerDashController dashController;
    [SerializeField] private PlayerParryController parryController;

    [Header("Debug")]
    [SerializeField] private bool logReceivedHits = true;

    private bool isSkillInvulnerable = false;

    public void SetSkillInvulnerable(bool value)
    {
        isSkillInvulnerable = value;
    }

    private void Awake()
    {
        if (playerHealth == null)
            playerHealth = GetComponent<PlayerHealth>();

        if (dashController == null)
            dashController = GetComponent<PlayerDashController>();

        if (parryController == null)
            parryController = GetComponent<PlayerParryController>();
    }

    public bool TryReceiveHit(EnemyAttackInfo attackInfo, GameObject source = null)
    {
        if (playerHealth == null)
        {
            Debug.LogWarning("PlayerHitReceiver: PlayerHealth reference is missing.");
            return false;
        }

        if (playerHealth.IsDead)
            return false;

        if (attackInfo == null)
        {
            Debug.LogWarning("PlayerHitReceiver: attackInfo is null.");
            return false;
        }

        if (attackInfo.damage <= 0)
            return false;

        if (isSkillInvulnerable)
        {
            if (logReceivedHits)
            {
                string sourceName = source != null ? source.name : "Unknown Source";
                Debug.Log($"Blocked {attackInfo.attackName} from {sourceName} with Shield Burst.");
            }
            return false;
        }

        if (parryController != null && parryController.TryParry(attackInfo, source))
        {
            if (logReceivedHits)
            {
                string sourceName = source != null ? source.name : "Unknown Source";
                Debug.Log($"Parried {attackInfo.attackName} from {sourceName}.");
            }

            return false;
        }

        if (dashController != null &&
            dashController.IsInvulnerable &&
            !attackInfo.ignoreDashInvulnerability)
        {
            if (logReceivedHits)
            {
                string sourceName = source != null ? source.name : "Unknown Source";
                Debug.Log($"Dodged {attackInfo.attackName} from {sourceName} with dash invulnerability.");
            }

            return false;
        }

        playerHealth.TakeDamage(attackInfo.damage);

        if (logReceivedHits)
        {
            string sourceName = source != null ? source.name : "Unknown Source";
            Debug.Log($"Player hit by {attackInfo.attackName} from {sourceName}. Damage = {attackInfo.damage}, Parryable = {attackInfo.isParryable}");
        }

        return true;
    }
}