using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EnemyTrackingMissileShooter : MonoBehaviour
{
    [Header("Optional Fire Point")]
    [SerializeField] private Transform firePoint;

    [Header("Launch Direction")]
    [SerializeField] private bool useFirePointForwardAsLaunchDirection = false;

    [Header("Flash Telegraph")]
    [SerializeField] private Color flashColor = Color.red;

    private Transform playerTarget;
    private GameObject missilePrefab;

    private float firstBurstDelay;
    private float burstCooldown;
    private int missilesPerBurst;
    private float intervalBetweenMissiles;
    private float telegraphDuration;

    private float missileSpeed;
    private float missileTurnSpeedDegrees;
    private float missileLifetime;

    private EnemyAttackInfo attackInfo;

    private readonly List<Material> cachedMaterials = new();
    private readonly List<string> cachedColorProperties = new();
    private readonly List<Color> cachedBaseColors = new();

    private bool initialized;

    public void Initialize(
        Transform target,
        GameObject missilePrefabToUse,
        float delayBeforeFirstBurst,
        float cooldownBetweenBursts,
        int missilesInBurst,
        float delayBetweenMissiles,
        float flashDuration,
        float trackingMissileSpeed,
        float trackingTurnSpeedDegrees,
        float trackingLifetime,
        EnemyAttackInfo info)
    {
        playerTarget = target;
        missilePrefab = missilePrefabToUse;

        firstBurstDelay = delayBeforeFirstBurst;
        burstCooldown = cooldownBetweenBursts;
        missilesPerBurst = Mathf.Max(1, missilesInBurst);
        intervalBetweenMissiles = Mathf.Max(0f, delayBetweenMissiles);
        telegraphDuration = Mathf.Max(0f, flashDuration);

        missileSpeed = trackingMissileSpeed;
        missileTurnSpeedDegrees = trackingTurnSpeedDegrees;
        missileLifetime = trackingLifetime;

        attackInfo = new EnemyAttackInfo
        {
            attackName = info != null ? info.attackName : "Tracking Missile",
            damage = info != null ? info.damage : 1,
            isParryable = info != null && info.isParryable,
            ignoreDashInvulnerability = info != null && info.ignoreDashInvulnerability
        };

        if (firePoint == null)
            firePoint = transform;

        CacheFlashMaterials();

        initialized = true;
        StartCoroutine(BurstRoutine());
    }

    private IEnumerator BurstRoutine()
    {
        if (!initialized)
            yield break;

        if (firstBurstDelay > 0f)
            yield return new WaitForSeconds(firstBurstDelay);

        while (true)
        {
            yield return FlashRoutine();

            for (int i = 0; i < missilesPerBurst; i++)
            {
                FireMissile();

                if (i < missilesPerBurst - 1 && intervalBetweenMissiles > 0f)
                    yield return new WaitForSeconds(intervalBetweenMissiles);
            }

            if (burstCooldown > 0f)
                yield return new WaitForSeconds(burstCooldown);
            else
                yield return null;
        }
    }

    private void FireMissile()
    {
        if (missilePrefab == null || firePoint == null || playerTarget == null)
            return;

        GameObject missileObject = Instantiate(missilePrefab, firePoint.position, Quaternion.identity);

        EnemyTrackingMissile missile = missileObject.GetComponent<EnemyTrackingMissile>();
        if (missile == null)
            missile = missileObject.AddComponent<EnemyTrackingMissile>();

        Vector3 initialDirection = GetInitialLaunchDirection();

        missile.Initialize(
            playerTarget,
            initialDirection,
            missileSpeed,
            missileTurnSpeedDegrees,
            missileLifetime,
            attackInfo,
            transform.root
        );
    }

    private Vector3 GetInitialLaunchDirection()
    {
        if (useFirePointForwardAsLaunchDirection && firePoint != null)
        {
            Vector3 dir = firePoint.forward;
            if (dir.sqrMagnitude > 0.0001f)
                return dir.normalized;
        }

        if (playerTarget != null && firePoint != null)
        {
            Vector3 dir = (playerTarget.position - firePoint.position).normalized;
            if (dir.sqrMagnitude > 0.0001f)
                return dir;
        }

        return Vector3.forward;
    }

    private void CacheFlashMaterials()
    {
        cachedMaterials.Clear();
        cachedColorProperties.Clear();
        cachedBaseColors.Clear();

        Renderer[] renderers = GetComponentsInChildren<Renderer>(true);

        for (int i = 0; i < renderers.Length; i++)
        {
            Material[] mats = renderers[i].materials;

            for (int j = 0; j < mats.Length; j++)
            {
                Material mat = mats[j];
                if (mat == null)
                    continue;

                string colorProp = null;

                if (mat.HasProperty("_BaseColor"))
                    colorProp = "_BaseColor";
                else if (mat.HasProperty("_Color"))
                    colorProp = "_Color";

                if (string.IsNullOrEmpty(colorProp))
                    continue;

                cachedMaterials.Add(mat);
                cachedColorProperties.Add(colorProp);
                cachedBaseColors.Add(mat.GetColor(colorProp));
            }
        }
    }

    private IEnumerator FlashRoutine()
    {
        if (cachedMaterials.Count == 0 || telegraphDuration <= 0f)
            yield break;

        SetFlashColor(flashColor);
        yield return new WaitForSeconds(telegraphDuration);
        RestoreBaseColors();
    }

    private void SetFlashColor(Color color)
    {
        for (int i = 0; i < cachedMaterials.Count; i++)
        {
            if (cachedMaterials[i] != null)
                cachedMaterials[i].SetColor(cachedColorProperties[i], color);
        }
    }

    private void RestoreBaseColors()
    {
        for (int i = 0; i < cachedMaterials.Count; i++)
        {
            if (cachedMaterials[i] != null)
                cachedMaterials[i].SetColor(cachedColorProperties[i], cachedBaseColors[i]);
        }
    }

    private void OnDestroy()
    {
        RestoreBaseColors();
    }
}