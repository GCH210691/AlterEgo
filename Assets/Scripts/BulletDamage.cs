using UnityEngine;

public class BulletDamage : MonoBehaviour
{
    [SerializeField] private int damage = 1;

    private bool hasHit = false;
    private Collider myCollider;

    /// <summary>Set the damage this bullet will deal on next hit. Used by weapons that apply
    /// run-time buffs (flat atk / percent atk) at spawn-time.</summary>
    public void SetDamage(int value) => damage = Mathf.Max(1, value);

    public int GetDamage() => damage;

    private void Awake()
    {
        myCollider = GetComponent<Collider>();
    }

    private void OnTriggerEnter(Collider other)
    {
        if (hasHit) return;
        if (other.CompareTag("Player")) return;

        DamageableTarget target = other.GetComponentInParent<DamageableTarget>();
        if (target == null)
            return;

        bool damaged = target.TakeDamage(damage);
        if (!damaged)
            return;

        hasHit = true;

        if (myCollider != null)
            myCollider.enabled = false;

        Destroy(gameObject);
    }
}