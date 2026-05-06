using UnityEngine;

/// <summary>
/// Fires a single bullet toward the player (with random spread) when told to by EnemyWaveController.
/// Attach to the Enemy prefab alongside EnemyFollower.
/// EnemyWaveController calls Fire() on each unit in sequence during the idle phase.
/// </summary>
public class SnakeEnemyShooter : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform  firePoint;
    [SerializeField] private GameObject bulletPrefab;

    [Header("Bullet Settings")]
    [SerializeField] private float bulletSpeed    = 120f;
    [SerializeField] private float bulletLifetime = 4f;

    [Header("Spread")]
    [Tooltip("World-space radius of the random circle around the player that the bullet aims at. " +
             "Larger = less accurate.")]
    [SerializeField] private float spreadRadius = 8f;

    [Header("Attack")]
    [SerializeField] private EnemyAttackInfo attackInfo = new EnemyAttackInfo
    {
        attackName = "Snake Shot",
        damage     = 1
    };

    // ---------------------------------------------------------------
    private void Awake()
    {
        // Fall back to self if FirePoint child wasn't assigned
        if (firePoint == null)
            firePoint = transform.Find("FirePoint") ?? transform;
    }

    // ---------------------------------------------------------------
    /// <summary>
    /// Called by EnemyWaveController to fire one bullet toward the player.
    /// </summary>
    public void Fire(Transform player)
    {
        if (bulletPrefab == null || firePoint == null || player == null)
        {
            Debug.LogWarning($"[SnakeEnemyShooter] {name}: missing reference — " +
                             $"bulletPrefab={bulletPrefab != null}, firePoint={firePoint != null}, player={player != null}");
            return;
        }

        // Aim at a random point inside a circle centred on the player
        Vector2 offset    = Random.insideUnitCircle * spreadRadius;
        Vector3 targetPos = PlayerTargetProvider.ResolvePosition(player) + new Vector3(offset.x, offset.y, 0f);
        Vector3 direction = (targetPos - firePoint.position).normalized;

        GameObject bulletObj  = Instantiate(bulletPrefab, firePoint.position, Quaternion.identity);
        EnemyProjectile proj  = bulletObj.GetComponent<EnemyProjectile>();

        if (proj == null)
        {
            Debug.LogWarning($"[SnakeEnemyShooter] bulletPrefab '{bulletPrefab.name}' is missing EnemyProjectile component.");
            Destroy(bulletObj);
            return;
        }

        proj.Initialize(direction, bulletSpeed, bulletLifetime, attackInfo, transform.root);
    }
}
