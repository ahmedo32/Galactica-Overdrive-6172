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
    private GalacticaCoreController player;
    private int playerLane;
    private float laneDwellTime;
    private float currentSway;
    private bool bombPlanned;
    private int plannedBombLane;
    private float hitFlashTimer = 0f;
    private Color hitColor = new Color(1f, 0.3f, 0.3f);

    [Header("Hazard Spawning")]
    [SerializeField] private GameObject bombPrefab;
    [SerializeField] private float dropInterval = 3f;
    [SerializeField] private float bombWarningDuration = 1f;
    [Header("Orb Audio")]
    [SerializeField] private AudioClip bombWarningSound;
    [SerializeField] private AudioClip bombDropSound;

    [SerializeField] private AudioClip orbStunSound;
    [SerializeField] private AudioClip orbRecoverSound;
    private float nextDropTime = 0f;

    private Renderer orbRenderer;
    private Color activeColor = Color.white; // Neon magenta
    private Color stunnedColor = Color.gray;

    public float HealthNormalized => maxHealth <= 0f ? 0f : Mathf.Clamp01(currentHealth / maxHealth);
    public bool IsStunned => currentState == OrbState.Stunned;

    private void Awake()
    {
        currentHealth = maxHealth;
        orbRenderer = GetComponentInChildren<SpriteRenderer>();
        if (orbRenderer == null)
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
            player = FindAnyObjectByType<GalacticaCoreController>();
            if (player != null) playerTransform = player.transform;
        }
        else
            player = playerTransform.GetComponentInParent<GalacticaCoreController>();

        if (player != null && RaceTrack.Instance != null)
            playerLane = LaneFor(player.LateralOffset);
        nextDropTime = Time.time + dropInterval;
    }

    private void Update()
    {
        if (Time.timeScale <= 0f || !RaceHud.RaceStarted) return;
        if (playerTransform == null) return;
        if (hitFlashTimer > 0f)
        {
            hitFlashTimer -= Time.deltaTime;

            if (hitFlashTimer <= 0f &&
                currentState == OrbState.Active)
            {
                Paint(activeColor);
            }
        }

        // Stay a fixed distance up the freeway and sway across its lanes.
        float z = player != null
            ? player.Distance + forwardDistance
            : playerTransform.position.z + forwardDistance;
        currentSway = Mathf.Sin(Time.time * swaySpeed) * swayWidth;
        if (player != null && RaceTrack.Instance != null)
            UpdateLaneDwell(Time.deltaTime);

        Vector3 targetPos = RaceTrack.Instance != null
            ? RaceTrack.Instance.PositionOnRoad(z, currentSway, hoverHeight)
            : new Vector3(currentSway, hoverHeight, z);
        float follow = 1f - Mathf.Exp(-8f * Time.deltaTime);
        transform.position = Vector3.Lerp(transform.position, targetPos, follow);
        if (RaceTrack.Instance != null)
            transform.rotation = Quaternion.Euler(0f, RaceTrack.Instance.HeadingDegrees(z), 0f);

        // State Machine
        if (currentState == OrbState.Stunned)
        {
            if (bombPlanned)
            {
                RaceHud.SetOrbWarning(false, plannedBombLane);
                bombPlanned = false;
            }
            stunTimer -= Time.deltaTime;
            if (stunTimer <= 0f)
            {
                RecoverFromStun();
            }
            return;
        }

        // Active State: Drop hazards onto the track
        if (bombPrefab == null) return;

        if (!bombPlanned && Time.time >= nextDropTime - bombWarningDuration)
        {
            PlanBomb();
        }

        if (bombPlanned && Time.time >= nextDropTime)
        {
            DropBomb();
            bombPlanned = false;
            RaceHud.SetOrbWarning(false, plannedBombLane);
            nextDropTime = Time.time + dropInterval;
        }
    }

    private void PlanBomb()
    {
        float targetChance = Mathf.InverseLerp(1.5f, 4.5f, laneDwellTime);
        plannedBombLane = Random.value < targetChance
            ? playerLane
            : LaneFor(currentSway);
        bombPlanned = true;
        RaceHud.SetOrbWarning(true, plannedBombLane);
        if (bombWarningSound != null && Camera.main != null){
            AudioSource.PlayClipAtPoint(
                bombWarningSound,
                Camera.main.transform.position,
                0.8f
            );
        }
    }

    private void DropBomb()
    {
        Vector3 dropPos = transform.position + Vector3.up * 0.4f;
        if (player != null && RaceTrack.Instance != null)
            dropPos = RaceTrack.Instance.PositionOnRoad(
                player.Distance + forwardDistance,
                RaceTrack.Instance.LaneCenter(plannedBombLane),
                hoverHeight + 0.4f);

        GameObject bomb = Instantiate(bombPrefab, dropPos, Quaternion.identity);
        bomb.transform.localScale = Vector3.one * 2.5f;
        if (bombDropSound != null && Camera.main != null)
        {
            AudioSource.PlayClipAtPoint(
                bombDropSound,
                Camera.main.transform.position,
                0.8f
            );
        }
    }

    private void UpdateLaneDwell(float deltaTime)
    {
        int lane = LaneFor(player.LateralOffset);
        if (lane != playerLane)
        {
            playerLane = lane;
            laneDwellTime = 0f;
        }
        else
            laneDwellTime += deltaTime;
    }

    private int LaneFor(float lateral)
    {
        return RaceTrack.Instance.LaneFor(lateral);
    }

    public void TakeDamage(float amount)
    {
        if (currentState == OrbState.Stunned) return;

        currentHealth -= amount;

        // Visual feedback when hit
        hitFlashTimer = 0.15f;
        Paint(hitColor);

        Debug.Log($"ORB Hit! Health: {currentHealth}/{maxHealth}");

        if (currentHealth <= 0f)
        {
            TriggerStun();
        }
    }

    private void TriggerStun()
    {
        currentState = OrbState.Stunned;
        hitFlashTimer = 0f;
        stunTimer = stunDuration;
        if (bombPlanned)
        {
            RaceHud.SetOrbWarning(false, plannedBombLane);
            bombPlanned = false;
        }
        Paint(stunnedColor);
        if (orbStunSound != null && Camera.main != null){
            AudioSource.PlayClipAtPoint(
                orbStunSound,
                Camera.main.transform.position,
                1f
            );
        }
        Debug.Log("<color=yellow>ORB STUNNED / DISABLED!</color>");
    }
    void Paint(Color color)
    {
        if (orbRenderer is SpriteRenderer spriteRenderer)
        {
            spriteRenderer.color = color;
        }
        else
        {
            DemoMaterials.Paint(orbRenderer, color);
        }
    }

    private void RecoverFromStun()
    {
        currentState = OrbState.Active;
        currentHealth = maxHealth; // Reset for next phase
        Paint(activeColor);
        if (orbRecoverSound != null && Camera.main != null){
            AudioSource.PlayClipAtPoint(
                orbRecoverSound,
                Camera.main.transform.position,
                1f
            );
        }
        nextDropTime = Time.time + dropInterval;
        Debug.Log("<color=magenta>ORB RECOVERED!</color>");
    }
}