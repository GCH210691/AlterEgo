using UnityEngine;

public class UICrosshairController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private RectTransform canvasRect;
    [SerializeField] private RectTransform crosshairRect;

    [Header("Smoothing")]
    [SerializeField] private float smoothTime = 0.04f;

    private Vector2 targetAnchoredPosition;
    private Vector2 currentVelocity;

    private void Start()
    {
        if (crosshairRect != null)
            targetAnchoredPosition = crosshairRect.anchoredPosition;
    }

    private void Update()
    {
        if (canvasRect == null || crosshairRect == null)
            return;

        Vector2 clampedTarget = ClampToCanvas(targetAnchoredPosition);

        crosshairRect.anchoredPosition = Vector2.SmoothDamp(
            crosshairRect.anchoredPosition,
            clampedTarget,
            ref currentVelocity,
            smoothTime
        );
    }

    public void SetCrosshairPositionNormalized(Vector2 normalizedPosition)
    {
        if (canvasRect == null || crosshairRect == null)
            return;

        normalizedPosition.x = Mathf.Clamp01(normalizedPosition.x);
        normalizedPosition.y = Mathf.Clamp01(normalizedPosition.y);

        float halfCanvasWidth = canvasRect.rect.width * 0.5f;
        float halfCanvasHeight = canvasRect.rect.height * 0.5f;

        float halfCrosshairWidth = crosshairRect.rect.width * 0.5f;
        float halfCrosshairHeight = crosshairRect.rect.height * 0.5f;

        float minX = -halfCanvasWidth + halfCrosshairWidth;
        float maxX = halfCanvasWidth - halfCrosshairWidth;
        float minY = -halfCanvasHeight + halfCrosshairHeight;
        float maxY = halfCanvasHeight - halfCrosshairHeight;

        float targetX = Mathf.Lerp(minX, maxX, normalizedPosition.x);
        float targetY = Mathf.Lerp(minY, maxY, normalizedPosition.y);

        targetAnchoredPosition = new Vector2(targetX, targetY);
    }

    private Vector2 ClampToCanvas(Vector2 pos)
    {
        float halfCanvasWidth = canvasRect.rect.width * 0.5f;
        float halfCanvasHeight = canvasRect.rect.height * 0.5f;

        float halfCrosshairWidth = crosshairRect.rect.width * 0.5f;
        float halfCrosshairHeight = crosshairRect.rect.height * 0.5f;

        float minX = -halfCanvasWidth + halfCrosshairWidth;
        float maxX = halfCanvasWidth - halfCrosshairWidth;
        float minY = -halfCanvasHeight + halfCrosshairHeight;
        float maxY = halfCanvasHeight - halfCrosshairHeight;

        pos.x = Mathf.Clamp(pos.x, minX, maxX);
        pos.y = Mathf.Clamp(pos.y, minY, maxY);

        return pos;
    }
}