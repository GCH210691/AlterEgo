using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>
/// "Retro look" toggle. While this component is enabled, the active URP asset
/// renders at a fraction of native resolution and upscales with point filter,
/// producing a chunky, late-90s 3D-game appearance. Original settings are
/// restored on disable / destroy so this is safe to attach scene-locally.
///
/// Drop one on a GameObject in the demoscene. No other wiring required.
/// </summary>
[DisallowMultipleComponent]
public class RetroLook : MonoBehaviour
{
    [Header("Retro Render Scale")]
    [Tooltip("Fraction of native resolution to render at. 0.4–0.5 reads strongly retro; lower = chunkier. The output is then point-upscaled to native.")]
    [Range(0.2f, 1f)] public float renderScale = 0.45f;

    [Tooltip("If true, upscale the low-res frame with nearest-neighbor (point) filtering. This is what makes pixels look crunchy instead of blurry.")]
    public bool pointUpscale = true;

    [Header("Optional Look Tweaks")]
    [Tooltip("Disable HDR while retro is active. Old hardware was LDR; this also flattens highlights.")]
    public bool disableHdr = true;

    [Tooltip("Disable MSAA while retro is active. Aliasing reads as authentic for the era.")]
    public bool disableMsaa = true;

    // ─── Cached originals (restored on disable) ─────────────────────────────
    private bool   cached;
    private float  origRenderScale;
    private UpscalingFilterSelection origUpscale;
    private bool   origHdr;
    private MsaaQuality origMsaa;

    private void OnEnable()
    {
        var urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
        if (urp == null)
        {
            Debug.LogWarning("[RetroLook] Active render pipeline is not URP. Disabling.");
            enabled = false;
            return;
        }

        if (!cached)
        {
            origRenderScale = urp.renderScale;
            origUpscale     = urp.upscalingFilter;
            origHdr         = urp.supportsHDR;
            origMsaa        = (MsaaQuality)urp.msaaSampleCount;
            cached = true;
        }

        urp.renderScale     = Mathf.Clamp(renderScale, 0.2f, 1f);
        urp.upscalingFilter = pointUpscale ? UpscalingFilterSelection.Point : UpscalingFilterSelection.Linear;
        if (disableHdr)  urp.supportsHDR     = false;
        if (disableMsaa) urp.msaaSampleCount = (int)MsaaQuality.Disabled;

        Debug.Log($"[RetroLook] ON — scale={urp.renderScale:F2}, upscale={urp.upscalingFilter}, hdr={urp.supportsHDR}, msaa={urp.msaaSampleCount}");
    }

    private void OnDisable()
    {
        if (!cached) return;
        var urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
        if (urp == null) return;

        urp.renderScale     = origRenderScale;
        urp.upscalingFilter = origUpscale;
        urp.supportsHDR     = origHdr;
        urp.msaaSampleCount = (int)origMsaa;

        Debug.Log("[RetroLook] OFF — original URP settings restored.");
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        // Live-update while playing in the editor so designers can tune the
        // scale slider without re-entering play mode.
        if (Application.isPlaying && enabled && cached)
        {
            var urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (urp == null) return;
            urp.renderScale     = Mathf.Clamp(renderScale, 0.2f, 1f);
            urp.upscalingFilter = pointUpscale ? UpscalingFilterSelection.Point : UpscalingFilterSelection.Linear;
        }
    }
#endif
}
