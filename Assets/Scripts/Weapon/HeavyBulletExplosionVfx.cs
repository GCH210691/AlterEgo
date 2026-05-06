using System.Collections;
using UnityEngine;

/// <summary>
/// Expanding orange sphere that visualises the HeavyTrackingBullet blast radius.
/// Call Play(worldRadius) immediately after instantiation.
/// The sphere scales from zero to the full blast diameter, fades to transparent, then destroys itself.
/// </summary>
[RequireComponent(typeof(Renderer))]
public class HeavyBulletExplosionVfx : MonoBehaviour
{
    [Tooltip("Total time for the expand-and-fade animation.")]
    [SerializeField] private float duration = 0.45f;

    [Tooltip("Peak alpha at the start of the animation (0–1).")]
    [SerializeField] private float peakAlpha = 0.55f;

    [Tooltip("Base orange colour of the sphere. Alpha is driven by the animation.")]
    [SerializeField] private Color baseColor = new Color(1f, 0.4f, 0f, 1f);

    private Renderer     rend;
    private MaterialPropertyBlock mpb;

    // ---------------------------------------------------------------
    /// <summary>
    /// Start the animation.  worldRadius must match the explosion radius used for damage.
    /// </summary>
    public void Play(float worldRadius)
    {
        rend = GetComponent<Renderer>();
        mpb  = new MaterialPropertyBlock();

        // Start invisible and at zero scale; the coroutine drives everything.
        transform.localScale = Vector3.zero;
        SetAlpha(0f);

        StartCoroutine(Animate(worldRadius * 2f)); // diameter = scale of a unit sphere
    }

    // ---------------------------------------------------------------
    private IEnumerator Animate(float targetDiameter)
    {
        float elapsed = 0f;

        while (elapsed < duration)
        {
            float t = elapsed / duration;

            // Expand quickly at first, then ease off
            float scaleFactor = Mathf.SmoothStep(0f, 1f, t);
            transform.localScale = Vector3.one * (targetDiameter * scaleFactor);

            // Fade from peakAlpha → 0 as t goes 0 → 1
            SetAlpha(Mathf.Lerp(peakAlpha, 0f, t));

            elapsed += Time.deltaTime;
            yield return null;
        }

        Destroy(gameObject);
    }

    // ---------------------------------------------------------------
    private void SetAlpha(float alpha)
    {
        if (rend == null) return;
        rend.GetPropertyBlock(mpb);
        mpb.SetColor("_BaseColor", new Color(baseColor.r, baseColor.g, baseColor.b, alpha));
        rend.SetPropertyBlock(mpb);
    }
}
