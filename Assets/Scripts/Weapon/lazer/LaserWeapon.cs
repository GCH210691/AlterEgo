using UnityEngine;
using TMPro;

public class LaserWeapon : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Camera mainCamera;
    [SerializeField] private RectTransform crosshairUI;
    [SerializeField] private Canvas canvas;
    [SerializeField] private Transform firePoint;
    [SerializeField] private GameObject laserBeamVisualPrefab;

    [Header("Laser Settings")]
    [SerializeField] private float fireCooldown = 0.2f;
    [SerializeField] private float maxAimDistance = 200f;
    [SerializeField] private float targetEnemyZ = 60f;
    [SerializeField] private int damage = 2;

    [Header("Ammo Settings")]
    [SerializeField] private int maxAmmo = 30;
    [SerializeField] private float ammoRefillPerSecond = 3f;

    [Header("Raycast Layers")]
    [SerializeField] private LayerMask hitLayers;

    [Header("Beam Thickness")]
    [Tooltip("Base SphereCast radius for damage detection. 0 = pinpoint Raycast (current behavior). Multiplied by (1 + ShipLoadout.LaserRadiusBonus) at fire time.")]
    [SerializeField] private float baseHitRadius = 0f;

    // Cached lookup of owning loadout (for LaserRadiusBonus reads at fire time).
    private ShipLoadout cachedLoadout;
    private ShipLoadout Loadout => cachedLoadout != null
        ? cachedLoadout
        : (cachedLoadout = GetComponentInParent<ShipLoadout>());

    [Header("UI")]
    [SerializeField] private TMP_Text ammoText;

    private float nextFireTime = 0f;
    private float currentAmmo;

    /// <summary>
    /// Raised every time the laser deals damage to a <see cref="DamageableTarget"/>.
    /// Subscribers (e.g. <see cref="LaserKillAmmoRefillBehavior"/>) can listen to
    /// the target's <see cref="DamageableTarget.Died"/> event to react on kills.
    /// </summary>
    public event System.Action<DamageableTarget> OnEnemyDamaged;

    private void Start()
    {
        currentAmmo = maxAmmo;
        UpdateAmmoUI();
    }

    private void Update()
    {
        RefillAmmo();
    }

    public bool TryFire()
    {
        if (Time.time < nextFireTime)
            return false;

        if (currentAmmo < 1f)
            return false;

        if (mainCamera == null || crosshairUI == null || firePoint == null)
        {
            Debug.LogWarning("Missing references in LaserWeapon.");
            return false;
        }

        Vector2 screenPoint = GetCrosshairScreenPosition();
        Ray ray = mainCamera.ScreenPointToRay(screenPoint);

        // Apply LaserRadiusBonus from the owning ShipLoadout.
        float radiusBonus    = Loadout != null ? Mathf.Max(0f, Loadout.LaserRadiusBonus) : 0f;
        float effectiveRadius = baseHitRadius * (1f + radiusBonus);
        float widthMultiplier = 1f + radiusBonus;

        Vector3 hitPoint;
        bool didHit = effectiveRadius > 0.001f
            ? Physics.SphereCast(ray, effectiveRadius, out RaycastHit hit, maxAimDistance, hitLayers)
            : Physics.Raycast(ray, out hit, maxAimDistance, hitLayers);

        if (didHit)
        {
            hitPoint = hit.point;

            DamageableTarget target = hit.collider.GetComponentInParent<DamageableTarget>();
            if (target != null)
            {
                target.TakeDamage(damage);
                OnEnemyDamaged?.Invoke(target);
            }
        }
        else
        {
            hitPoint = GetFallbackAimPoint();
        }

        if (laserBeamVisualPrefab != null)
        {
            GameObject beamObject = Instantiate(laserBeamVisualPrefab);
            LaserBeamVisual beam = beamObject.GetComponent<LaserBeamVisual>();

            if (beam != null)
            {
                beam.ShowBeam(firePoint.position, hitPoint, widthMultiplier);
            }
        }

        currentAmmo -= 1f;
        if (currentAmmo < 0f)
            currentAmmo = 0f;

        UpdateAmmoUI();
        nextFireTime = Time.time + fireCooldown;

        return true;
    }

    private void RefillAmmo()
    {
        if (currentAmmo < maxAmmo)
        {
            currentAmmo += ammoRefillPerSecond * Time.deltaTime;

            if (currentAmmo > maxAmmo)
                currentAmmo = maxAmmo;

            UpdateAmmoUI();
        }
    }

    private Vector3 GetFallbackAimPoint()
    {
        Vector2 screenPoint = GetCrosshairScreenPosition();
        Ray ray = mainCamera.ScreenPointToRay(screenPoint);

        if (Mathf.Abs(ray.direction.z) < 0.0001f)
            return ray.GetPoint(maxAimDistance);

        float distanceToPlane = (targetEnemyZ - ray.origin.z) / ray.direction.z;

        if (distanceToPlane > 0f)
            return ray.GetPoint(distanceToPlane);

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

    private void UpdateAmmoUI()
    {
        if (ammoText != null)
        {
            ammoText.text = Mathf.FloorToInt(currentAmmo).ToString();
        }
    }

    public float GetAmmo()
    {
        return currentAmmo;
    }

    public float GetFireCooldown()
    {
        return fireCooldown;
    }

    public void SetFireCooldown(float value)
    {
        fireCooldown = Mathf.Max(0.01f, value);
    }

    public int GetDamage()
    {
        return damage;
    }

    public void SetDamage(int value)
    {
        damage = Mathf.Max(1, value);
    }

    /// <summary>Run-pick buff: adds flat damage to laser shots.</summary>
    public void AddFlatAtk(int amount) => damage = Mathf.Max(1, damage + amount);

    /// <summary>Run-pick buff: percent damage. fraction=0.05 = +5%.</summary>
    public void AddPercentAtk(float fraction)
    {
        if (fraction <= 0f) return;
        damage = Mathf.Max(1, Mathf.RoundToInt(damage * (1f + fraction)));
    }

    /// <summary>Run-pick buff: percent fire-rate increase. fraction=0.10 = fire 10% faster.</summary>
    public void AddPercentFireRate(float fraction)
    {
        fraction = Mathf.Max(0f, fraction);
        fireCooldown = Mathf.Max(0.01f, fireCooldown / (1f + fraction));
    }

    public int GetMaxAmmo()
    {
        return maxAmmo;
    }

    public void AddMaxAmmo(int amount, bool alsoFillCurrentAmmo)
    {
        if (amount <= 0)
            return;

        maxAmmo += amount;

        if (alsoFillCurrentAmmo)
            currentAmmo += amount;

        if (currentAmmo > maxAmmo)
            currentAmmo = maxAmmo;

        UpdateAmmoUI();
    }

    public float GetAmmoRefillPerSecond()
    {
        return ammoRefillPerSecond;
    }

    public void SetAmmoRefillPerSecond(float value)
    {
        ammoRefillPerSecond = Mathf.Max(0f, value);
    }

    public void AddAmmo(float amount)
    {
        if (amount <= 0f)
            return;

        currentAmmo += amount;

        if (currentAmmo > maxAmmo)
            currentAmmo = maxAmmo;

        UpdateAmmoUI();
    }
}