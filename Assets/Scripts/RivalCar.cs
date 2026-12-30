using System.Collections.Generic;
using UnityEngine;

public class RivalCar : MonoBehaviour, IDamageable
{
    public static readonly List<RivalCar> Active = new List<RivalCar>();

    [Header("Rival Stats")]
    [SerializeField] private float speed = 22f;
    [SerializeField] private float laneChangeSpeed = 3.5f;
    [SerializeField] private float shotSlowMultiplier = 0.45f;
    [SerializeField] private float shotSlowDuration = 2.5f;
    const float MinPace = 33f;
    const float MaxPace = 36f;
    const float RubberBandStrength = 0.08f;
    const float RubberBandStartGap = 8f;
    const float RubberBandFullGap = 40f;

    float targetLaneX;
    float laneX;
    float distanceAlongTrack;
    float nextLaneChangeTime;
    float pace;
    float shotSlowTimer;
    float flashTimer;
    float collisionCooldown;
    float knockbackVelocity;
    float returnLaneTimer;
    float returnLaneX;
    bool positionInitialized;
    Color bodyColor;
    Renderer carRenderer;
    GalacticaCoreController player;
    string racerName;

    public bool IsAlive => true;
    public float Distance => distanceAlongTrack;
    public string RacerName => racerName;

    void Awake()
    {
        transform.localScale = new Vector3(1.5f, 0.8f, 2.5f);
        carRenderer = GetComponent<Renderer>();
        if (carRenderer == null) carRenderer = GetComponentInChildren<Renderer>();
        pace = Random.Range(MinPace, MaxPace);
        PickNewLane();
        EnsureBody();
        Dress();
    }

    void OnEnable()
    {
        if (!Active.Contains(this)) Active.Add(this);
    }

    void OnDisable()
    {
        Active.Remove(this);
    }

    void Start()
    {
        player = FindAnyObjectByType<GalacticaCoreController>();
        if (string.IsNullOrEmpty(racerName))
            racerName = "RIVAL " + Mathf.Max(1, Active.IndexOf(this) + 1).ToString("00");
        if (!positionInitialized && RaceTrack.Instance != null)
        {
            laneX = RaceTrack.Instance.LateralOf(transform.position);
            distanceAlongTrack = transform.position.z;
        }
        else if (!positionInitialized)
        {
            laneX = transform.position.x;
            distanceAlongTrack = transform.position.z;
        }
    }

    public void InitializeAt(float distance, float lateral)
    {
        distanceAlongTrack = distance;
        laneX = lateral;
        targetLaneX = lateral;
        positionInitialized = true;
        racerName = "RIVAL " + Mathf.Max(1, Active.IndexOf(this) + 1).ToString("00");
    }

    void Update()
    {
        if (Time.timeScale <= 0f || !RaceHud.RaceStarted) return;

        shotSlowTimer = Mathf.Max(0f, shotSlowTimer - Time.deltaTime);
        flashTimer = Mathf.Max(0f, flashTimer - Time.deltaTime);
        collisionCooldown = Mathf.Max(0f, collisionCooldown - Time.deltaTime);
        returnLaneTimer = Mathf.Max(0f, returnLaneTimer - Time.deltaTime);
        if (flashTimer <= 0f && carRenderer != null && carRenderer.material.color != bodyColor)
            Paint(bodyColor);

        if (RaceTrack.Instance == null)
        {
            transform.Translate(Vector3.forward * (speed * Time.deltaTime), Space.World);
            return;
        }

        UpdatePace();

        distanceAlongTrack = Mathf.Min(
            distanceAlongTrack + speed * Time.deltaTime,
            RaceTrack.Instance.FinishDistance);
        float z = distanceAlongTrack;
        if (returnLaneTimer > 0f)
            targetLaneX = returnLaneX;
        laneX += knockbackVelocity * Time.deltaTime;
        knockbackVelocity = Mathf.MoveTowards(knockbackVelocity, 0f, 22f * Time.deltaTime);
        laneX = Mathf.MoveTowards(laneX, targetLaneX, laneChangeSpeed * Time.deltaTime);
        float laneLimit = RaceTrack.Instance.HalfWidth - transform.localScale.x * 0.5f;
        laneX = Mathf.Clamp(laneX, -laneLimit, laneLimit);
        transform.position = RaceTrack.Instance.PositionOnRoad(z, laneX, 0.5f);

        float heading = RaceTrack.Instance.HeadingDegrees(z);
        float lean = Mathf.Clamp((laneX - targetLaneX) * 6f, -12f, 12f);
        transform.rotation = Quaternion.Euler(0f, heading, lean);

        if (Time.time >= nextLaneChangeTime)
            PickNewLane();

    }

