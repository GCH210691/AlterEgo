using System.Collections;
using UnityEngine;

public class EnemyKamikazeUnit : MonoBehaviour
{
    [Header("Optional Visual")]
    [SerializeField] private GameObject explosionVisual;

    private EnemyAttackInfo attackInfo;
    private EnemyKamikazePackController ownerController;

    private Vector3 idleTarget;
    private float entryDuration;
    private float diveDuration;
    private float explosionScaleMultiplier;
    private float explosionDuration;

    private Collider cachedCollider;

    private SphereCollider sphereCol;
    private BoxCollider boxCol;
    private CapsuleCollider capsuleCol;

    private float baseSphereRadius;
    private Vector3 baseBoxSize;
    private float baseCapsuleRadius;
    private float baseCapsuleHeight;

    private bool isExploding = false;
    private bool hitLogged = false;

    private Vector3 explosionVisualBaseScale = Vector3.one;

    public bool HasLaunched { get; private set; } = false;

    private void Awake()
    {
        if (explosionVisual == null)
        {
            Transform child = transform.Find("ExplosionVisual");
            if (child != null)
                explosionVisual = child.gameObject;
        }

        if (explosionVisual != null)
        {
            explosionVisualBaseScale = explosionVisual.transform.localScale;
            explosionVisual.SetActive(false);
        }
    }

    public void Initialize(
        EnemyKamikazePackController owner,
        Vector3 idlePos,
        float entryTime,
        float diveTime,
        float explosionScale,
        float explosionTime,
        EnemyAttackInfo attackData)
    {
        ownerController = owner;
        idleTarget = idlePos;
        entryDuration = entryTime;
        diveDuration = diveTime;
        explosionScaleMultiplier = explosionScale;
        explosionDuration = explosionTime;

        attackInfo = new EnemyAttackInfo
        {
            attackName = attackData != null ? attackData.attackName : "Kamikaze Explosion",
            damage = attackData != null ? attackData.damage : 1,
            isParryable = attackData != null && attackData.isParryable,
            ignoreDashInvulnerability = attackData != null && attackData.ignoreDashInvulnerability
        };

        CacheCollider();
        StartCoroutine(MoveToPointSmooth(idleTarget, entryDuration));
    }

    public void LaunchTo(Vector3 rememberedPlayerPosition)
    {
        if (HasLaunched)
            return;

        HasLaunched = true;
        StartCoroutine(LaunchRoutine(rememberedPlayerPosition));
    }

    private IEnumerator LaunchRoutine(Vector3 rememberedPlayerPosition)
    {
        yield return MoveToPointSmooth(rememberedPlayerPosition, diveDuration);

        isExploding = true;

        ExpandCollider(explosionScaleMultiplier);
        CheckPlayerHitImmediately();

        if (explosionVisual != null)
            StartCoroutine(PlayExplosionVisual());

        yield return new WaitForSeconds(explosionDuration);

        if (ownerController != null)
            ownerController.NotifyUnitGone(this);

        Destroy(gameObject);
    }

    private IEnumerator MoveToPointSmooth(Vector3 target, float duration)
    {
        Vector3 start = transform.position;

        if (duration <= 0f)
        {
            transform.position = target;
            yield break;
        }

        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float eased = t * t * (3f - 2f * t);

            transform.position = Vector3.Lerp(start, target, eased);
            yield return null;
        }

        transform.position = target;
    }

    private IEnumerator PlayExplosionVisual()
    {
        explosionVisual.SetActive(true);

        Transform visualTf = explosionVisual.transform;
        Vector3 startScale = Vector3.zero;
        Vector3 endScale = explosionVisualBaseScale * explosionScaleMultiplier;

        float elapsed = 0f;

        while (elapsed < explosionDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / explosionDuration);
            float eased = t * t * (3f - 2f * t);

            visualTf.localScale = Vector3.Lerp(startScale, endScale, eased);
            yield return null;
        }

        visualTf.localScale = endScale;
    }

    private void CacheCollider()
    {
        cachedCollider = GetComponent<Collider>();

        if (cachedCollider == null)
        {
            Debug.LogWarning("EnemyKamikazeUnit needs a Collider.");
            return;
        }

        sphereCol = cachedCollider as SphereCollider;
        boxCol = cachedCollider as BoxCollider;
        capsuleCol = cachedCollider as CapsuleCollider;

        if (sphereCol != null)
        {
            baseSphereRadius = sphereCol.radius;
        }
        else if (boxCol != null)
        {
            baseBoxSize = boxCol.size;
        }
        else if (capsuleCol != null)
        {
            baseCapsuleRadius = capsuleCol.radius;
            baseCapsuleHeight = capsuleCol.height;
        }
    }

    private void ExpandCollider(float multiplier)
    {
        if (sphereCol != null)
        {
            sphereCol.radius = baseSphereRadius * multiplier;
        }
        else if (boxCol != null)
        {
            boxCol.size = baseBoxSize * multiplier;
        }
        else if (capsuleCol != null)
        {
            capsuleCol.radius = baseCapsuleRadius * multiplier;
            capsuleCol.height = baseCapsuleHeight * multiplier;
        }
    }

    private void CheckPlayerHitImmediately()
    {
        if (hitLogged || cachedCollider == null)
            return;

        Collider[] overlaps = Physics.OverlapBox(
            cachedCollider.bounds.center,
            cachedCollider.bounds.extents,
            transform.rotation
        );

        for (int i = 0; i < overlaps.Length; i++)
        {
            PlayerHitReceiver hitReceiver = overlaps[i].GetComponentInParent<PlayerHitReceiver>();

            if (hitReceiver != null)
            {
                bool applied = hitReceiver.TryReceiveHit(attackInfo, gameObject);

                if (applied)
                {
                    hitLogged = true;
                    return;
                }
            }
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!isExploding || hitLogged)
            return;

        PlayerHitReceiver hitReceiver = other.GetComponentInParent<PlayerHitReceiver>();

        if (hitReceiver != null)
        {
            bool applied = hitReceiver.TryReceiveHit(attackInfo, gameObject);

            if (applied)
            {
                hitLogged = true;
            }
        }
    }
}