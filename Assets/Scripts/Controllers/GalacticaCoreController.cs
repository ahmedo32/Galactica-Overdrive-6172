 using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;

public class GalacticaCoreController : MonoBehaviour
{
    public static GalacticaCoreController Instance { get; private set; }

    [Header("Driver Controls (W/S/A/D)")]
    [SerializeField] private float baseSpeed = 25f;
    [SerializeField] private float maxSpeed = 35f;
    [SerializeField] private float minSpeed = 10f;
    [SerializeField] private float acceleration = 15f;
    [SerializeField] private float steerSpeed = 16f;

    float currentForwardSpeed;
    float bonusSpeed;
    float distanceAlongTrack;
    float speedScale = 1f;
    float lateralOffset;
    float lateralVelocity;
    float boostTimer;
    float boostCooldown;
    float invulnTimer;
    float carCollisionCooldown;
    float laneReturnTimer;
    float laneReturnOffset;
    float overdriveCharge;
    float displayedBank;
    bool drafting;
    bool raceFinished;
    readonly Dictionary<RivalCar, float> previousRivalGaps = new Dictionary<RivalCar, float>();
    readonly HashSet<RivalCar> nearMissAwarded = new HashSet<RivalCar>();

    const float BoostDuration = 1.15f;
    const float BoostCooldownTime = 5f;
    const float OverdriveActivationCost = 50f;

    [Header("Ship Status")]
    [SerializeField] private float maxHullHealth = 100f;
    float currentHullHealth;

    [Header("Gunner Reticle & Weapon")]
    [SerializeField] private RectTransform reticleUI;
    [SerializeField] private float reticleSpeed = 800f;
    [SerializeField] private GameObject projectilePrefab;
    [SerializeField] private Transform firePoint;
    [SerializeField] private float fireRate = 0.3f;
    [SerializeField] private float powerShotCooldownDuration = 1.6f;
    float nextFireTime;
    float powerShotCooldown;
    bool powerShotMode;

    Camera mainCam;
    Vector2 reticlePos;
    Transform visual;
    AudioSource engine;
    [SerializeField] private AudioClip engineSound;
    [Header("Weapon Audio")]
    [SerializeField] private AudioClip cannonSound;
    [SerializeField] private AudioClip powerShotSound;
    private AudioSource weaponAudio;

    [Header("Collision Audio")]
    [SerializeField] private AudioClip collisionSound;

    private AudioSource collisionAudio;
    [Header("Boost Audio")]
    [SerializeField] private AudioClip boostSound;
    private AudioSource boostAudio;

    [Header("Countdown Audio")]
    [SerializeField] private AudioClip countdownSound;
    [SerializeField] private AudioClip raceStartSound;

    [Header("Obstacle Audio")]
    public AudioClip obstacleCollisionSound;
    public AudioClip obstacleDestroySound;
    
    public float TravelSpeed => RaceHud.RaceStarted
        ? Mathf.Max(0f, (currentForwardSpeed + bonusSpeed) * speedScale)
        : 0f;
    public float CruiseSpeed => currentForwardSpeed;
    public float Speed01 => Mathf.Clamp01(TravelSpeed / (maxSpeed + 18f));
    public float HullNormalized => maxHullHealth <= 0f ? 0f : Mathf.Clamp01(currentHullHealth / maxHullHealth);
    public float Distance => distanceAlongTrack;
    public float LateralOffset => lateralOffset;
    public float LateralVelocity => lateralVelocity;
    public float BankAngle => displayedBank;
    public bool IsDrafting => drafting;
    public bool IsBoosting => boostTimer > 0f;
    public bool BoostReady => boostCooldown <= 0f && overdriveCharge >= OverdriveActivationCost;
    public bool IsRaceFinished => raceFinished;
    public float OverdriveNormalized => overdriveCharge / 100f;
    public bool IsPowerShotMode => powerShotMode;
    public float PowerShotCooldownNormalized => powerShotCooldownDuration <= 0f
        ? 0f
        : Mathf.Clamp01(powerShotCooldown / powerShotCooldownDuration);

