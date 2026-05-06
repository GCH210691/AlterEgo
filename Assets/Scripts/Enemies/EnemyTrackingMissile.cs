using UnityEngine;

public class EnemyTrackingMissile : MonoBehaviour
{
    [Header("Runtime")]
    [SerializeField] private float speed = 45f;
    [SerializeField] private float turnSpeedDegrees = 180f;
    [SerializeField] private float lifetime = 5f;
    [SerializeField] private bool destroyOnNonPlayerHit = true;

    [Header("Rotation")]
    [SerializeField] private bool rotateToMovementDirection = true;
    [SerializeField] private Vector3 rotationOffsetEuler = new Vector3(90f, 0f, 0f);

    private Transform target;
    private EnemyAttackInfo attackInfo;
    private Transform ownerRoot;
    private bool initialized;
    private bool hasResolvedHit;

    private Vector3 moveDirection;
    private Collider ownCollider;

    private void Awake()
    {
        ownCollider = GetComponent<Collider>();
    }

    public void Initialize(
        Transform trackingTarget,
        Vector3 initialDirection,
        float missileSpeed,
        float missileTurnSpeedDegrees,
        float missileLifetime,
        EnemyAttackInfo info,
        Transform owner)
    {
        target = trackingTarget;
        moveDirection = initialDirection.normalized;
        speed = missileSpeed;
        turnSpeedDegrees = missileTurnSpeedDegrees;
        lifetime = missileLifetime;
        attackInfo = info;
        ownerRoot = owner;

        initialized = true;
        hasResolvedHit = false;

        if (rotateToMovementDirection && moveDirection.sqrMagnitude > 0.0001f)
        {
            transform.rotation = Quaternion.LookRotation(moveDirection) * Quaternion.Euler(rotationOffsetEuler);
        }

        Destroy(gameObject, lifetime);
    }

    private void Update()
    {
        if (!initialized || hasResolvedHit)
            return;

        UpdateTracking();
        transform.position += moveDirection * speed * Time.deltaTime;

        if (rotateToMovementDirection && moveDirection.sqrMagnitude > 0.0001f)
        {
            transform.rotation = Quaternion.LookRotation(moveDirection) * Quaternion.Euler(rotationOffsetEuler);
        }
    }

    private void UpdateTracking()
    {
        if (target == null)
            return;

        Vector3 desiredDirection = (PlayerTargetProvider.ResolvePosition(target) - transform.position).normalized;

        if (desiredDirection.sqrMagnitude <= 0.0001f)
            return;

        float maxRadiansStep = turnSpeedDegrees * Mathf.Deg2Rad * Time.deltaTime;
        moveDirection = Vector3.RotateTowards(moveDirection, desiredDirection, maxRadiansStep, 0f).normalized;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!initialized || hasResolvedHit)
            return;

        if (ownerRoot != null && other.transform.IsChildOf(ownerRoot))
            return;

        PlayerHitReceiver hitReceiver = other.GetComponentInParent<PlayerHitReceiver>();
        if (hitReceiver != null)
        {
            hasResolvedHit = true;
            initialized = false;

            if (ownCollider != null)
                ownCollider.enabled = false;

            hitReceiver.TryReceiveHit(attackInfo, gameObject);
            Destroy(gameObject);
            return;
        }

        if (!other.isTrigger && destroyOnNonPlayerHit)
        {
            hasResolvedHit = true;
            initialized = false;

            if (ownCollider != null)
                ownCollider.enabled = false;

            Destroy(gameObject);
        }
    }
}