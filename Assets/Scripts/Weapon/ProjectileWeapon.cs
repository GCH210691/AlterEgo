using UnityEngine;

public class ProjectileWeapon : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Camera mainCamera;
    [SerializeField] private RectTransform crosshairUI;
    [SerializeField] private Canvas canvas;
    [SerializeField] private Transform firePoint;
    [SerializeField] private GameObject projectilePrefab;

    [Header("Weapon Stats")]
    [SerializeField] private float fireCooldown = 0.2f;
    [SerializeField] private float maxAimDistance = 200f;
    [SerializeField] private float targetEnemyZ = 60f;

    [Header("Fan Shot")]
    [Tooltip("Per-extra-bullet spread angle in degrees. Total cone = fanDegreesPerExtra * BulletCountBonus.")]
    [SerializeField] private float fanDegreesPerExtra = 6f;

    private float nextFireTime = 0f;

    // Run-time buff accumulators (applied to each spawned bullet's damage).
    private int   flatAtkBonus    = 0;
    private float percentAtkBonus = 0f;

    // Cached lookup of owning loadout (for BulletCountBonus reads at fire time).
    private ShipLoadout cachedLoadout;
    private ShipLoadout Loadout => cachedLoadout != null
        ? cachedLoadout
        : (cachedLoadout = GetComponentInParent<ShipLoadout>());

    public bool TryFire()
    {
        if (Time.time < nextFireTime)
            return false;

        if (mainCamera == null || crosshairUI == null || firePoint == null || projectilePrefab == null)
        {
            Debug.LogWarning("Missing references in ProjectileWeapon.");
            return false;
        }

        Vector3 targetPoint = GetWorldAimPoint();
        Vector3 shootDirection = (targetPoint - firePoint.position).normalized;

        // Fan: 1 base bullet + N extras spread symmetrically around Vector3.up.
        int extraBullets = Loadout != null ? Mathf.Max(0, Loadout.BulletCountBonus) : 0;
        int totalShots   = 1 + extraBullets;

        for (int i = 0; i < totalShots; i++)
        {
            Vector3 dir = totalShots == 1
                ? shootDirection
                : ComputeFanDirection(shootDirection, i, totalShots, fanDegreesPerExtra);

            SpawnProjectile(dir);
        }

        nextFireTime = Time.time + fireCooldown;
        return true;
    }

    private void SpawnProjectile(Vector3 shootDirection)
    {
        GameObject projectileObject = Instantiate(projectilePrefab, firePoint.position, Quaternion.identity);

        PlayerProjectileMover projectile = projectileObject.GetComponent<PlayerProjectileMover>();
        if (projectile != null)
        {
            projectile.Initialize(shootDirection);
        }
        else
        {
            Debug.LogWarning("Projectile prefab is missing PlayerProjectileMover.");
        }

        // Apply atk buffs to spawned bullet's damage.
        if (flatAtkBonus != 0 || percentAtkBonus != 0f)
        {
            BulletDamage bd = projectileObject.GetComponent<BulletDamage>();
            if (bd != null)
            {
                int baseDmg = bd.GetDamage();
                int boosted = Mathf.RoundToInt(baseDmg * (1f + percentAtkBonus)) + flatAtkBonus;
                bd.SetDamage(boosted);
            }
        }
    }

    /// <summary>
    /// Spread N shots symmetrically around the center direction, fanning around world up.
    /// Total cone = (N-1) * degreesPerStep, evenly distributed. Index 0..N-1.
    /// </summary>
    private static Vector3 ComputeFanDirection(Vector3 center, int index, int total, float degreesPerStep)
    {
        if (total <= 1) return center;
        float halfSpan = (total - 1) * 0.5f * degreesPerStep;
        float angle    = -halfSpan + index * degreesPerStep;
        return Quaternion.AngleAxis(angle, Vector3.up) * center;
    }

    /// <summary>Run-pick buff: adds flat damage to every future bullet.</summary>
    public void AddFlatAtk(int amount) => flatAtkBonus = Mathf.Max(0, flatAtkBonus + amount);

    /// <summary>Run-pick buff: adds percent damage (0.05 = +5%) to every future bullet.</summary>
    public void AddPercentAtk(float fraction) => percentAtkBonus += Mathf.Max(0f, fraction);

    /// <summary>
    /// Snapshot/restore hook for skill-tree behaviors (Ship 2 Slot 2 damage buff).
    /// Accepts negative values; callers are responsible for restoring the prior
    /// number on expiry.
    /// </summary>
    public float GetPercentAtkBonus() => percentAtkBonus;
    public void  SetPercentAtkBonus(float value) => percentAtkBonus = value;

    /// <summary>Run-pick buff: percent fire-rate increase. fraction=0.10 = fire 10% faster.</summary>
    public void AddPercentFireRate(float fraction)
    {
        fraction = Mathf.Max(0f, fraction);
        fireCooldown = Mathf.Max(0.01f, fireCooldown / (1f + fraction));
    }

    public float GetFireCooldown()
    {
        return fireCooldown;
    }

    public void SetFireCooldown(float value)
    {
        fireCooldown = Mathf.Max(0.01f, value);
    }

    private Vector3 GetWorldAimPoint()
    {
        Vector2 screenPoint = GetCrosshairScreenPosition();
        Ray ray = mainCamera.ScreenPointToRay(screenPoint);

        if (Mathf.Abs(ray.direction.z) < 0.0001f)
        {
            return ray.GetPoint(maxAimDistance);
        }

        float distanceToPlane = (targetEnemyZ - ray.origin.z) / ray.direction.z;

        if (distanceToPlane > 0f)
        {
            return ray.GetPoint(distanceToPlane);
        }

        return ray.GetPoint(maxAimDistance);
    }

    private Vector2 GetCrosshairScreenPosition()
    {
        Camera uiCamera = null;

        if (canvas != null &&
            (canvas.renderMode == RenderMode.ScreenSpaceCamera || canvas.renderMode == RenderMode.WorldSpace))
        {
            uiCamera = canvas.worldCamera;
        }

        return RectTransformUtility.WorldToScreenPoint(uiCamera, crosshairUI.position);
    }
}