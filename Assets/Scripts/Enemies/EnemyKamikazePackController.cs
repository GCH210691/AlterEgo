using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EnemyKamikazePackController : MonoBehaviour
{
    private enum SpawnSide
    {
        Left,
        Right,
        Top
    }

    [Header("References")]
    public Camera mainCamera;
    public Transform playerTarget;
    public GameObject enemyPrefab;

    [Header("Pack")]
    public int packSize = 4;
    public float formationSpacingX = 3f;
    public float formationSpacingY = 2.5f;

    [Header("Plane")]
    public float fixedZ = 60f;

    [Header("Spawn")]
    public float spawnOffset = 25f;
    [Range(0f, 0.45f)] public float visibleMarginX = 0.15f;
    [Range(0f, 0.45f)] public float visibleMarginY = 0.18f;

    [Header("Timing")]
    public float entryDuration = 1.8f;
    public float idleBeforeLaunch = 10f;
    public float delayBetweenLaunches = 0.5f;

    [Header("Dive / Explosion")]
    public float diveDuration = 0.8f;
    public float explosionScaleMultiplier = 3f;
    public float explosionDuration = 0.25f;

    [Header("Attack Classification")]
    public string attackName = "Kamikaze Explosion";
    public int contactDamage = 1;
    public bool isParryable = false;
    public bool ignoreDashInvulnerability = false;

    private readonly List<EnemyKamikazeUnit> aliveUnits = new();

    private void Start()
    {
        if (mainCamera == null)
            mainCamera = Camera.main;

        if (playerTarget == null)
        {
            GameObject taggedPlayer = GameObject.FindGameObjectWithTag("Player");

            if (taggedPlayer != null)
            {
                playerTarget = taggedPlayer.transform;
            }
            else
            {
                GameObject namedPlayer = GameObject.Find("Player");
                if (namedPlayer != null)
                    playerTarget = namedPlayer.transform;
            }
        }

        if (mainCamera == null || enemyPrefab == null)
        {
            Debug.LogWarning("EnemyKamikazePackController is missing mainCamera or enemyPrefab.");
            Destroy(gameObject);
            return;
        }

        if (playerTarget == null)
        {
            Debug.LogError("EnemyKamikazePackController could not find Player. Set the Player tag or assign playerTarget manually.");
        }

        SpawnPack();
        StartCoroutine(LaunchRoutine());
    }

    private void SpawnPack()
    {
        SpawnSide spawnSide = (SpawnSide)Random.Range(0, 3);

        Vector3 spawnCenter = GetSpawnCenter(spawnSide);
        Vector3 idleCenter = GetIdleCenter();

        Vector3[] offsets = GetFormationOffsets();

        int count = Mathf.Min(packSize, offsets.Length);

        EnemyAttackInfo attackInfo = new EnemyAttackInfo
        {
            attackName = attackName,
            damage = contactDamage,
            isParryable = isParryable,
            ignoreDashInvulnerability = ignoreDashInvulnerability
        };

        for (int i = 0; i < count; i++)
        {
            Vector3 spawnPos = spawnCenter + offsets[i];
            Vector3 idlePos = idleCenter + offsets[i];

            spawnPos.z = fixedZ;
            idlePos.z = fixedZ;

            GameObject obj = Instantiate(enemyPrefab, spawnPos, enemyPrefab.transform.rotation);

            EnemyFollower oldFollower = obj.GetComponent<EnemyFollower>();
            if (oldFollower != null) oldFollower.enabled = false;

            EnemyDropMover oldDropMover = obj.GetComponent<EnemyDropMover>();
            if (oldDropMover != null) oldDropMover.enabled = false;

            EnemySideTrackerMover oldSideMover = obj.GetComponent<EnemySideTrackerMover>();
            if (oldSideMover != null) oldSideMover.enabled = false;

            EnemyKamikazeUnit unit = obj.GetComponent<EnemyKamikazeUnit>();
            if (unit == null)
                unit = obj.AddComponent<EnemyKamikazeUnit>();

            unit.Initialize(
                this,
                idlePos,
                entryDuration,
                diveDuration,
                explosionScaleMultiplier,
                explosionDuration,
                attackInfo
            );

            EnemyHealth health = obj.GetComponent<EnemyHealth>();
            if (health == null)
                health = obj.AddComponent<EnemyHealth>();

            EnemyKamikazeUnit capturedUnit = unit;
            health.SetDeathCallback(_ => NotifyUnitGone(capturedUnit));

            aliveUnits.Add(unit);
        }
    }

    private IEnumerator LaunchRoutine()
    {
        yield return new WaitForSeconds(entryDuration + idleBeforeLaunch);

        for (int i = 0; i < packSize; i++)
        {
            EnemyKamikazeUnit unit = GetNextAliveUnit();
            if (unit == null)
                yield break;

            Vector3 rememberedTarget = GetRememberedPlayerPosition();
            unit.LaunchTo(rememberedTarget);

            yield return new WaitForSeconds(delayBetweenLaunches);
        }
    }

    private EnemyKamikazeUnit GetNextAliveUnit()
    {
        for (int i = 0; i < aliveUnits.Count; i++)
        {
            if (aliveUnits[i] != null && !aliveUnits[i].HasLaunched)
                return aliveUnits[i];
        }

        return null;
    }

    private Vector3 GetRememberedPlayerPosition()
    {
        if (playerTarget == null)
        {
            Debug.LogError("playerTarget is NULL. Returning Vector3.zero.");
            return Vector3.zero;
        }

        return playerTarget.position;
    }

    public void NotifyUnitGone(EnemyKamikazeUnit unit)
    {
        if (unit == null)
            return;

        aliveUnits.Remove(unit);

        if (aliveUnits.Count == 0)
        {
            Destroy(gameObject);
        }
    }

    private Vector3[] GetFormationOffsets()
    {
        int cols = 2;
        int rows = Mathf.CeilToInt((float)packSize / cols);
        Vector3[] offsets = new Vector3[packSize];

        for (int i = 0; i < packSize; i++)
        {
            int row = i / cols;
            int col = i % cols;

            // Centre the last row if it has only one member
            int membersInRow = Mathf.Min(cols, packSize - row * cols);
            float rowShift = (cols - membersInRow) * formationSpacingX * 0.5f;

            float x = col * formationSpacingX - (cols - 1) * formationSpacingX * 0.5f + rowShift;
            float y = (rows - 1) * formationSpacingY * 0.5f - row * formationSpacingY;

            offsets[i] = new Vector3(x, y, 0f);
        }

        return offsets;
    }

    private Vector3 GetIdleCenter()
    {
        Vector3[] offsets = GetFormationOffsets();

        float maxOffsetX = 0f;
        float maxOffsetY = 0f;

        for (int i = 0; i < offsets.Length; i++)
        {
            maxOffsetX = Mathf.Max(maxOffsetX, Mathf.Abs(offsets[i].x));
            maxOffsetY = Mathf.Max(maxOffsetY, Mathf.Abs(offsets[i].y));
        }

        Vector3 leftPoint = ViewportToPlanePoint(visibleMarginX, 0.5f, fixedZ);
        Vector3 rightPoint = ViewportToPlanePoint(1f - visibleMarginX, 0.5f, fixedZ);
        Vector3 bottomPoint = ViewportToPlanePoint(0.5f, visibleMarginY, fixedZ);
        Vector3 topPoint = ViewportToPlanePoint(0.5f, 1f - visibleMarginY, fixedZ);

        float minX = leftPoint.x + maxOffsetX;
        float maxX = rightPoint.x - maxOffsetX;
        float minY = bottomPoint.y + maxOffsetY;
        float maxY = topPoint.y - maxOffsetY;

        float x = Random.Range(minX, maxX);
        float y = Random.Range(minY, maxY);

        return new Vector3(x, y, fixedZ);
    }

    private Vector3 GetSpawnCenter(SpawnSide side)
    {
        float randomY = Random.Range(visibleMarginY, 1f - visibleMarginY);
        float randomX = Random.Range(visibleMarginX, 1f - visibleMarginX);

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

    private Vector3 ViewportToPlanePoint(float viewportX, float viewportY, float worldZ)
    {
        float camToPlane = worldZ - mainCamera.transform.position.z;
        Vector3 point = mainCamera.ViewportToWorldPoint(new Vector3(viewportX, viewportY, camToPlane));
        point.z = worldZ;
        return point;
    }
}