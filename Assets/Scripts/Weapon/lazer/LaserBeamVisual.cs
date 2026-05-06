using UnityEngine;

public class LaserBeamVisual : MonoBehaviour
{
    [SerializeField] private LineRenderer lineRenderer;
    [SerializeField] private float lifeTime = 0.05f;

    private float baseStartWidth = -1f;
    private float baseEndWidth   = -1f;

    public void ShowBeam(Vector3 startPoint, Vector3 endPoint)
    {
        ShowBeam(startPoint, endPoint, 1f);
    }

    /// <summary>Display the beam, scaling LineRenderer width by widthMultiplier (1f = unchanged).</summary>
    public void ShowBeam(Vector3 startPoint, Vector3 endPoint, float widthMultiplier)
    {
        if (lineRenderer == null)
            lineRenderer = GetComponent<LineRenderer>();

        if (lineRenderer == null)
        {
            Destroy(gameObject);
            return;
        }

        // Cache prefab's authored width once so multiplier is applied to a stable base.
        if (baseStartWidth < 0f) baseStartWidth = lineRenderer.startWidth;
        if (baseEndWidth   < 0f) baseEndWidth   = lineRenderer.endWidth;

        float m = Mathf.Max(0.01f, widthMultiplier);
        lineRenderer.startWidth = baseStartWidth * m;
        lineRenderer.endWidth   = baseEndWidth   * m;

        lineRenderer.positionCount = 2;
        lineRenderer.SetPosition(0, startPoint);
        lineRenderer.SetPosition(1, endPoint);

        Destroy(gameObject, lifeTime);
    }
}