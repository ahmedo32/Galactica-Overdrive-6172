using UnityEngine;

public class CannonProjectile : MonoBehaviour
{
    [SerializeField] private float speed = 120f;
    [SerializeField] private float damage = 25f;
    [SerializeField] private float lifeTime = 3f;

    private Vector3 moveDirection;

    void Awake()
    {
        Rigidbody body = GetComponent<Rigidbody>();
        if (body == null) body = gameObject.AddComponent<Rigidbody>();
        body.isKinematic = true;
        body.useGravity = false;
        body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;

        DemoMaterials.Paint(GetComponent<Renderer>(), DemoMaterials.Cyan);
        transform.localScale = new Vector3(0.16f, 0.16f, 0.85f);

        TrailRenderer trail = gameObject.AddComponent<TrailRenderer>();
        trail.time = 0.08f;
        trail.startWidth = 0.1f;
        trail.endWidth = 0f;
        trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        trail.material = DemoMaterials.Unlit(DemoMaterials.Cyan);
        trail.startColor = DemoMaterials.Cyan;
        trail.endColor = new Color(DemoMaterials.Cyan.r, DemoMaterials.Cyan.g, DemoMaterials.Cyan.b, 0f);
    }

    public void Initialize(Vector3 targetWorldPoint)
    {
        moveDirection = (targetWorldPoint - transform.position).normalized;
        if (moveDirection.sqrMagnitude < 0.001f) moveDirection = Vector3.forward;
        transform.forward = moveDirection;
        Destroy(gameObject, lifeTime);
    }

    private void Update()
    {
        transform.position += moveDirection * (speed * Time.deltaTime);
    }

    private void OnTriggerEnter(Collider other)
    {
        // Ignore the player's own ship
        if (other.GetComponentInParent<GalacticaCoreController>() != null) return;

        IDamageable target = other.GetComponentInParent<IDamageable>();
        if (target != null)
        {
            target.TakeDamage(damage);
        }

        Destroy(gameObject); // Explode / impact
    }
}