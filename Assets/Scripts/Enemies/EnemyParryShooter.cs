using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EnemyParryShooter : MonoBehaviour
{
    [Header("Optional Fire Point")]
    [SerializeField] private Transform firePoint;

    [Header("Flash Telegraph")]
    [SerializeField] private Color flashColor = Color.red;
    [SerializeField] private int flashPulseCount = 1;

    private Transform playerTarget;
    private GameObject projectilePrefab;

    private float firstShotDelay;
    private float shotCooldown;
    private float telegraphDuration;
    private float projectileSpeed;
    private float projectileLifetime;

    private EnemyAttackInfo attackInfo;

    private readonly List<Renderer> cachedRenderers = new();
    private readonly List<Material> cachedMaterials = new();
    private readonly List<string> cachedColorProperties = new();
    private readonly List<Color> cachedBaseColors = new();

    private bool initialized;

    public void Initialize(
        Transform target,
        GameObject projectile,
        float delayBeforeFirstShot,
        float cooldown,
        float flashDuration,
        float bulletSpeed,
        float bulletLifetime,
        EnemyAttackInfo info)
    {
        playerTarget = target;
        projectilePrefab = projectile;
        firstShotDelay = delayBeforeFirstShot;
        shotCooldown = cooldown;
        telegraphDuration = flashDuration;
        projectileSpeed = bulletSpeed;
        projectileLifetime = bulletLifetime;
        attackInfo = info;

        if (firePoint == null)
            firePoint = transform;

        CacheFlashMaterials();

        initialized = true;
        StartCoroutine(ShootingRoutine());
    }

    private IEnumerator ShootingRoutine()
    {
        if (!initialized)
            yield break;

        if (firstShotDelay > 0f)
            yield return new WaitForSeconds(firstShotDelay);

        while (true)
        {
            yield return FlashRoutine();
            FireProjectile();
            yield return new WaitForSeconds(shotCooldown);
        }
    }

    private void FireProjectile()
    {
        if (projectilePrefab == null || playerTarget == null || firePoint == null)
            return;

        Vector3 targetPos = PlayerTargetProvider.ResolvePosition(playerTarget);
        Vector3 direction = (targetPos - firePoint.position).normalized;

        GameObject projectileObj = Instantiate(projectilePrefab, firePoint.position, Quaternion.identity);

        EnemyProjectile projectile = projectileObj.GetComponent<EnemyProjectile>();
        if (projectile == null)
        {
            projectile = projectileObj.AddComponent<EnemyProjectile>();
        }

        projectile.Initialize(
            direction,
            projectileSpeed,
            projectileLifetime,
            attackInfo,
            transform.root
        );
    }

    private void CacheFlashMaterials()
    {
        cachedRenderers.Clear();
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

                cachedRenderers.Add(renderers[i]);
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