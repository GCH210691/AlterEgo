using UnityEngine;

public class EnemyDropMover : MonoBehaviour
{
    [SerializeField] private float fixedZ = 60f;
    [SerializeField] private float descendSpeed = 25f;
    [SerializeField] private float stopDistance = 0.05f;

    private Vector3 idleTarget;
    private bool initialized = false;
    private bool reachedIdle = false;

    public void Initialize(Vector3 targetPosition, float moveSpeed, float zPlane)
    {
        idleTarget = targetPosition;
        idleTarget.z = zPlane;

        descendSpeed = moveSpeed;
        fixedZ = zPlane;
        initialized = true;
    }

    private void Update()
    {
        if (!initialized || reachedIdle)
            return;

        transform.position = Vector3.MoveTowards(
            transform.position,
            idleTarget,
            descendSpeed * Time.deltaTime
        );

        Vector3 pos = transform.position;
        pos.z = fixedZ;
        transform.position = pos;

        if (Vector3.Distance(transform.position, idleTarget) <= stopDistance)
        {
            transform.position = idleTarget;
            reachedIdle = true;
        }
    }
}