using System.Collections.Generic;
using UnityEngine;

public class EnemyDropPairController : MonoBehaviour
{
    [Header("References")]
    public GameObject enemyPrefab;
    public Camera targetCamera;

    [Header("Spawn Count")]
    [Min(1)] public int enemyCount = 2;

    [Header("Enemy Plane")]
    public float fixedZ = 60f;

    [Header("Drop Movement")]
    [Min(0.1f)] public float descendSpeed = 25f;
    public float spawnAboveViewportY = 1.15f;

    [Header("Idle Area (Viewport)")]
    [Range(0f, 1f)] public float minIdleX = 0.15f;
    [Range(0f, 1f)] public float maxIdleX = 0.85f;
    [Range(0f, 1f)] public float minIdleY = 0.55f;
    [Range(0f, 1f)] public float maxIdleY = 0.90f;

    [Header("Spacing")]
    [Min(0f)] public float minDistanceBetweenEnemies = 2.5f;
    public int maxPositionTries = 30;

    private readonly List<EnemyHealth> aliveEnemies = new();

    private void Start()
    {
        if (targetCamera == null)
            targetCamera = Camera.main;

        if (enemyPrefab == null || targetCamera == null)
        {
            Debug.LogWarning("EnemyDropPairController is missing enemyPrefab or targetCamera.");
            Destroy(gameObject);
            return;
        }

        SpawnEnemies();
    }

    private void SpawnEnemies()
    {
        List<Vector2> idleViewportPoints = GenerateIdleViewportPoints(enemyCount);

        for (int i = 0; i < idleViewportPoints.Count; i++)
        {
            Vector2 viewportPoint = idleViewportPoints[i];

            Vector3 idleWorldPos = ViewportToWorld(viewportPoint.x, viewportPoint.y);
            Vector3 spawnWorldPos = ViewportToWorld(viewportPoint.x, spawnAboveViewportY);

            GameObject enemyObj = Instantiate(enemyPrefab, spawnWorldPos, Quaternion.identity);

            // Disable old movement script if this prefab already has it
            EnemyFollower oldFollower = enemyObj.GetComponent<EnemyFollower>();
            if (oldFollower != null)
                oldFollower.enabled = false;

            EnemyDropMover mover = enemyObj.GetComponent<EnemyDropMover>();
            if (mover == null)
                mover = enemyObj.AddComponent<EnemyDropMover>();

            mover.Initialize(idleWorldPos, descendSpeed, fixedZ);

            EnemyHealth health = enemyObj.GetComponent<EnemyHealth>();
            if (health != null)
            {
                health.SetDeathCallback(NotifyEnemyDestroyed);
                aliveEnemies.Add(health);
            }
            else
            {
                Debug.LogWarning("Spawned enemy is missing EnemyHealth.");
            }
        }
    }

    private List<Vector2> GenerateIdleViewportPoints(int count)
    {
        List<Vector2> points = new();

        for (int i = 0; i < count; i++)
        {
            bool found = false;

            for (int tryIndex = 0; tryIndex < maxPositionTries; tryIndex++)
            {
                Vector2 candidate = new Vector2(
                    Random.Range(minIdleX, maxIdleX),
                    Random.Range(minIdleY, maxIdleY)
                );

                Vector3 candidateWorld = ViewportToWorld(candidate.x, candidate.y);

                bool tooClose = false;
                for (int j = 0; j < points.Count; j++)
                {
                    Vector3 existingWorld = ViewportToWorld(points[j].x, points[j].y);

                    if (Vector3.Distance(candidateWorld, existingWorld) < minDistanceBetweenEnemies)
                    {
                        tooClose = true;
                        break;
                    }
                }

                if (!tooClose)
                {
                    points.Add(candidate);
                    found = true;
                    break;
                }
            }

            if (!found)
            {
                points.Add(new Vector2(
                    Random.Range(minIdleX, maxIdleX),
                    Random.Range(minIdleY, maxIdleY)
                ));
            }
        }

        return points;
    }

    private Vector3 ViewportToWorld(float viewportX, float viewportY)
    {
        float distanceFromCamera = Mathf.Abs(fixedZ - targetCamera.transform.position.z);

        Vector3 worldPos = targetCamera.ViewportToWorldPoint(
            new Vector3(viewportX, viewportY, distanceFromCamera)
        );

        worldPos.z = fixedZ;
        return worldPos;
    }

    public void NotifyEnemyDestroyed(EnemyHealth deadEnemy)
    {
        aliveEnemies.Remove(deadEnemy);

        if (aliveEnemies.Count == 0)
        {
            Destroy(gameObject);
        }
    }
}