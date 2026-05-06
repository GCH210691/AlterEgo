using UnityEngine;

public class EnemySideTrackerController : MonoBehaviour
{
    [Header("References")]
    public Camera mainCamera;
    public Transform playerTarget;
    public GameObject enemyPrefab;

    [Header("Z Planes")]
    public float spawnZ = 80f;
    public float activeZ = 60f;

    [Header("Spawn")]
    public float spawnOffset = 25f;

    [Header("Visible Area")]
    [Range(0f, 0.45f)] public float visibleMarginX = 0.10f;
    [Range(0f, 0.45f)] public float visibleMarginY = 0.12f;

    [Header("Entry Target")]
    [Range(0f, 0.20f)] public float centerGap = 0.04f;

    [Header("Movement Timing")]
    [Min(0.1f)] public float entryDuration = 1.8f;
    [Min(0.1f)] public float retargetInterval = 4f;
    [Min(0.1f)] public float retargetMoveDuration = 1.1f;

    [Header("Follow Around Player (Viewport Offset)")]
    [Range(0.01f, 0.5f)] public float followRangeX = 0.20f;
    [Range(0.01f, 0.5f)] public float followRangeY = 0.16f;

    [Header("Projectile Attack")]
    public GameObject projectilePrefab;
    public float firstShotDelayAfterEntry = 0.75f;
    public float shotCooldown = 2.4f;
    public float telegraphDuration = 0.25f;
    public float projectileSpeed = 110f;
    public float projectileLifetime = 3f;
    public string projectileAttackName = "Parry Shot";
    public int projectileDamage = 1;
    public bool projectileIsParryable = true;
    public bool projectileIgnoreDashInvulnerability = false;

    private EnemyHealth aliveEnemyHealth;

    private void Start()
    {
        if (mainCamera == null)
            mainCamera = Camera.main;

        if (playerTarget == null)
        {
            GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
            if (playerObj != null)
                playerTarget = playerObj.transform;
        }

        if (enemyPrefab == null || mainCamera == null)
        {
            Debug.LogWarning("EnemySideTrackerController is missing enemyPrefab or mainCamera.");
            Destroy(gameObject);
            return;
        }

        SpawnEnemy();
    }

    private void SpawnEnemy()
    {
        bool spawnFromRight = Random.value > 0.5f;

        Vector3 spawnPos = GetSideSpawnPosition(spawnFromRight);
        Vector3 entryTarget = GetOppositeSideEntryTarget(spawnFromRight);

        GameObject enemyObj = Instantiate(enemyPrefab, spawnPos, enemyPrefab.transform.rotation);

        EnemyFollower oldFollower = enemyObj.GetComponent<EnemyFollower>();
        if (oldFollower != null)
            oldFollower.enabled = false;

        EnemyDropMover oldDropMover = enemyObj.GetComponent<EnemyDropMover>();
        if (oldDropMover != null)
            oldDropMover.enabled = false;

        EnemySideTrackerMover mover = enemyObj.GetComponent<EnemySideTrackerMover>();
        if (mover == null)
            mover = enemyObj.AddComponent<EnemySideTrackerMover>();

        mover.Initialize(
            mainCamera,
            playerTarget,
            activeZ,
            entryTarget,
            entryDuration,
            retargetInterval,
            retargetMoveDuration,
            visibleMarginX,
            visibleMarginY,
            followRangeX,
            followRangeY
        );

        EnemyParryShooter shooter = enemyObj.GetComponent<EnemyParryShooter>();
        if (shooter == null)
            shooter = enemyObj.AddComponent<EnemyParryShooter>();

        EnemyAttackInfo attackInfo = new EnemyAttackInfo
        {
            attackName = projectileAttackName,
            damage = projectileDamage,
            isParryable = projectileIsParryable,
            ignoreDashInvulnerability = projectileIgnoreDashInvulnerability
        };

        shooter.Initialize(
            playerTarget,
            projectilePrefab,
            entryDuration + firstShotDelayAfterEntry,
            shotCooldown,
            telegraphDuration,
            projectileSpeed,
            projectileLifetime,
            attackInfo
        );

        EnemyHealth health = enemyObj.GetComponent<EnemyHealth>();
        if (health == null)
            health = enemyObj.AddComponent<EnemyHealth>();

        health.SetDeathCallback(NotifyEnemyDestroyed);
        aliveEnemyHealth = health;
    }

    public void NotifyEnemyDestroyed(EnemyHealth deadEnemy)
    {
        if (deadEnemy == aliveEnemyHealth)
        {
            Destroy(gameObject);
        }
    }

    private Vector3 GetSideSpawnPosition(bool spawnFromRight)
    {
        float randomY = Random.Range(visibleMarginY, 1f - visibleMarginY);

        if (spawnFromRight)
        {
            return ViewportToPlanePoint(1f, randomY, spawnZ) + Vector3.right * spawnOffset;
        }

        return ViewportToPlanePoint(0f, randomY, spawnZ) + Vector3.left * spawnOffset;
    }

    private Vector3 GetOppositeSideEntryTarget(bool spawnFromRight)
    {
        float targetX;

        if (spawnFromRight)
        {
            targetX = Random.Range(visibleMarginX, 0.5f - centerGap);
        }
        else
        {
            targetX = Random.Range(0.5f + centerGap, 1f - visibleMarginX);
        }

        float targetY = Random.Range(visibleMarginY, 1f - visibleMarginY);

        return ViewportToPlanePoint(targetX, targetY, activeZ);
    }

    private Vector3 ViewportToPlanePoint(float viewportX, float viewportY, float worldZ)
    {
        float camToPlane = worldZ - mainCamera.transform.position.z;
        Vector3 point = mainCamera.ViewportToWorldPoint(new Vector3(viewportX, viewportY, camToPlane));
        point.z = worldZ;
        return point;
    }
}