using UnityEngine;

/// <summary>
/// Player-fired tracking bullet.
/// - Fires straight toward the crosshair direction on spawn.
/// - Each frame, looks for the closest enemy whose SCREEN position falls inside
///   a pixel-radius circle centred on the crosshair.
/// - If one is found, the bullet gradually rotates toward it at a fixed max turn rate.
///   A fast-moving or dodging enemy can cause the bullet to overshoot and miss.
/// - If no enemy is in the detection circle, the bullet travels in a straight line.
/// - Auto-destroys after its lifetime to prevent memory leaks.
/// </summary>
public class TrackingBullet : MonoBehaviour
{
    private Vector3    moveDirection;
    private float      speed;
    private float      turnSpeedDegrees;
    private int        damage;
    private bool       initialized;
    private bool       hasHit;

    // Detection references — held for in-flight target finding
    private Camera         mainCamera;
    private RectTransform  crosshairUI;
    private Canvas         uiCanvas;
    private float          detectionScreenRadius; // physical screen pixels

    // ---------------------------------------------------------------
    public void Initialize(
        Vector3       initialDirection,
        float         bulletSpeed,
        float         bulletTurnSpeedDegrees,
        float         lifetime,
        int           bulletDamage,
        Camera        camera,
        RectTransform crosshair,
        Canvas        canvas,
        float         screenDetectionRadius)
    {
        moveDirection         = initialDirection.normalized;
        speed                 = bulletSpeed;
        turnSpeedDegrees      = bulletTurnSpeedDegrees;
        damage                = bulletDamage;
        mainCamera            = camera;
        crosshairUI           = crosshair;
        uiCanvas              = canvas;
        detectionScreenRadius = screenDetectionRadius;
        initialized           = true;
        hasHit                = false;

        // Orient along initial travel direction
        if (moveDirection.sqrMagnitude > 0.0001f)
            transform.rotation = Quaternion.LookRotation(moveDirection);

        Destroy(gameObject, lifetime);
    }

    // ---------------------------------------------------------------
    private void Update()
    {
        if (!initialized || hasHit)
            return;

        // Look for a trackable target inside the crosshair detection circle
        Transform target = FindClosestEnemyInDetectionCircle();

        if (target != null)
        {
            // Gradually curve toward target — small turn rate means the bullet can overshoot
            Vector3 desired     = (target.position - transform.position).normalized;
            float   maxRadians  = turnSpeedDegrees * Mathf.Deg2Rad * Time.deltaTime;
            moveDirection = Vector3.RotateTowards(moveDirection, desired, maxRadians, 0f).normalized;
        }
        // else: no change to moveDirection — flies straight

        transform.position += moveDirection * speed * Time.deltaTime;

        if (moveDirection.sqrMagnitude > 0.0001f)
            transform.rotation = Quaternion.LookRotation(moveDirection);
    }

    // ---------------------------------------------------------------
    private void OnTriggerEnter(Collider other)
    {
        if (!initialized || hasHit) return;
        if (other.CompareTag("Player")) return;

        DamageableTarget dmg = other.GetComponentInParent<DamageableTarget>();
        if (dmg != null)
        {
            hasHit    = true;
            initialized = false;
            dmg.TakeDamage(damage);
            Destroy(gameObject);
        }
    }

    // ---------------------------------------------------------------
    /// <summary>
    /// Returns the enemy whose screen position is closest to the crosshair
    /// and falls within <see cref="detectionScreenRadius"/> pixels.
    /// Returns null if no enemy qualifies.
    /// </summary>
    private Transform FindClosestEnemyInDetectionCircle()
    {
        if (mainCamera == null || crosshairUI == null) return null;

        Vector2 crosshairScreenPos = GetCrosshairScreenPosition();

        // DamageableTarget covers both regular enemies (EnemyHealth) and boss parts (Boss1Part, etc.)
        DamageableTarget[] enemies = FindObjectsByType<DamageableTarget>(FindObjectsSortMode.None);

        Transform bestTarget   = null;
        float     bestDistance = float.MaxValue;

        foreach (DamageableTarget enemy in enemies)
        {
            if (enemy == null || enemy.IsDead) continue;

            // Project enemy world position to screen space
            Vector3 screenPos = mainCamera.WorldToScreenPoint(enemy.transform.position);

            // Skip enemies behind the camera
            if (screenPos.z < 0f) continue;

            float dist = Vector2.Distance(
                new Vector2(screenPos.x, screenPos.y),
                crosshairScreenPos);

            if (dist <= detectionScreenRadius && dist < bestDistance)
            {
                bestDistance = dist;
                bestTarget   = enemy.transform;
            }
        }

        return bestTarget;
    }

    private Vector2 GetCrosshairScreenPosition()
    {
        Camera uiCam = null;
        if (uiCanvas != null &&
            (uiCanvas.renderMode == RenderMode.ScreenSpaceCamera ||
             uiCanvas.renderMode == RenderMode.WorldSpace))
        {
            uiCam = uiCanvas.worldCamera;
        }
        return RectTransformUtility.WorldToScreenPoint(uiCam, crosshairUI.position);
    }
}
