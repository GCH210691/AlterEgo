using UnityEngine;

public class PlayerProjectileMover : MonoBehaviour
{
    [SerializeField] private float speed = 30f;
    [SerializeField] private float lifetime = 3f;

    private Vector3 moveDirection;
    private bool isInitialized = false;

    public void Initialize(Vector3 direction)
    {
        moveDirection = direction.normalized;
        isInitialized = true;

        if (moveDirection != Vector3.zero)
        {
            transform.forward = moveDirection;
        }
    }

    private void Start()
    {
        Destroy(gameObject, lifetime);
    }

    private void Update()
    {
        if (!isInitialized) return;

        transform.position += moveDirection * speed * Time.deltaTime;
    }
}