using UnityEngine;

public enum Boss1PartType
{
    LeftWing,
    RightWing,
    Nose,
    Core
}

public class Boss1Part : DamageableTarget
{
    public override bool IsBossLike => true;

    [SerializeField] private Boss1PartType partType;
    [SerializeField] private GameObject destroyVFX;
    [SerializeField] private bool hideOnDestroy = true;

    private Collider[] collidersInPart;
    private Renderer[] renderersInPart;

    public Boss1Controller Boss { get; set; }
    public Boss1PartType PartType => partType;
    public bool IsDestroyed => IsDead;

    protected override void Awake()
    {
        base.Awake();
        collidersInPart = GetComponentsInChildren<Collider>(true);
        renderersInPart = GetComponentsInChildren<Renderer>(true);
    }

    protected override bool CanTakeDamage()
    {
        if (Boss == null)
        {
            Debug.LogWarning($"{name}: Boss reference is missing.");
            return false;
        }

        return Boss.CanPartTakeDamage(this);
    }

    public void SetCollidersEnabled(bool enabled)
    {
        foreach (Collider c in collidersInPart)
        {
            if (c != null)
                c.enabled = enabled;
        }
    }

    protected override void HandleDeath()
    {
        Debug.Log($"{name} destroyed.");

        SetCollidersEnabled(false);

        if (hideOnDestroy)
        {
            foreach (Renderer r in renderersInPart)
            {
                if (r != null)
                    r.enabled = false;
            }
        }

        if (destroyVFX != null)
            Instantiate(destroyVFX, transform.position, transform.rotation);

        if (Boss != null)
            Boss.NotifyPartDestroyed(this);
    }
}