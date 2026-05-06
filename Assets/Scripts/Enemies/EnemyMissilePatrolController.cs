using UnityEngine;

public class EnemyMissilePatrolController : MonoBehaviour
{
    [Header("References")]
    public Camera mainCamera;
    public Transform playerTarget;
    public GameObject enemyPrefab;
    public GameObject missilePrefab;

    [Header("Depth")]
    public float minZ = 60f;
    public float maxZ = 100f;

    [Header("Spawn Area")]
    [Range(0f, 0.45f)] public float visibleMarginX = 0.10f;
    [Range(0f, 0.45f)] public float visibleMarginY = 0.12f;

    [Header("Movement")]
    public float patrolSpeed = 45f;
    public float turnSpeedDegrees = 180f;
    public float retargetInterval = 2.4f;

    [Header("Movement Constraints")]
    public float minWorldXChange = 50f;
    public float minWorldYChange = 50f;
    public float minWorldY = 20f;

    [Header("Facing")]
    public Vector3 rotationOffsetEuler = Vector3.zero;

    [Header("Missile Burst")]
    public float firstBurstDelay = 1f;
    public float burstCooldown = 4f;
    public int missilesPerBurst = 3;
    public float intervalBetweenMissiles = 0.3f;
    public float telegraphDuration = 0.35f;

    [Header("Missile Stats")]
    public float missileSpeed = 45f;
    public float missileTurnSpeedDegrees = 140f;
    public float missileLifetime = 5f;
    public string missileAttackName = "Tracking Missile";
    public int missileDamage = 1;
    public bool missileIsParryable = true;
    public bool missileIgnoreDashInvulnerability = false;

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

        if (enemyPrefab == null || missilePrefab == null || mainCamera == null)
        {
            Debug.LogWarning("EnemyMissilePatrolController is missing enemyPrefab, missilePrefab, or mainCamera.");
            Destroy(gameObject);
            return;
        }

        SpawnEnemy();
    }

    private void SpawnEnemy()
    {
        float chosenZ = Random.Range(minZ, maxZ);
        Vector3 spawnPos = GetSpawnPoint(chosenZ);

        GameObject enemyObj = Instantiate(enemyPrefab, spawnPos, Quaternion.identity);

        EnemyFollower oldFollower = enemyObj.GetComponent<EnemyFollower>();
        if (oldFollower != null)
            oldFollower.enabled = false;

        EnemyDropMover oldDropMover = enemyObj.GetComponent<EnemyDropMover>();
        if (oldDropMover != null)
            oldDropMover.enabled = false;

        EnemySideTrackerMover oldSideMover = enemyObj.GetComponent<EnemySideTrackerMover>();
        if (oldSideMover != null)
            oldSideMover.enabled = false;

        EnemyMissilePatrolMover mover = enemyObj.GetComponent<EnemyMissilePatrolMover>();
        if (mover == null)
            mover = enemyObj.AddComponent<EnemyMissilePatrolMover>();

        mover.Initialize(
            mainCamera,
            chosenZ,
            patrolSpeed,
            turnSpeedDegrees,
            retargetInterval,
            visibleMarginX,
            visibleMarginY,
            minWorldXChange,
            minWorldYChange,
            minWorldY
        );

        EnemyTrackingMissileShooter shooter = enemyObj.GetComponent<EnemyTrackingMissileShooter>();
        if (shooter == null)
            shooter = enemyObj.AddComponent<EnemyTrackingMissileShooter>();

        EnemyAttackInfo attackInfo = new EnemyAttackInfo
        {
            attackName = missileAttackName,
            damage = missileDamage,
            isParryable = missileIsParryable,
            ignoreDashInvulnerability = missileIgnoreDashInvulnerability
        };

        shooter.Initialize(
            playerTarget,
            missilePrefab,
            firstBurstDelay,
            burstCooldown,
            missilesPerBurst,
            intervalBetweenMissiles,
            telegraphDuration,
            missileSpeed,
            missileTurnSpeedDegrees,
            missileLifetime,
            attackInfo
        );

        EnemyHealth health = enemyObj.GetComponent<EnemyHealth>();
        if (health == null)
            health = enemyObj.AddComponent<EnemyHealth>();

        health.SetDeathCallback(NotifyEnemyDestroyed);
        aliveEnemyHealth = health;

        if (rotationOffsetEuler != Vector3.zero)
            enemyObj.transform.rotation = Quaternion.Euler(rotationOffsetEuler);
    }

    public void NotifyEnemyDestroyed(EnemyHealth deadEnemy)
    {
        if (deadEnemy == aliveEnemyHealth)
        {
            Destroy(gameObject);
        }
    }

    private Vector3 GetSpawnPoint(float chosenZ)
    {
        Vector3 leftPoint = ViewportToPlanePoint(visibleMarginX, 0.5f, chosenZ);
        Vector3 rightPoint = ViewportToPlanePoint(1f - visibleMarginX, 0.5f, chosenZ);
        Vector3 bottomPoint = ViewportToPlanePoint(0.5f, visibleMarginY, chosenZ);
        Vector3 topPoint = ViewportToPlanePoint(0.5f, 1f - visibleMarginY, chosenZ);

        float x = Random.Range(leftPoint.x, rightPoint.x);
        float y = Random.Range(Mathf.Max(bottomPoint.y, minWorldY), topPoint.y);

        return new Vector3(x, y, chosenZ);
    }

    private Vector3 ViewportToPlanePoint(float viewportX, float viewportY, float worldZ)
    {
        float camToPlane = worldZ - mainCamera.transform.position.z;
        Vector3 point = mainCamera.ViewportToWorldPoint(new Vector3(viewportX, viewportY, camToPlane));
        point.z = worldZ;
        return point;
    }
}