    void Awake()
    {
        Instance = this;
        if (RaceTrack.Instance == null)
            new GameObject("RaceTrack").AddComponent<RaceTrack>();

        Rigidbody body = GetComponent<Rigidbody>();
        if (body == null) body = gameObject.AddComponent<Rigidbody>();
        body.isKinematic = true;
        body.useGravity = false;

        if (GetComponent<Collider>() == null)
        {
            BoxCollider hitbox = gameObject.AddComponent<BoxCollider>();
            hitbox.size = new Vector3(1.6f, 1.2f, 1.5f);
        }
    }

    void Start()
    {   
        currentHullHealth = maxHullHealth;
        currentForwardSpeed = baseSpeed;
        distanceAlongTrack = transform.position.z;
        lateralOffset = RaceTrack.Instance != null
            ? RaceTrack.Instance.LateralOf(transform.position)
            : transform.position.x;

        mainCam = GetComponentInChildren<Camera>();
        if (mainCam == null) mainCam = Camera.main;
        if (mainCam != null)
        {
            mainCam.transform.SetParent(null, true);
            RaceCamera rig = mainCam.GetComponent<RaceCamera>();
            if (rig == null) rig = mainCam.gameObject.AddComponent<RaceCamera>();
            rig.Follow(this);
        }

        RaceHud hud = FindAnyObjectByType<RaceHud>();

        if (hud == null)
            hud = new GameObject("RaceHud").AddComponent<RaceHud>();

        hud.countdownSound = countdownSound;
        hud.raceStartSound = raceStartSound;

        visual = transform.Find("VisualMesh");
        StyleShip();
        StyleReticle();
        SetupEngine();
        weaponAudio = gameObject.AddComponent<AudioSource>();
        weaponAudio.playOnAwake = false;
        weaponAudio.loop = false;
        weaponAudio.volume = 0.5f;

        collisionAudio = gameObject.AddComponent<AudioSource>();
        collisionAudio.playOnAwake = false;
        collisionAudio.loop = false;
        collisionAudio.volume = 0.6f;

        boostAudio = gameObject.AddComponent<AudioSource>();
        boostAudio.playOnAwake = false;
        boostAudio.loop = false;
        boostAudio.volume = 0.6f;

        if (reticleUI != null)
        {
            reticlePos = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
            reticleUI.position = reticlePos;
        }

        Cursor.lockState = CursorLockMode.Confined;
        Cursor.visible = false;
    }

    void OnDisable()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    void Update()
    {
        if (RaceTrack.Instance == null) return;
        if (raceFinished || currentHullHealth <= 0f)
        {
            UpdateEngine();
            return;
        }
        if (Time.timeScale <= 0f || !RaceHud.RaceStarted)
        {
            UpdateEngine();
            return;
        }

        float dt = Time.deltaTime;
        invulnTimer -= dt;
        carCollisionCooldown = Mathf.Max(0f, carCollisionCooldown - dt);
        boostTimer -= dt;
        boostCooldown -= dt;
        powerShotCooldown = Mathf.Max(0f, powerShotCooldown - dt);
        speedScale = Mathf.MoveTowards(speedScale, 1f, dt * 0.4f);

        ReadThrottleAndSteer();
        UpdateOverdriveCharge();
        UpdateDraftAndBoost();
        MoveAlongRoad(dt);
        UpdateBank(dt);
        UpdateEngine();
        BlinkDamage();
        HandleGunnerAiming(dt);
        HandleGunnerFiring();
    }

    void ReadThrottleAndSteer()
    {
        Keyboard kb = Keyboard.current;
        Gamepad pad = Gamepad.current;

        bool accelerate = false;
        bool brake = false;
        float steer = 0f;

        if (kb != null)
        {
            accelerate = kb.wKey.isPressed;
            brake = kb.sKey.isPressed;
            if (kb.dKey.isPressed) steer += 1f;
            if (kb.aKey.isPressed) steer -= 1f;
        }

        if (pad != null)
        {
            Vector2 stick = pad.leftStick.ReadValue();
            if (stick.y > 0.25f) accelerate = true;
            if (stick.y < -0.25f) brake = true;
            steer += stick.x;
        }

        steer = Mathf.Clamp(steer, -1f, 1f);

        if (accelerate)
            currentForwardSpeed = Mathf.MoveTowards(currentForwardSpeed, maxSpeed, acceleration * Time.deltaTime);
        else if (brake)
            currentForwardSpeed = Mathf.MoveTowards(currentForwardSpeed, minSpeed, acceleration * 1.8f * Time.deltaTime);
        else
            currentForwardSpeed = Mathf.MoveTowards(currentForwardSpeed, baseSpeed, acceleration * 0.55f * Time.deltaTime);

        float speedFactor = Mathf.Lerp(0.78f, 1.12f, Mathf.InverseLerp(minSpeed, maxSpeed, currentForwardSpeed));
        float desiredLateral = steer * steerSpeed * speedFactor;
        if (laneReturnTimer > 0f && RaceTrack.Instance != null)
        {
            laneReturnTimer = Mathf.Max(0f, laneReturnTimer - Time.deltaTime);
            float returnWeight = Mathf.Clamp01(laneReturnTimer / 0.8f);
            desiredLateral += Mathf.Clamp((laneReturnOffset - lateralOffset) * 2.5f, -8f, 8f) * returnWeight;
        }
        float response = steer == 0f ? 16f : 30f;
        lateralVelocity = Mathf.MoveTowards(lateralVelocity, desiredLateral, response * Time.deltaTime);
    }

