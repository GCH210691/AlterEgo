using System.Collections;
using UnityEngine;

/// <summary>
/// Big skill: "Phantom Dodge" — dashing makes the player near-invisible for
/// <see cref="duration"/> seconds (10s cooldown). Enemies attack the
/// last-seen position via <see cref="PlayerTargetProvider"/>.
///
/// Implementation:
///   * Listens to <see cref="PlayerDashController.OnDashStarted"/>.
///   * On dash, records the player's current position, calls
///     <see cref="PlayerTargetProvider.SetSpoof"/> with it, fades all
///     <see cref="Renderer"/>s under the ship to a low alpha, and starts a
///     coroutine that restores both after <see cref="duration"/> seconds.
///   * Enforces a cooldown so re-dashing within <see cref="cooldown"/> doesn't
///     re-trigger the buff.
/// </summary>
[DisallowMultipleComponent]
public class DodgeInvisBehavior : MonoBehaviour
{
    [SerializeField] private float duration       = 5f;
    [SerializeField] private float cooldown       = 10f;
    [Tooltip("Alpha applied to the player's renderers while invis is active.")]
    [SerializeField, Range(0f, 1f)] private float invisAlpha = 0.15f;

    private PlayerDashController dash;
    private Renderer[] cachedRenderers;
    private Color[]    cachedOriginalColors;

    private bool   onCooldown;
    private bool   invisActive;
    private Coroutine activeRoutine;

    private void Awake()
    {
        dash = GetComponentInParent<PlayerDashController>();
        if (dash == null) dash = GetComponentInChildren<PlayerDashController>(true);
        if (dash == null)
        {
            Debug.LogWarning("[DodgeInvisBehavior] No PlayerDashController found — disabling.");
            enabled = false;
            return;
        }
        dash.OnDashStarted += HandleDashStarted;

        // Cache renderers + their base colors for alpha tweaking.
        cachedRenderers = GetComponentsInChildren<Renderer>(true);
        cachedOriginalColors = new Color[cachedRenderers.Length];
        for (int i = 0; i < cachedRenderers.Length; i++)
        {
            var mat = cachedRenderers[i].material; // instance — safe to mutate
            cachedOriginalColors[i] = mat.HasProperty("_Color") ? mat.color : Color.white;
        }
    }

    private void OnDestroy()
    {
        if (dash != null) dash.OnDashStarted -= HandleDashStarted;
        if (invisActive) RestoreVisuals();
        if (PlayerTargetProvider.IsSpoofing) PlayerTargetProvider.ClearSpoof();
    }

    private void HandleDashStarted()
    {
        if (onCooldown || invisActive) return;
        if (activeRoutine != null) StopCoroutine(activeRoutine);
        activeRoutine = StartCoroutine(InvisRoutine());
    }

    private IEnumerator InvisRoutine()
    {
        invisActive = true;
        onCooldown  = true;

        // Snap the spoof to the player's current world position the moment
        // the dash starts. Enemies will continue aiming at this point.
        PlayerTargetProvider.SetSpoof(transform.position);

        // Fade renderers to invisAlpha.
        ApplyAlpha(invisAlpha);

        yield return new WaitForSeconds(duration);

        // End of invis window.
        PlayerTargetProvider.ClearSpoof();
        RestoreVisuals();
        invisActive = false;

        // Cooldown remainder = total cooldown - duration already spent.
        float remaining = Mathf.Max(0f, cooldown - duration);
        if (remaining > 0f) yield return new WaitForSeconds(remaining);

        onCooldown = false;
        activeRoutine = null;
    }

    private void ApplyAlpha(float alpha)
    {
        if (cachedRenderers == null) return;
        for (int i = 0; i < cachedRenderers.Length; i++)
        {
            var r = cachedRenderers[i];
            if (r == null) continue;
            var mat = r.material;
            if (!mat.HasProperty("_Color")) continue;
            Color c = cachedOriginalColors[i];
            c.a = alpha;
            mat.color = c;
        }
    }

    private void RestoreVisuals()
    {
        if (cachedRenderers == null) return;
        for (int i = 0; i < cachedRenderers.Length; i++)
        {
            var r = cachedRenderers[i];
            if (r == null) continue;
            var mat = r.material;
            if (!mat.HasProperty("_Color")) continue;
            mat.color = cachedOriginalColors[i];
        }
    }

}
