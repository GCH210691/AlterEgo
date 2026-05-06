using TMPro;
using UnityEngine;

/// <summary>
/// Fires tracking bullets for Ship 2 (Phantom).
///
/// Normal fire (TryFire): bullet launches straight toward the crosshair, then curves
/// toward the closest enemy inside the detection circle at a gentle turn rate.
///
/// Heavy shot (TryFireHeavyShot): fires a single large tracking bullet that explodes
/// on impact, dealing area damage at triple the normal bullet's damage.
/// </summary>
public class TrackingProjectileWeapon : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Camera        mainCamera;
    [SerializeField] private RectTransform crosshairUI;
    [SerializeField] private Canvas        canvas;
    [SerializeField] private Transform     firePoint;
    [SerializeField] private GameObject    trackingBulletPrefab;

    [Header("Normal Bullet Stats")]
    [SerializeField] private float fireCooldown          = 0.55f;
    [SerializeField] private int   damage                = 1;
    [SerializeField] private float bulletSpeed           = 220f;
    [SerializeField] private float bulletTurnSpeedDegrees = 90f;
    [SerializeField] private float bulletLifetime        = 3.5f;

    [Header("Detection Circle")]
    [Tooltip("Radius in physical screen pixels. Matches the visual ring around the crosshair.")]
    [SerializeField] private float detectionScreenRadius = 200f;

    [Header("Fan Shot")]
    [Tooltip("Per-extra-bullet spread angle in degrees. Applies to normal shots only (heavy shot stays single).")]
    [SerializeField] private float fanDegreesPerExtra = 6f;

    // Cached lookup of owning loadout (for BulletCountBonus reads at fire time).
    private ShipLoadout cachedLoadout;
    private ShipLoadout Loadout => cachedLoadout != null
        ? cachedLoadout
        : (cachedLoadout = GetComponentInParent<ShipLoadout>());

    [Header("Heavy Shot (Skill 2)")]
    [SerializeField] private GameObject heavyBulletPrefab;
    [SerializeField] private float      heavyShotCooldown          = 8f;
    [SerializeField] private int        heavyShotDamage            = 3;   // triple normal
    [SerializeField] private float      heavyShotBlastRadius       = 12f; // world-space explosion radius
    [SerializeField] private float      heavyShotSpeed             = 180f; // heavier = slower
    [SerializeField] private float      heavyShotTurnSpeedDegrees  = 70f;  // less agile than normal

    private float    nextFireTime     = 0f;
    private float    nextHeavyShotTime = 0f;
    private TMP_Text heavyShotCooldownDisplay; // set at runtime by Bootstrap

    // ─── Heavy-shot funnel mode (Ship 2 Slot 3) ─────────────────────────
    // 0 / 1 = single bullet (default). >1 fires that many heavy bullets in a
    // symmetric horizontal funnel. funnelDegreesPerStep controls the spread.
    private int   heavyFunnelCount        = 1;
    private float heavyFunnelDegreesStep  = 6f;

    // ---------------------------------------------------------------
    private void Start()
    {
        if (mainCamera == null)
            mainCamera = Camera.main;
    }

    private void Update()
    {
        // Keep Skill 2 label updated with heavy shot cooldown
        if (heavyShotCooldownDisplay != null)
        {
            float remaining = nextHeavyShotTime - Time.time;
            heavyShotCooldownDisplay.text = remaining <= 0f
                ? "HEAVY"
                : Mathf.CeilToInt(remaining).ToString();
        }
    }

    // ---------------------------------------------------------------
    /// <summary>Normal continuous fire — called by HoldFireButton.</summary>
    public bool TryFire()
    {
        if (Time.time < nextFireTime)
            return false;

        if (mainCamera == null || crosshairUI == null || firePoint == null || trackingBulletPrefab == null)
        {
            Debug.LogWarning("TrackingProjectileWeapon: missing reference(s). Check inspector.");
            return false;
        }

        Vector3 baseDir   = GetCrosshairWorldDirection();
        int extraBullets  = Loadout != null ? Mathf.Max(0, Loadout.BulletCountBonus) : 0;
        int totalShots    = 1 + extraBullets;

        for (int i = 0; i < totalShots; i++)
        {
            Vector3 dir = totalShots == 1
                ? baseDir
                : ComputeFanDirection(baseDir, i, totalShots, fanDegreesPerExtra);

            GameObject     bulletObj = Instantiate(trackingBulletPrefab, firePoint.position, Quaternion.identity);
            TrackingBullet bullet    = bulletObj.GetComponent<TrackingBullet>();

            if (bullet == null)
            {
                Debug.LogWarning("TrackingProjectileWeapon: prefab is missing TrackingBullet component.");
                Destroy(bulletObj);
                continue;
            }

            bullet.Initialize(
                dir,
                bulletSpeed, bulletTurnSpeedDegrees, bulletLifetime, damage,
                mainCamera, crosshairUI, canvas, detectionScreenRadius);
        }

        nextFireTime = Time.time + fireCooldown;
        return true;
    }

    /// <summary>Spread N shots symmetrically around the center direction, fanning around world up.</summary>
    private static Vector3 ComputeFanDirection(Vector3 center, int index, int total, float degreesPerStep)
    {
        if (total <= 1) return center;
        float halfSpan = (total - 1) * 0.5f * degreesPerStep;
        float angle    = -halfSpan + index * degreesPerStep;
        return Quaternion.AngleAxis(angle, Vector3.up) * center;
    }

    // ---------------------------------------------------------------
    /// <summary>
    /// Heavy Shot skill — fires one large tracking bullet that explodes on impact.
    /// Called by Skill 2 button when Ship 2 is active.
    /// </summary>
    public bool TryFireHeavyShot()
    {
        if (Time.time < nextHeavyShotTime)
            return false;

        if (mainCamera == null || crosshairUI == null || firePoint == null || heavyBulletPrefab == null)
        {
            Debug.LogWarning("TrackingProjectileWeapon: Heavy shot missing reference(s). Check inspector.");
            return false;
        }

        Vector3 baseDir = GetCrosshairWorldDirection();
        int     count   = Mathf.Max(1, heavyFunnelCount);
        bool    spawned = false;

        for (int i = 0; i < count; i++)
        {
            Vector3 dir = count == 1
                ? baseDir
                : ComputeFanDirection(baseDir, i, count, heavyFunnelDegreesStep);

            GameObject          bulletObj = Instantiate(heavyBulletPrefab, firePoint.position, Quaternion.identity);
            HeavyTrackingBullet bullet    = bulletObj.GetComponent<HeavyTrackingBullet>();

            if (bullet == null)
            {
                Debug.LogWarning("TrackingProjectileWeapon: heavyBulletPrefab is missing HeavyTrackingBullet component.");
                Destroy(bulletObj);
                continue;
            }

            bullet.Initialize(
                dir,
                heavyShotSpeed, heavyShotTurnSpeedDegrees, bulletLifetime,
                heavyShotDamage, heavyShotBlastRadius,
                mainCamera, crosshairUI, canvas, detectionScreenRadius);
            spawned = true;
        }

        if (!spawned) return false;

        nextHeavyShotTime = Time.time + heavyShotCooldown;
        return true;
    }

    // ─── Skill-tree hooks ───────────────────────────────────────────────
    /// <summary>Multiply current heavy-shot blast radius. Slot 1 uses 2x.</summary>
    public void MultiplyBlastRadius(float factor)
    {
        if (factor <= 0f) return;
        heavyShotBlastRadius = Mathf.Max(0.1f, heavyShotBlastRadius * factor);
    }

    /// <summary>
    /// Switch the heavy shot to funnel mode. <paramref name="count"/> ≤ 1
    /// reverts to single-bullet behaviour. Cooldown is unchanged.
    /// </summary>
    public void SetHeavyFunnelMode(int count, float degreesPerStep)
    {
        heavyFunnelCount       = Mathf.Max(1, count);
        heavyFunnelDegreesStep = Mathf.Max(0f, degreesPerStep);
    }

    /// <summary>Per-bullet damage of the normal homing bullet (read by Slot 2 buff).</summary>
    public int GetDamage()           => damage;
    public void SetDamage(int value) => damage = Mathf.Max(1, value);

    /// <summary>Heavy-shot damage, exposed for Slot 2 buff snapshot/restore.</summary>
    public int GetHeavyShotDamage()           => heavyShotDamage;
    public void SetHeavyShotDamage(int value) => heavyShotDamage = Mathf.Max(1, value);

    // ---------------------------------------------------------------
    /// <summary>Called by Bootstrap at runtime to wire the Skill 2 label as cooldown display.</summary>
    public void SetHeavyShotCooldownDisplay(TMP_Text label)
    {
        heavyShotCooldownDisplay = label;
    }

    // ---------------------------------------------------------------
    private Ray GetCrosshairRay()
    {
        Vector2 screenPos = GetCrosshairScreenPosition();
        return mainCamera.ScreenPointToRay(new Vector3(screenPos.x, screenPos.y, 0f));
    }

    private Vector3 GetCrosshairWorldDirection() => GetCrosshairRay().direction.normalized;

    private Vector2 GetCrosshairScreenPosition()
    {
        Camera uiCamera = null;
        if (canvas != null &&
            (canvas.renderMode == RenderMode.ScreenSpaceCamera ||
             canvas.renderMode == RenderMode.WorldSpace))
        {
            uiCamera = canvas.worldCamera;
        }
        return RectTransformUtility.WorldToScreenPoint(uiCamera, crosshairUI.position);
    }

    // ---------------------------------------------------------------
    public float GetFireCooldown()            => fireCooldown;
    public void  SetFireCooldown(float value) => fireCooldown = Mathf.Max(0.05f, value);

    /// <summary>Run-pick buff: flat atk added to both normal and heavy shots.</summary>
    public void AddFlatAtk(int amount)
    {
        if (amount == 0) return;
        damage          = Mathf.Max(1, damage + amount);
        heavyShotDamage = Mathf.Max(1, heavyShotDamage + amount);
    }

    /// <summary>Run-pick buff: percent atk on both normal and heavy shots. fraction=0.05 = +5%.</summary>
    public void AddPercentAtk(float fraction)
    {
        if (fraction <= 0f) return;
        damage          = Mathf.Max(1, Mathf.RoundToInt(damage          * (1f + fraction)));
        heavyShotDamage = Mathf.Max(1, Mathf.RoundToInt(heavyShotDamage * (1f + fraction)));
    }

    /// <summary>Run-pick buff: percent fire-rate increase. fraction=0.10 = fire 10% faster.</summary>
    public void AddPercentFireRate(float fraction)
    {
        fraction = Mathf.Max(0f, fraction);
        fireCooldown = Mathf.Max(0.05f, fireCooldown / (1f + fraction));
    }
}
