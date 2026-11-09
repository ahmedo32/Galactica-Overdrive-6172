using UnityEngine;

public class TargetDamageable : MonoBehaviour, IDamageable
{
    [SerializeField] private float maxHealth = 50f;
    private float currentHealth;
    private Renderer rend;

    private void Awake()
    {
        currentHealth = maxHealth;
        rend = GetComponent<Renderer>();
    }

    public void TakeDamage(float amount)
    {
        currentHealth -= amount;
        
        // Immediate visual feedback: turn flash red when damaged
        if (rend != null) rend.material.color = Color.red;

        if (currentHealth <= 0f)
        {
            Destroy(gameObject);
        }
    }
}