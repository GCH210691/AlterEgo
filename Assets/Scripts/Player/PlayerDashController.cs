using System.Collections;
using UnityEngine;

public class PlayerDashController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private PlayerGyroMovement playerMovement;
    [SerializeField] private Transform playerTransform;

    [Header("Dash Settings")]
    [SerializeField] private float dashDistance = 5f;
    [SerializeField] private float dashDuration = 0.12f;
    [SerializeField] private float dashCooldown = 1.2f;

    [Header("Invulnerability")]
    [SerializeField] private bool grantInvulnerabilityDuringDash = true;
    [SerializeField] private float extraInvulnerabilityAfterDash = 0.23f;

    private bool isDashing;
    private bool isOnCooldown;
    private bool isInvulnerable;

    public bool IsDashing => isDashing;
    public bool IsOnCooldown => isOnCooldown;
    public bool IsInvulnerable => isInvulnerable;

    /// <summary>
    /// Fired the moment a dash actually begins (after direction validation).
    /// Used by skill-tree behaviors such as "Phantom Dodge" (invis on dodge).
    /// </summary>
    public event System.Action OnDashStarted;

    /// <summary>Run-pick buff: extend post-dash i-frame duration. fraction=0.02 = +2%.</summary>
    public void AddIFrameFraction(float fraction)
    {
        if (fraction <= 0f) return;
        extraInvulnerabilityAfterDash *= (1f + fraction);
    }

    public void TryDash()
    {
        if (isDashing || isOnCooldown || playerMovement == null || playerTransform == null)
            return;

        Vector2 dashDirection = GetDashDirection();

        if (dashDirection.sqrMagnitude <= 0.0001f)
            return;

        StartCoroutine(DashRoutine(dashDirection.normalized));
    }

    private Vector2 GetDashDirection()
    {
        if (playerMovement.CurrentMoveInput.sqrMagnitude > 0.0001f)
            return playerMovement.CurrentMoveInput.normalized;

        if (playerMovement.LastNonZeroMoveDirection.sqrMagnitude > 0.0001f)
            return playerMovement.LastNonZeroMoveDirection.normalized;

        return Vector2.zero;
    }

    private IEnumerator DashRoutine(Vector2 dashDirection)
    {
        isDashing = true;
        isOnCooldown = true;
        OnDashStarted?.Invoke();

        if (grantInvulnerabilityDuringDash)
            isInvulnerable = true;

        if (playerMovement != null)
            playerMovement.enabled = false;

        Vector3 startPos = playerTransform.position;
        Vector3 worldDash = new Vector3(dashDirection.x, dashDirection.y, 0f) * dashDistance;
        Vector3 targetPos = startPos + worldDash;
        targetPos.z = startPos.z;

        float elapsed = 0f;

        while (elapsed < dashDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / dashDuration);
            playerTransform.position = Vector3.Lerp(startPos, targetPos, t);
            yield return null;
        }

        playerTransform.position = targetPos;
        isDashing = false;

        if (playerMovement != null)
            playerMovement.enabled = true;

        if (grantInvulnerabilityDuringDash && extraInvulnerabilityAfterDash > 0f)
            yield return new WaitForSeconds(extraInvulnerabilityAfterDash);

        isInvulnerable = false;

        yield return new WaitForSeconds(dashCooldown);

        isOnCooldown = false;
    }
}