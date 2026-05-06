using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EnemyWaveController : MonoBehaviour
{
    [Header("References")]
    public Camera mainCamera;
    public GameObject enemyPrefab;

    [Header("Wave Settings")]
    public int enemyCount = 6;
    public float spacing = 28f;
    public float enterSpeed = 180f;
    public float exitSpeed = 240f;
    public float stayDuration = 10f;

    [Header("Plane")]
    public float fixedZ = 60f;

    [Header("Camera Bounds")]
    public float spawnOffset = 25f;
    [Range(0f, 0.45f)] public float visibleMarginX = 0.15f;
    [Range(0f, 0.45f)] public float visibleMarginY = 0.20f;

    [Header("Offscreen Cleanup")]
    public float destroyViewportMargin = 0.12f;

    [Header("History Follow")]
    public int historySpacing = 30;
    public int maxHistory = 400;

    [Header("Retreat Spread")]
    public float retreatSpread = 8f;

    [Header("Shooting")]
    [Tooltip("Delay in seconds between each enemy firing in the sequence.")]
    public float shotDelay = 0.3f;
    [Tooltip("How many full sequential fire sweeps the wave performs while idle. " +
             "1 = each enemy fires once; 2 = twice, etc.")]
    public int shotsPerIdle = 1;

    private readonly List<Transform> enemyTransforms = new();
    private readonly List<EnemyFollower> followers = new();
    private readonly List<EnemyHealth> healths = new();

    private Vector3 leaderEnterTarget;
    private bool retreating = false;
    private bool isIdle     = false;

    private enum SpawnSide
    {
        Left,
        Right,
        Top
    }

    private SpawnSide spawnSide;
    private SpawnSide exitSide;

    void Start()
    {
        if (mainCamera == null)
            mainCamera = Camera.main;

        CreateWave();
        StartCoroutine(WaveRoutine());
    }

    void Update()
    {
        if (!retreating || mainCamera == null) return;

        for (int i = enemyTransforms.Count - 1; i >= 0; i--)
        {
            Transform enemy = enemyTransforms[i];

            if (enemy == null)
            {
                RemoveEnemyAtIndex(i, false);
                continue;
            }

            Vector3 viewPos = mainCamera.WorldToViewportPoint(enemy.position);

            bool farOutsideScreen =
                viewPos.z <= 0f ||
                viewPos.x < -destroyViewportMargin ||
                viewPos.x > 1f + destroyViewportMargin ||
                viewPos.y < -destroyViewportMargin ||
                viewPos.y > 1f + destroyViewportMargin;

            if (farOutsideScreen)
            {
                Destroy(enemy.gameObject);
                RemoveEnemyAtIndex(i, false);
            }
        }

        if (enemyTransforms.Count == 0)
        {
            Destroy(gameObject);
        }
    }

    void CreateWave()
    {
        spawnSide = (SpawnSide)Random.Range(0, 3);

        Vector3 leaderSpawnPos = GetSpawnPosition(spawnSide);
        leaderEnterTarget = GetVisibleIdlePosition();

        EnemyFollower previousFollower = null;

        for (int i = 0; i < enemyCount; i++)
        {
            Vector3 spawnPos = leaderSpawnPos - GetChainOffset(spawnSide) * spacing * i;
            spawnPos.z = fixedZ;

            GameObject obj = Instantiate(
                enemyPrefab,
                spawnPos,
                enemyPrefab.transform.rotation
            );

            Transform current = obj.transform;
            enemyTransforms.Add(current);

            EnemyFollower follower = obj.GetComponent<EnemyFollower>();
            if (follower == null)
                follower = obj.AddComponent<EnemyFollower>();

            follower.isLeader = (i == 0);
            follower.targetToFollow = previousFollower;
            follower.moveSpeed = enterSpeed;
            follower.fixedZ = fixedZ;
            follower.historySpacing = historySpacing;
            follower.maxHistory = maxHistory;

            if (i == 0)
            {
                follower.SetLeaderTargets(
                    () => leaderEnterTarget,
                    () => enterSpeed
                );
            }

            EnemyHealth health = obj.GetComponent<EnemyHealth>();
            if (health == null)
                health = obj.AddComponent<EnemyHealth>();

            health.SetOwnerWave(this);

            followers.Add(follower);
            healths.Add(health);
            previousFollower = follower;
        }
    }

    IEnumerator WaveRoutine()
    {
        yield return new WaitUntil(() => LeaderReached(leaderEnterTarget, 2.5f));

        for (int i = 0; i < followers.Count; i++)
        {
            if (followers[i] != null)
                followers[i].EnterHold();
        }

        isIdle = true;
        StartCoroutine(FireSequence());

        yield return new WaitForSeconds(stayDuration);

        isIdle = false;

        if (followers.Count > 0)
        {
            StartRetreatForWholeWave();
        }
        else
        {
            Destroy(gameObject);
        }
    }

    IEnumerator FireSequence()
    {
        Transform player = FindPlayerTransform();
        if (player == null) yield break;

        for (int round = 0; round < shotsPerIdle; round++)
        {
            for (int i = 0; i < followers.Count; i++)
            {
                if (!isIdle) yield break;               // retreat started — stop shooting
                if (followers[i] == null) continue;

                var shooter = followers[i].GetComponent<SnakeEnemyShooter>();
                if (shooter != null) shooter.Fire(player);

                yield return new WaitForSeconds(shotDelay);
            }
        }
    }

    Transform FindPlayerTransform()
    {
        var receiver = FindObjectOfType<PlayerHitReceiver>();
        if (receiver != null) return receiver.transform;

        GameObject playerObj = GameObject.FindWithTag("Player");
        return playerObj != null ? playerObj.transform : null;
    }

    void StartRetreatForWholeWave()
    {
        retreating = true;
        isIdle     = false;
        exitSide = (SpawnSide)Random.Range(0, 3);

        Vector3 retreatDir = GetExitDirection(exitSide);
        Vector3 perpendicular = new Vector3(-retreatDir.y, retreatDir.x, 0f);

        float centerOffset = (followers.Count - 1) * 0.5f;

        for (int i = 0; i < followers.Count; i++)
        {
            if (followers[i] == null) continue;

            followers[i].ExitHold();

            float spreadAmount = (i - centerOffset) * retreatSpread;
            Vector3 finalDir = (retreatDir + perpendicular * (spreadAmount * 0.03f)).normalized;

            followers[i].StartRetreat(finalDir, exitSpeed);
        }
    }

    public void NotifyEnemyDestroyed(EnemyHealth deadHealth)
    {
        if (deadHealth == null) return;

        for (int i = 0; i < healths.Count; i++)
        {
            if (healths[i] == deadHealth)
            {
                RemoveEnemyAtIndex(i, true);
                return;
            }
        }
    }

    void RemoveEnemyAtIndex(int index, bool repairFormation)
    {
        if (index < 0 || index >= enemyTransforms.Count)
            return;

        enemyTransforms.RemoveAt(index);

        if (index < followers.Count)
            followers.RemoveAt(index);

        if (index < healths.Count)
            healths.RemoveAt(index);

        if (repairFormation)
        {
            RepairFormationAfterDeath();
        }
    }

    void RepairFormationAfterDeath()
    {
        if (retreating)
        {
            return;
        }

        EnemyFollower previousFollower = null;

        for (int i = 0; i < followers.Count; i++)
        {
            EnemyFollower follower = followers[i];
            if (follower == null) continue;

            follower.isLeader = (i == 0);
            follower.targetToFollow = previousFollower;
            follower.fixedZ = fixedZ;
            follower.moveSpeed = enterSpeed;
            follower.historySpacing = historySpacing;
            follower.maxHistory = maxHistory;

            if (i == 0)
            {
                follower.SetLeaderTargets(
                    () => leaderEnterTarget,
                    () => enterSpeed
                );
            }

            previousFollower = follower;
        }
    }

    bool LeaderReached(Vector3 target, float threshold)
    {
        if (enemyTransforms.Count == 0 || enemyTransforms[0] == null)
            return true;

        Vector3 a = enemyTransforms[0].position;
        a.z = fixedZ;

        Vector3 b = target;
        b.z = fixedZ;

        return Vector3.Distance(a, b) <= threshold;
    }

    Vector3 GetVisibleIdlePosition()
    {
        float vx = Random.Range(visibleMarginX, 1f - visibleMarginX);
        float vy = Random.Range(visibleMarginY, 1f - visibleMarginY);
        return ViewportToPlanePoint(vx, vy, fixedZ);
    }

    Vector3 GetSpawnPosition(SpawnSide side)
    {
        float randomY = Random.Range(0.25f, 0.90f);
        float randomX = Random.Range(0.15f, 0.85f);

        switch (side)
        {
            case SpawnSide.Left:
                return ViewportToPlanePoint(0f, randomY, fixedZ) + Vector3.left * spawnOffset;

            case SpawnSide.Right:
                return ViewportToPlanePoint(1f, randomY, fixedZ) + Vector3.right * spawnOffset;

            default:
                return ViewportToPlanePoint(randomX, 1f, fixedZ) + Vector3.up * spawnOffset;
        }
    }

    Vector3 GetExitDirection(SpawnSide side)
    {
        switch (side)
        {
            case SpawnSide.Left: return Vector3.left;
            case SpawnSide.Right: return Vector3.right;
            default: return Vector3.up;
        }
    }

    Vector3 GetChainOffset(SpawnSide side)
    {
        switch (side)
        {
            case SpawnSide.Left: return Vector3.right;
            case SpawnSide.Right: return Vector3.left;
            case SpawnSide.Top: return Vector3.down;
            default: return Vector3.right;
        }
    }

    Vector3 ViewportToPlanePoint(float viewportX, float viewportY, float worldZ)
    {
        float camToPlane = worldZ - mainCamera.transform.position.z;
        Vector3 point = mainCamera.ViewportToWorldPoint(new Vector3(viewportX, viewportY, camToPlane));
        point.z = worldZ;
        return point;
    }
}