    void UpdateDraftAndBoost()
    {
        drafting = false;
        for (int i = 0; i < RivalCar.Active.Count; i++)
        {
            RivalCar rival = RivalCar.Active[i];
            if (rival == null || !rival.IsAlive) continue;

            Vector3 delta = rival.transform.position - transform.position;
            float ahead = Vector3.Dot(delta, transform.forward);
            float side = Mathf.Abs(Vector3.Dot(delta, transform.right));
            if (ahead > 1.2f && ahead < 9.5f && side < 2.35f)
            {
                drafting = true;
                break;
            }
        }

        bool boostPressed = false;
        Keyboard kb = Keyboard.current;
        Gamepad pad = Gamepad.current;
        if (kb != null && kb.spaceKey.wasPressedThisFrame) boostPressed = true;
        if (pad != null && pad.buttonSouth.wasPressedThisFrame) boostPressed = true;

        if (boostPressed && BoostReady){
            overdriveCharge -= OverdriveActivationCost;
            boostTimer = BoostDuration;
            boostCooldown = BoostCooldownTime;
            Debug.Log("Boost activated!");

            if (boostSound != null){
                boostAudio.PlayOneShot(boostSound);
            }
        }
        else if (boostPressed)
        {
            RaceHud.ShowOverdriveCharging();
        }

        float extra = boostTimer > 0f ? 14f : 0f;
        float rate = extra > bonusSpeed ? 26f : 14f;
        bonusSpeed = Mathf.MoveTowards(bonusSpeed, extra, rate * Time.deltaTime);
    }

    void UpdateOverdriveCharge()
    {
        for (int i = 0; i < RivalCar.Active.Count; i++)
        {
            RivalCar rival = RivalCar.Active[i];
            if (rival == null || !rival.IsAlive) continue;

            float gap = rival.Distance - distanceAlongTrack;
            float side = Mathf.Abs(RaceTrack.Instance.LateralOf(rival.transform.position) - lateralOffset);

            float previousGap;
            if (previousRivalGaps.TryGetValue(rival, out previousGap)
                && previousGap > 0f && gap <= 0f
                && side > 1.6f && side < RaceTrack.Instance.LaneWidth)
                AddOverdriveCharge(30f);

            previousRivalGaps[rival] = gap;

            bool nearMiss = Mathf.Abs(gap) < 3.5f && side > 1.6f && side < 3.6f;
            if (nearMiss && nearMissAwarded.Add(rival))
                AddOverdriveCharge(20f);
            else if (!nearMiss && Mathf.Abs(gap) > 5f)
                nearMissAwarded.Remove(rival);
        }

        List<RivalCar> staleRivals = null;
        foreach (KeyValuePair<RivalCar, float> entry in previousRivalGaps)
        {
            if (entry.Key == null || !RivalCar.Active.Contains(entry.Key))
            {
                if (staleRivals == null) staleRivals = new List<RivalCar>();
                staleRivals.Add(entry.Key);
            }
        }

        if (staleRivals != null)
        {
            for (int i = 0; i < staleRivals.Count; i++)
            {
                previousRivalGaps.Remove(staleRivals[i]);
                nearMissAwarded.Remove(staleRivals[i]);
            }
        }
    }

    void AddOverdriveCharge(float amount)
    {
        overdriveCharge = Mathf.Min(100f, overdriveCharge + amount);
    }

