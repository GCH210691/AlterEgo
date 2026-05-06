using UnityEngine;

public class FloorLoop : MonoBehaviour
{
    [Header("References")]
    public Transform player;

    [Header("Movement")]
    public float moveSpeed = 20f;

    [Header("Loop Settings")]
    public int totalPlanes = 5;
    public float basePlaneLength = 10f;   // Unity Plane default size on Z
    public float extraBehindOffset = 5f;  // small buffer so recycle feels smooth

    private float planeLength;
    private float halfPlaneLength;
    private float loopLength;

    private void Start()
    {
        // Real world length of this plane on Z
        planeLength = basePlaneLength * transform.localScale.z;
        halfPlaneLength = planeLength * 0.5f;
        loopLength = planeLength * totalPlanes;
    }

    private void Update()
    {
        if (player == null)
            return;

        // Move floor backward
        transform.position += Vector3.back * moveSpeed * Time.deltaTime;

        // Recycle once the whole plane is behind the player
        float recyclePoint = player.position.z - halfPlaneLength - extraBehindOffset;

        if (transform.position.z < recyclePoint)
        {
            transform.position += new Vector3(0f, 0f, loopLength);
        }
    }
}