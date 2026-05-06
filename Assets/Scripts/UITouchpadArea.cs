using UnityEngine;
using UnityEngine.EventSystems;

public class UITouchpadArea : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
{
    [SerializeField] private RectTransform touchpadRect;
    [SerializeField] private UICrosshairController crosshairController;

    private int activePointerId = -999;
    private bool isTouching = false;

    public void OnPointerDown(PointerEventData eventData)
    {
        if (isTouching)
            return;

        isTouching = true;
        activePointerId = eventData.pointerId;

        UpdateCrosshairFromPointer(eventData);
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (!isTouching || eventData.pointerId != activePointerId)
            return;

        UpdateCrosshairFromPointer(eventData);
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (eventData.pointerId != activePointerId)
            return;

        isTouching = false;
        activePointerId = -999;
    }

    private void UpdateCrosshairFromPointer(PointerEventData eventData)
    {
        if (touchpadRect == null || crosshairController == null)
            return;

        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
            touchpadRect,
            eventData.position,
            eventData.pressEventCamera,
            out Vector2 localPoint))
        {
            Rect rect = touchpadRect.rect;

            float normalizedX = Mathf.InverseLerp(rect.xMin, rect.xMax, localPoint.x);
            float normalizedY = Mathf.InverseLerp(rect.yMin, rect.yMax, localPoint.y);

            Vector2 normalizedPosition = new Vector2(normalizedX, normalizedY);
            crosshairController.SetCrosshairPositionNormalized(normalizedPosition);
        }
    }
}