    void MoveAlongRoad(float dt)
    {
        RaceTrack track = RaceTrack.Instance;
        if (raceFinished) return;

        float speed = TravelSpeed;
        distanceAlongTrack = Mathf.Min(distanceAlongTrack + speed * dt, track.FinishDistance);
        float z = distanceAlongTrack;

        float push = -track.Curvature(z) * Mathf.Min(speed, 38f) * 7.5f;
        lateralVelocity = Mathf.Clamp(lateralVelocity + push * dt, -steerSpeed * 1.4f, steerSpeed * 1.4f);

        float limit = track.HalfWidth - 1.15f;
        lateralOffset += lateralVelocity * dt;
        if (lateralOffset > limit)
        {
            lateralOffset = limit;
            lateralVelocity = Mathf.Min(lateralVelocity, 0f);
        }
        else if (lateralOffset < -limit)
        {
            lateralOffset = -limit;
            lateralVelocity = Mathf.Max(lateralVelocity, 0f);
        }

        transform.position = track.PositionOnRoad(z, lateralOffset, 0.5f);
        if (distanceAlongTrack >= track.FinishDistance)
        {
            raceFinished = true;
            RaceHud.ShowRaceEnd(true);
        }
    }

    void UpdateBank(float dt)
    {
        float steerVisual = Mathf.Clamp(lateralVelocity / Mathf.Max(0.01f, steerSpeed), -1f, 1f);
        float curve = RaceTrack.Instance.Curvature(distanceAlongTrack) * Mathf.Min(TravelSpeed, 38f);
        float targetBank = Mathf.Clamp(-steerVisual * 24f - curve * 42f, -28f, 28f);
        displayedBank = Mathf.Lerp(displayedBank, targetBank, 1f - Mathf.Exp(-8f * dt));

        float heading = RaceTrack.Instance.HeadingDegrees(distanceAlongTrack) + steerVisual * 8f;
        float nose = Mathf.Clamp((baseSpeed - currentForwardSpeed) * 0.1f, -3f, 4f);
        transform.rotation =
            Quaternion.AngleAxis(heading, Vector3.up) *
            Quaternion.AngleAxis(nose, Vector3.right) *
            Quaternion.AngleAxis(displayedBank, Vector3.forward);
    }

    void BlinkDamage()
    {
        if (visual == null) return;
        bool visible = invulnTimer <= 0f || Mathf.Repeat(Time.time * 22f, 1f) > 0.4f;
        Renderer[] renderers = visual.GetComponentsInChildren<Renderer>();
        for (int i = 0; i < renderers.Length; i++)
        {
            if (renderers[i] is TrailRenderer) continue;
            renderers[i].enabled = visible;
        }
    }

    void HandleGunnerAiming(float dt)
    {
        if (reticleUI == null) return;

        Mouse mouse = Mouse.current;
        if (mouse != null)
            reticlePos += mouse.delta.ReadValue() * 1.15f;

        Keyboard kb = Keyboard.current;
        Vector2 keys = Vector2.zero;
        if (kb != null)
        {
            if (kb.rightArrowKey.isPressed || kb.lKey.isPressed) keys.x += 1f;
            if (kb.leftArrowKey.isPressed || kb.jKey.isPressed) keys.x -= 1f;
            if (kb.upArrowKey.isPressed || kb.iKey.isPressed) keys.y += 1f;
            if (kb.downArrowKey.isPressed || kb.kKey.isPressed) keys.y -= 1f;
        }

        Gamepad pad = Gamepad.current;
        if (pad != null) keys += pad.rightStick.ReadValue();

        reticlePos += keys * reticleSpeed * dt;
        reticlePos.x = Mathf.Clamp(reticlePos.x, 0f, Screen.width);
        reticlePos.y = Mathf.Clamp(reticlePos.y, 0f, Screen.height);
        reticleUI.position = reticlePos;
    }

