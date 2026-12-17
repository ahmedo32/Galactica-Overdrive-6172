using UnityEngine;

public class OrbBomb : MonoBehaviour, IDamageable
{
    [SerializeField] private float damageToPlayer = 25f;
    [SerializeField] private float slowPenalty = 0.5f;
    float fallSpeed;
    [Header("Bomb Audio")]
    public AudioClip bombCollisionSound;
    public AudioClip bombDestroySound;

    void Awake()
    {
        Collider col = GetComponent<Collider>();
        if (col != null) col.isTrigger = true;

        Rigidbody body = GetComponent<Rigidbody>();
        if (body == null) body = gameObject.AddComponent<Rigidbody>();
        body.isKinematic = true;
        body.useGravity = false;

        Renderer rend = GetComponent<Renderer>();
        DemoMaterials.Paint(rend, new Color(1f, 0.35f, 0.15f));
        fallSpeed = 0f;
    }

    void Update()
    {
        if (transform.position.y <= 0.55f) return;
        fallSpeed += 28f * Time.deltaTime;
        Vector3 pos = transform.position;
        pos.y = Mathf.Max(0.55f, pos.y - fallSpeed * Time.deltaTime);
        transform.position = pos;
    }

    public void TakeDamage(float amount)
    {
        // Gunner shot the bomb in mid-air
        Explode(shotByGunner: true);
    }

    private void OnTriggerEnter(Collider other)
    {
        // Hit the player car
        GalacticaCoreController player = other.GetComponentInParent<GalacticaCoreController>();
        if (player != null)
        {
            player.ApplyCollisionDamage(damageToPlayer, slowPenalty, transform.position);
            Explode(shotByGunner: false);
        }
    }

   private void Explode(bool shotByGunner)
    {
        if (shotByGunner)
        {
            Debug.Log("<color=green>Bomb intercepted by Gunner!</color>");

            if (bombDestroySound != null)
            {
                AudioSource.PlayClipAtPoint(
                    bombDestroySound,
                    Camera.main != null
                        ? Camera.main.transform.position
                        : transform.position,
                    1f
                );
            }
        }
        else
        {
            if (bombCollisionSound != null)
            {
                AudioSource.PlayClipAtPoint(
                    bombCollisionSound,
                    transform.position,
                    1f
                );
            }
        }

        Destroy(gameObject);
    }
}