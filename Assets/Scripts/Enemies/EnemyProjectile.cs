using UnityEngine;

public class EnemyProjectile : MonoBehaviour
{
    [Header("Settings")]
    [SerializeField] private bool rotateToMovementDirection = true;
    [SerializeField] private Vector3 rotationOffsetEuler = new Vector3(90f, 0f, 0f);

    [Header("Runtime")]
    [SerializeField] private float speed = 80f;
    [SerializeField] private float lifetime = 3f;
    [SerializeField] private bool destroyOnNonPlayerHit = true;

    private bool hasResolvedHit = false;
    private Collider ownCollider;
    private Vector3 moveDirection;
    private EnemyAttackInfo attackInfo;
    private Transform ownerRoot;
    private bool initialized;

    public void Initialize(
        Vector3 direction,
        float projectileSpeed,
        float projectileLifetime,
        EnemyAttackInfo info,
        Transform owner)
    {
        moveDirection = direction.normalized;
        if (rotateToMovementDirection && moveDirection.sqrMagnitude > 0.0001f)
        {
            transform.rotation = Quaternion.LookRotation(moveDirection) * Quaternion.Euler(rotationOffsetEuler);
        }
        speed = projectileSpeed;
        lifetime = projectileLifetime;
        attackInfo = info;
        ownerRoot = owner;
        initialized = true;

        Destroy(gameObject, lifetime);
    }
    private void Awake()
    {
        ownCollider = GetComponent<Collider>();
    }

    private void Update()
    {
        if (!initialized)
            return;

        transform.position += moveDirection * speed * Time.deltaTime;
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