    void HandleGunnerFiring()
    {
        Mouse mouse = Mouse.current;
        Keyboard kb = Keyboard.current;
        Gamepad pad = Gamepad.current;

        bool toggleWeaponMode = (mouse != null && mouse.rightButton.wasPressedThisFrame)
            || (kb != null && kb.tabKey.wasPressedThisFrame)
            || (pad != null && pad.leftShoulder.wasPressedThisFrame);
        if (toggleWeaponMode)
            powerShotMode = !powerShotMode;

        bool firing = (mouse != null && mouse.leftButton.isPressed)
            || (kb != null && kb.leftCtrlKey.isPressed)
            || (pad != null && pad.rightTrigger.isPressed);

        if (firing && Time.time >= nextFireTime && (!powerShotMode || powerShotCooldown <= 0f))
        {
            float shotInterval = powerShotMode ? powerShotCooldownDuration : fireRate;
            nextFireTime = Time.time + shotInterval;
            if (powerShotMode)
                powerShotCooldown = powerShotCooldownDuration;
            FirePrimaryCannon(powerShotMode);
        }
    }

    void FirePrimaryCannon(bool isPowerShot)
    {
        if (mainCam == null || projectilePrefab == null) return;

        Ray ray = mainCam.ScreenPointToRay(reticlePos);
        RaycastHit[] hits = Physics.RaycastAll(ray, 400f);
        float nearest = float.MaxValue;
        Vector3 targetPoint = ray.GetPoint(120f);
        for (int i = 0; i < hits.Length; i++)
        {
            if (hits[i].collider.GetComponentInParent<GalacticaCoreController>() != null) continue;
            if (hits[i].distance >= nearest) continue;
            nearest = hits[i].distance;
            targetPoint = hits[i].point;
        }

        Vector3 spawnPos = firePoint != null
            ? firePoint.position
            : transform.position + transform.forward * 2.3f + Vector3.up * 0.35f;

        GameObject projObj = Instantiate(projectilePrefab, spawnPos, Quaternion.identity);
        CannonProjectile proj = projObj.GetComponent<CannonProjectile>();
        if (proj != null) proj.Initialize(targetPoint, isPowerShot);
        
        AudioClip shotSound = isPowerShot ? powerShotSound : cannonSound;
        if (shotSound != null)
        {
            weaponAudio.PlayOneShot(shotSound);
        }
    }

    public void ApplyCollisionDamage(float damage, float slowPenalty)
    {
        ApplyCollisionDamage(damage, slowPenalty, transform.position + transform.forward);
    }

    public void ApplyCollisionDamage(float damage, float slowPenalty, Vector3 sourceWorldPosition)
    {
        if (invulnTimer > 0f || currentHullHealth <= 0f || raceFinished) return;

        invulnTimer = 0.7f;
        currentHullHealth -= damage;
        speedScale = Mathf.Clamp(slowPenalty, 0.35f, 1f);

        float side = Vector3.Dot(sourceWorldPosition - transform.position, transform.right);
        if (Mathf.Abs(side) > 0.08f)
            lateralVelocity = Mathf.Clamp(lateralVelocity - Mathf.Sign(side) * 11f, -22f, 22f);

        RaceCamera.Shake(0.45f);
        RaceHud.PulseDamage();

        if (currentHullHealth <= 0f)
            RaceHud.ShowRaceEnd(false);
    }

    public void ApplyCarKnockback(Vector3 sourceWorldPosition)
    {
        if (carCollisionCooldown > 0f || raceFinished || currentHullHealth <= 0f || RaceTrack.Instance == null)
            return;

        carCollisionCooldown = 0.55f;
        int lane = RaceTrack.Instance.LaneFor(lateralOffset);
        laneReturnOffset = RaceTrack.Instance.LaneCenter(lane);
        laneReturnTimer = 1.25f;

        float side = Vector3.Dot(sourceWorldPosition - transform.position, transform.right);
        float knockDirection = Mathf.Abs(side) > 0.08f ? -Mathf.Sign(side) : -Mathf.Sign(lateralVelocity);
        if (Mathf.Approximately(knockDirection, 0f))
            knockDirection = Random.value < 0.5f ? -1f : 1f;
        lateralVelocity = Mathf.Clamp(lateralVelocity + knockDirection * 12f, -22f, 22f);
        RaceCamera.Shake(0.2f);

        if (collisionSound != null){
            collisionAudio.PlayOneShot(collisionSound);
        }
    }

