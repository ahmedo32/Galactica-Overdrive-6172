using UnityEngine;

public class ObstacleHazard : MonoBehaviour, IDamageable
{
    [SerializeField] private float obstacleHealth = 25f;
    [SerializeField] private float damageToCar = 20f;
    [SerializeField] private float slowDownPenalty = 0.5f; // Multiplier on car speed

    public void TakeDamage(float amount)
    {
        obstacleHealth -= amount;
        if (obstacleHealth <= 0f)
        {
            // Destroy obstacle if the gunner shoots it in advance
            Destroy(gameObject);
        }
    }

    private void Awake()
    {
        Collider col = GetComponent<Collider>();
        if (col != null) col.isTrigger = true;

        Rigidbody body = GetComponent<Rigidbody>();
        if (body == null) body = gameObject.AddComponent<Rigidbody>();
        body.isKinematic = true;
        body.useGravity = false;
        PixelHazard.Attach(gameObject, PixelHazard.Kind.Barrier);
    }

    private void OnTriggerEnter(Collider other)
    {
        GalacticaCoreController car = other.GetComponentInParent<GalacticaCoreController>();
        if (car != null)
        {
            car.ApplyCollisionDamage(damageToCar, slowDownPenalty, transform.position);
            Destroy(gameObject);
        }
    }
}