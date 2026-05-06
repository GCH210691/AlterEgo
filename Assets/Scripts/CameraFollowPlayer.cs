using UnityEngine;

public class CameraFollowPlayer : MonoBehaviour
{
    [Header("Target")]
    public Transform target;

    [Header("Offset")]
    public Vector3 offset = new Vector3(0f, 16f, -58.2f);

    [Header("Catch-up Speed")]
    public float followSpeed = 8f;

    [Header("Safe Zone (Viewport Space)")]
    [Range(0f, 1f)] public float leftEdge = 0.10f;
    [Range(0f, 1f)] public float rightEdge = 0.90f;
    [Range(0f, 1f)] public float bottomEdge = 0.10f;
    [Range(0f, 1f)] public float topEdge = 0.90f;

    [Header("Axis Control")]
    public bool followX = true;
    public bool followY = true;

    private Camera cam;

    private void Start()
    {
        cam = GetComponent<Camera>();

        if (target != null)
        {
            Vector3 startPos = target.position + offset;
            transform.position = startPos;
        }
    }

    private void LateUpdate()
    {
        if (target == null || cam == null)
            return;

        Vector3 desiredPos = transform.position;
        Vector3 targetViewport = cam.WorldToViewportPoint(target.position);

        if (followX)
        {
            if (targetViewport.x < leftEdge)
            {
                float dx = leftEdge - targetViewport.x;
                desiredPos.x -= dx * GetWorldWidthAtTargetDepth();
            }
            else if (targetViewport.x > rightEdge)
            {
                float dx = targetViewport.x - rightEdge;
                desiredPos.x += dx * GetWorldWidthAtTargetDepth();
            }
        }
        else
        {
            desiredPos.x = target.position.x + offset.x;
        }

        if (followY)
        {
            if (targetViewport.y < bottomEdge)
            {
                float dy = bottomEdge - targetViewport.y;
                desiredPos.y -= dy * GetWorldHeightAtTargetDepth();
            }
            else if (targetViewport.y > topEdge)
            {
                float dy = targetViewport.y - topEdge;
                desiredPos.y += dy * GetWorldHeightAtTargetDepth();
            }
        }
        else
        {
            desiredPos.y = target.position.y + offset.y;
        }

        desiredPos.z = target.position.z + offset.z;

        transform.position = Vector3.Lerp(transform.position, desiredPos, followSpeed * Time.deltaTime);
    }

    private float GetWorldHeightAtTargetDepth()
    {
        float distance = Mathf.Abs(transform.position.z - target.position.z);
        return 2f * distance * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
    }

    private float GetWorldWidthAtTargetDepth()
    {
        return GetWorldHeightAtTargetDepth() * cam.aspect;
    }
}