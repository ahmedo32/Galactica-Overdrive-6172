using UnityEngine;

public class OrbBossController : MonoBehaviour, IDamageable
{
    public enum OrbState { Active, Stunned }

    [Header("Target & Movement")]
    [SerializeField] private Transform playerTransform;
    [SerializeField] private float forwardDistance = 22f; // Distance maintained ahead of player
    [SerializeField] private float hoverHeight = 3.5f;
    [SerializeField] private float swaySpeed = 2f;
    [SerializeField] private float swayWidth = 5f;

    [Header("Boss Stats")]
    [SerializeField] private float maxHealth = 150f;
    [SerializeField] private float stunDuration = 4f;
    private float currentHealth;
    private OrbState currentState = OrbState.Active;
    private float stunTimer = 0f;

    [Header("Hazard Spawning")]
    [SerializeField] private GameObject bombPrefab;
    [SerializeField] private float dropInterval = 3f;
    private float nextDropTime = 0f;

    private Renderer orbRenderer;
    private Color activeColor = new Color(1f, 0.2f, 0.8f); // Neon magenta
    private Color stunnedColor = Color.gray;

    private void Awake()
    {
        currentHealth = maxHealth;
        orbRenderer = GetComponentInChildren<Renderer>();
        Paint(activeColor);

        Rigidbody body = GetComponent<Rigidbody>();
        if (body == null) body = gameObject.AddComponent<Rigidbody>();
        body.isKinematic = true;
        body.useGravity = false;
    }

    private void Start()
    {
        if (playerTransform == null)
        {
            GalacticaCoreController player = FindAnyObjectByType<GalacticaCoreController>();
            if (player != null) playerTransform = player.transform;
        }
    }

    private void Update()
    {
        if (playerTransform == null) return;

        // Stay a fixed distance up the freeway and sway across its lanes.
        float z = playerTransform.position.z + forwardDistance;
        float sway = Mathf.Sin(Time.time * swaySpeed) * swayWidth;
        Vector3 targetPos = RaceTrack.Instance != null
            ? RaceTrack.Instance.PositionOnRoad(z, sway, hoverHeight)
            : new Vector3(sway, hoverHeight, z);
        float follow = 1f - Mathf.Exp(-8f * Time.deltaTime);
        transform.position = Vector3.Lerp(transform.position, targetPos, follow);
        if (RaceTrack.Instance != null)
            transform.rotation = Quaternion.Euler(0f, RaceTrack.Instance.HeadingDegrees(z), 0f);

        // State Machine
        if (currentState == OrbState.Stunned)
        {
            stunTimer -= Time.deltaTime;
            if (stunTimer <= 0f)
            {
                RecoverFromStun();
            }
            return;
        }

        // Active State: Drop hazards onto the track
        if (Time.time >= nextDropTime && bombPrefab != null)
        {
            nextDropTime = Time.time + dropInterval;
            DropBomb();
        }
    }

    private void DropBomb()
    {
        Vector3 dropPos = transform.position + Vector3.up * 0.4f;
        Instantiate(bombPrefab, dropPos, Quaternion.identity);
    }

    public void TakeDamage(float amount)
    {
        if (currentState == OrbState.Stunned) return;

        currentHealth -= amount;
        Debug.Log($"ORB Hit! Health: {currentHealth}/{maxHealth}");

        if (currentHealth <= 0f)
        {
            TriggerStun();
        }
    }

    private void TriggerStun()
    {
        currentState = OrbState.Stunned;
        stunTimer = stunDuration;
        Paint(stunnedColor);
        Debug.Log("<color=yellow>ORB STUNNED / DISABLED!</color>");
    }

    void Paint(Color color)
    {
        DemoMaterials.Paint(orbRenderer, color);
    }

    private void RecoverFromStun()
    {
        currentState = OrbState.Active;
        currentHealth = maxHealth; // Reset for next phase
        Paint(activeColor);
        nextDropTime = Time.time + dropInterval;
        Debug.Log("<color=magenta>ORB RECOVERED!</color>");
    }
}