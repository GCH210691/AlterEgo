using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EmpPulseVfx : MonoBehaviour
{
    [Header("Animation")]
    [SerializeField] private float growDuration = 0.25f;
    [SerializeField] private float holdDuration = 0.08f;
    [SerializeField] private float startScaleMultiplier = 0.1f;

    private readonly List<Material> materials = new();
    private readonly List<string> colorProps = new();
    private readonly List<Color> baseColors = new();

    private Vector3 baseScale;
    private float baseDiameter = 1f;

    private void Awake()
    {
        baseScale = transform.localScale;
        CacheMaterials();
        CacheBaseDiameter();
    }

    public void Play(float targetRadius)
    {
        StartCoroutine(PlayRoutine(targetRadius));
    }

    private IEnumerator PlayRoutine(float targetRadius)
    {
        float targetDiameter = targetRadius * 2f;
        float scaleMultiplier = targetDiameter / Mathf.Max(baseDiameter, 0.001f);

        Vector3 startScale = baseScale * startScaleMultiplier;
        Vector3 endScale = baseScale * scaleMultiplier;

        transform.localScale = startScale;

        float elapsed = 0f;

        while (elapsed < growDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / growDuration);
            transform.localScale = Vector3.Lerp(startScale, endScale, t);
            yield return null;
        }

        transform.localScale = endScale;

        if (holdDuration > 0f)
            yield return new WaitForSeconds(holdDuration);

        Destroy(gameObject);
    }

    private void CacheMaterials()
    {
        materials.Clear();
        colorProps.Clear();
        baseColors.Clear();

        Renderer[] renderers = GetComponentsInChildren<Renderer>(true);

        foreach (Renderer r in renderers)
        {
            Material[] mats = r.materials; // creates instance materials

            foreach (Material mat in mats)
            {
                if (mat == null)
                    continue;

                string colorProp = null;

                if (mat.HasProperty("_BaseColor"))
                    colorProp = "_BaseColor";
                else if (mat.HasProperty("_Color"))
                    colorProp = "_Color";

                if (string.IsNullOrEmpty(colorProp))
                    continue;

                materials.Add(mat);
                colorProps.Add(colorProp);
                baseColors.Add(mat.GetColor(colorProp));
            }
        }
    }

    private void CacheBaseDiameter()
    {
        Renderer[] renderers = GetComponentsInChildren<Renderer>(true);

        if (renderers.Length == 0)
        {
            baseDiameter = 1f;
            return;
        }

        Bounds combined = renderers[0].bounds;

        for (int i = 1; i < renderers.Length; i++)
            combined.Encapsulate(renderers[i].bounds);

        baseDiameter = Mathf.Max(combined.size.x, combined.size.y, combined.size.z);
    }

    private void SetAlpha(float alpha)
    {
        for (int i = 0; i < materials.Count; i++)
        {
            if (materials[i] == null)
                continue;

            Color c = baseColors[i];
            c.a *= alpha;
            materials[i].SetColor(colorProps[i], c);
        }
    }
}