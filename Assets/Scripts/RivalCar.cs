using System.Collections.Generic;
using UnityEngine;

public class RivalCar : MonoBehaviour, IDamageable
{
    public static readonly List<RivalCar> Active = new List<RivalCar>();

    [Header("Rival Stats")]
    [SerializeField] private float speed = 22f;
    [SerializeField] private float health = 50f;
    [SerializeField] private float laneChangeSpeed = 3.5f;
    [SerializeField] private float trackHalfWidth = 5.5f;

    float targetLaneX;
    float laneX;
    float nextLaneChangeTime;
    float paceBias;
    float dieTimer;
    bool dying;
    Color bodyColor;
    Renderer carRenderer;
    GalacticaCoreController player;

    public bool IsAlive => !dying;

    void Awake()
    {
        carRenderer = GetComponent<Renderer>();
        if (carRenderer == null) carRenderer = GetComponentInChildren<Renderer>();
        paceBias = Random.Range(0.94f, 1.05f);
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
        if (RaceTrack.Instance != null)
            laneX = RaceTrack.Instance.LateralOf(transform.position);
        else
            laneX = transform.position.x;
    }

    void Update()
    {
        if (dying)
        {
            dieTimer -= Time.deltaTime;
            transform.Rotate(0f, 280f * Time.deltaTime, 140f * Time.deltaTime, Space.World);
            if (dieTimer <= 0f) Destroy(gameObject);
            return;
        }

        if (RaceTrack.Instance == null)
        {
            transform.Translate(Vector3.forward * (speed * Time.deltaTime), Space.World);
            return;
        }

        PaceAgainstPlayer();

        float z = transform.position.z + speed * Time.deltaTime;
        laneX = Mathf.MoveTowards(laneX, targetLaneX, laneChangeSpeed * Time.deltaTime);
        transform.position = RaceTrack.Instance.PositionOnRoad(z, laneX, 0.5f);

        float heading = RaceTrack.Instance.HeadingDegrees(z);
        float lean = Mathf.Clamp((laneX - targetLaneX) * 6f, -12f, 12f);
        transform.rotation = Quaternion.Euler(0f, heading, lean);

        if (Time.time >= nextLaneChangeTime)
            PickNewLane();

        if (player != null && z < player.transform.position.z - 36f)
            Place(player.transform.position.z + Random.Range(46f, 82f), Random.Range(-trackHalfWidth, trackHalfWidth));
    }

    void PaceAgainstPlayer()
    {
        if (player == null) return;

        float gap = transform.position.z - player.transform.position.z;
        float desired = player.CruiseSpeed * paceBias;
        if (gap > 20f) desired = player.CruiseSpeed * 0.92f;
        else if (gap < -8f) desired = player.CruiseSpeed * 1.08f;
        speed = Mathf.MoveTowards(speed, desired, 10f * Time.deltaTime);
    }

    void Place(float z, float lateral)
    {
        laneX = lateral;
        targetLaneX = lateral;
        nextLaneChangeTime = Time.time + Random.Range(2.2f, 4.5f);
        transform.position = RaceTrack.Instance.PositionOnRoad(z, lateral, 0.5f);
        transform.rotation = Quaternion.Euler(0f, RaceTrack.Instance.HeadingDegrees(z), 0f);
    }

    void PickNewLane()
    {
        targetLaneX = Random.Range(-trackHalfWidth, trackHalfWidth);
        nextLaneChangeTime = Time.time + Random.Range(2.4f, 4.8f);
    }

    public void TakeDamage(float amount)
    {
        if (dying) return;

        health -= amount;
        Paint(Color.white);
        CancelInvoke(nameof(RestoreColor));
        Invoke(nameof(RestoreColor), 0.08f);

        if (health <= 0f)
        {
            dying = true;
            dieTimer = 0.65f;
            Collider col = GetComponent<Collider>();
            if (col != null) col.enabled = false;
        }
    }

    void RestoreColor()
    {
        Paint(bodyColor);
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
        if (dying) return;

        GalacticaCoreController driver = other.GetComponentInParent<GalacticaCoreController>();
        if (driver != null)
            driver.ApplyCollisionDamage(15f, 0.72f, transform.position);
    }
}