    void UpdatePace()
    {
        float desired = pace;
        if (player != null)
        {
            float gap = distanceAlongTrack - player.Distance;
            float pull = Mathf.InverseLerp(RubberBandStartGap, RubberBandFullGap, Mathf.Abs(gap));
            desired *= 1f - Mathf.Sign(gap) * pull * RubberBandStrength;
        }
        if (shotSlowTimer > 0f)
            desired *= shotSlowMultiplier;
        speed = Mathf.MoveTowards(speed, desired, 10f * Time.deltaTime);
    }

    void PickNewLane()
    {
        if (RaceTrack.Instance != null)
        {
            int lane = Random.Range(0, RaceTrack.Instance.LaneCount);
            float laneJitter = RaceTrack.Instance.LaneWidth * 0.05f;
            targetLaneX = RaceTrack.Instance.LaneCenter(lane) + Random.Range(-laneJitter, laneJitter);
        }
        else
            targetLaneX = Random.Range(-4f, 4f);

        nextLaneChangeTime = Time.time + Random.Range(2.4f, 4.8f);
    }

    public void TakeDamage(float amount)
    {
        float impactScale = Mathf.Clamp(amount / 18f, 1f, 2.2f);
        shotSlowTimer = Mathf.Max(shotSlowTimer, shotSlowDuration * impactScale);
        flashTimer = Mathf.Max(flashTimer, 0.12f * impactScale);
        Paint(Color.white);
    }

    void EnsureBody()
    {
        Collider col = GetComponent<Collider>();
        if (col != null) col.isTrigger = true;

        Rigidbody body = GetComponent<Rigidbody>();
        if (body == null) body = gameObject.AddComponent<Rigidbody>();
        body.isKinematic = true;
        body.useGravity = false;
    }

    void Dress()
    {
        Color[] palette =
        {
            new Color(1f, 0.28f, 0.55f),
            DemoMaterials.Cyan,
            new Color(1f, 0.55f, 0.18f),
            new Color(0.72f, 0.45f, 1f)
        };
        bodyColor = palette[Random.Range(0, palette.Length)];
        Paint(bodyColor);

        GameObject cabin = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Destroy(cabin.GetComponent<Collider>());
        cabin.transform.SetParent(transform, false);
        cabin.transform.localPosition = new Vector3(0f, 0.48f, -0.02f);
        cabin.transform.localScale = new Vector3(0.55f, 0.42f, 0.32f);
        DemoMaterials.Paint(cabin.GetComponent<Renderer>(), new Color(0.08f, 0.1f, 0.16f));
    }

    void Paint(Color color)
    {
        if (carRenderer == null) return;
        if (carRenderer.material.HasProperty("_BaseColor")) carRenderer.material.SetColor("_BaseColor", color);
        if (carRenderer.material.HasProperty("_Color")) carRenderer.material.SetColor("_Color", color);
        carRenderer.material.color = color;
    }

    void OnTriggerEnter(Collider other)
    {
        GalacticaCoreController driver = other.GetComponentInParent<GalacticaCoreController>();
        if (driver == null || collisionCooldown > 0f || RaceTrack.Instance == null)
            return;

        collisionCooldown = 0.55f;
        driver.ApplyCarKnockback(transform.position);

        int lane = RaceTrack.Instance.LaneFor(laneX);
        returnLaneX = RaceTrack.Instance.LaneCenter(lane);
        returnLaneTimer = 1.25f;
        targetLaneX = returnLaneX;
        nextLaneChangeTime = Time.time + returnLaneTimer;

        float side = driver.LateralOffset - laneX;
        float knockDirection = Mathf.Abs(side) > 0.08f ? -Mathf.Sign(side) : -Mathf.Sign(knockbackVelocity);
        if (Mathf.Approximately(knockDirection, 0f))
            knockDirection = Random.value < 0.5f ? -1f : 1f;
        knockbackVelocity = knockDirection * 8f;
    }
}