    void StyleShip()
    {
        Renderer body = visual != null ? visual.GetComponent<Renderer>() : GetComponentInChildren<Renderer>();
        DemoMaterials.Paint(body, new Color(0.85f, 0.95f, 1f));

        Transform parent = visual != null ? visual : transform;
        SpawnPart(parent, PrimitiveType.Cube, new Vector3(0f, 0.42f, -0.05f), new Vector3(0.52f, 0.38f, 0.34f), new Color(0.15f, 0.55f, 0.85f));
        SpawnPart(parent, PrimitiveType.Cube, new Vector3(-0.32f, 0.05f, -0.48f), new Vector3(0.16f, 0.16f, 0.22f), DemoMaterials.Magenta);
        SpawnPart(parent, PrimitiveType.Cube, new Vector3(0.32f, 0.05f, -0.48f), new Vector3(0.16f, 0.16f, 0.22f), DemoMaterials.Magenta);
        AddTrail(parent, new Vector3(-0.32f, 0.05f, -0.62f), DemoMaterials.Cyan);
        AddTrail(parent, new Vector3(0.32f, 0.05f, -0.62f), DemoMaterials.Magenta);
    }

    static void SpawnPart(Transform parent, PrimitiveType type, Vector3 localPos, Vector3 localScale, Color color)
    {
        GameObject part = GameObject.CreatePrimitive(type);
        Destroy(part.GetComponent<Collider>());
        part.transform.SetParent(parent, false);
        part.transform.localPosition = localPos;
        part.transform.localScale = localScale;
        DemoMaterials.Paint(part.GetComponent<Renderer>(), color);
    }

    static void AddTrail(Transform parent, Vector3 localPos, Color color)
    {
        GameObject go = new GameObject("Wake");
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        TrailRenderer trail = go.AddComponent<TrailRenderer>();
        trail.time = 0.32f;
        trail.startWidth = 0.14f;
        trail.endWidth = 0f;
        trail.minVertexDistance = 0.2f;
        trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        trail.material = DemoMaterials.Unlit(color);
        trail.startColor = color;
        trail.endColor = new Color(color.r, color.g, color.b, 0f);
    }

    void StyleReticle()
    {
        if (reticleUI == null) return;
        Image image = reticleUI.GetComponent<Image>();
        if (image == null) return;

        const int size = 64;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Point;
        Color clear = new Color(0f, 0f, 0f, 0f);
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = x - 31.5f;
                float dy = y - 31.5f;
                float dist = Mathf.Sqrt(dx * dx + dy * dy);
                bool ring = dist > 12f && dist < 14.5f && Mathf.Abs(dx) > 4f && Mathf.Abs(dy) > 4f;
                bool tick = (Mathf.Abs(dy) < 1.1f && Mathf.Abs(dx) > 18f && Mathf.Abs(dx) < 27f)
                    || (Mathf.Abs(dx) < 1.1f && Mathf.Abs(dy) > 18f && Mathf.Abs(dy) < 27f);
                bool dot = dist < 1.5f;
                tex.SetPixel(x, y, (ring || tick || dot) ? Color.white : clear);
            }
        }
        tex.Apply();

        image.sprite = Sprite.Create(tex, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), size);
        image.color = DemoMaterials.Cyan;
        image.raycastTarget = false;
        reticleUI.sizeDelta = new Vector2(64f, 64f);
    }

    void SetupEngine()
    {
        engine = gameObject.AddComponent<AudioSource>();
        engine.clip = engineSound != null ? engineSound : EngineClip();
        engine.loop = true;
        engine.volume = 0.09f;
        engine.pitch = 0.9f;
        engine.spatialBlend = 0f;
        engine.playOnAwake = false;
        engine.Play();
    }

    void UpdateEngine()
    {
        if (engine == null) return;
        engine.pitch = Mathf.Lerp(0.72f, 1.55f, Speed01);
        engine.volume = IsBoosting ? 0.6f : IsDrafting ? 0.4f : 0.3f;
    }

    static AudioClip EngineClip()
    {
        const int rate = 22050;
        float[] data = new float[rate];
        float previous = 0f;
        for (int i = 0; i < data.Length; i++)
        {
            float low = Mathf.PerlinNoise(i * 0.0008f, 1.7f) * 2f - 1f;
            float mid = Mathf.PerlinNoise(i * 0.004f, 4.2f) * 2f - 1f;
            previous = previous * 0.94f + (low * 0.75f + mid * 0.25f) * 0.06f;
            data[i] = previous;
        }

        AudioClip clip = AudioClip.Create("engine-rumble", data.Length, 1, rate, false);
        clip.SetData(data, 0);
        return clip;
    }
}