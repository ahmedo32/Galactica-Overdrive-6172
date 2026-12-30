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
    [SerializeField] private float steerSpeed = 14f;
    [SerializeField] private float steerInRate = 45f;
    [SerializeField] private float steerReleaseRate = 55f;
    [SerializeField] private float counterSteerRate = 70f;
    [SerializeField] private float curveDriftStrength = 7f;
    [SerializeField] private float maxCurveDrift = 8f;

    float currentForwardSpeed;
    float bonusSpeed;
    float distanceAlongTrack;
    float speedScale = 1f;
    float lateralOffset;
    float lateralVelocity;
    float steerVelocity;
    float knockbackVelocity;
    float boostTimer;
    float boostCooldown;
    float invulnTimer;
    float carCollisionCooldown;
    float overdriveCharge;
    float overdriveBonus;
    float draftCharge;
    float slingshotBonus;
    RivalCar draftTarget;
    float displayedBank;
    float bendDriftTime;
    float driftYaw;
    int driftDirection;
    bool driftNeedsRelease;
    bool repairing;
    bool drafting;
    bool raceFinished;
    readonly Dictionary<RivalCar, float> previousRivalGaps = new Dictionary<RivalCar, float>();
    readonly HashSet<RivalCar> nearMissAwarded = new HashSet<RivalCar>();

    const float BoostDuration = 1.15f;
    const float BoostCooldownTime = 5f;
    const float OverdriveActivationCost = 50f;
    const float KnockbackDecay = 30f;
    const float MaxVisualBank = 5f;
    const float DraftMinGap = 1.5f;
    const float DraftRange = 16f;
    const float DraftHalfWidth = 2.2f;
    const float DraftBuildTime = 1.2f;
    const float DraftDecayTime = 0.6f;
    const float DraftSpeedBonus = 6f;
    const float SlingshotSpeedBonus = 8f;
    const float SlingshotFadeTime = 1.5f;
    const float OverdriveSpeedBonus = 14f;
    const float OverdriveRampUp = 40f;
    const float OverdriveRampDown = 10f;
    const float MaxBonusSpeed = 16f;
    const float RepairPerSecond = 8f;
    const float DriftStartSpeed = 22f;
    const float DriftStopSpeed = 18f;
    const float DriftStartSteer = 0.3f;
    const float DriftLine = 9f;
    const float DriftLineControl = 4f;
    const float DriftResponse = 30f;
    const float DriftYawAngle = 16f;
    const float DriftRewardCurvature = 0.01f;
    const float DriftRewardTime = 0.6f;
    const float DriftRewardCharge = 10f;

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
    public bool IsDrifting => driftDirection != 0;
    public bool IsRepairing => repairing;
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

        if (FindAnyObjectByType<RaceHud>() == null)
            new GameObject("RaceHud").AddComponent<RaceHud>();

        visual = transform.Find("VisualMesh");
        StyleShip();
        StyleReticle();
        SetupEngine();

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
        bool driftHeld = false;
        float steer = 0f;

        if (kb != null)
        {
            accelerate = kb.wKey.isPressed;
            brake = kb.sKey.isPressed;
            driftHeld = kb.leftShiftKey.isPressed;
            if (kb.dKey.isPressed) steer += 1f;
            if (kb.aKey.isPressed) steer -= 1f;
        }

        if (pad != null)
        {
            Vector2 stick = pad.leftStick.ReadValue();
            if (stick.y > 0.25f) accelerate = true;
            if (stick.y < -0.25f) brake = true;
            steer += stick.x;
            if (pad.buttonEast.isPressed) driftHeld = true;
        }

        steer = Mathf.Clamp(steer, -1f, 1f);

        if (accelerate)
            currentForwardSpeed = Mathf.MoveTowards(currentForwardSpeed, maxSpeed, acceleration * Time.deltaTime);
        else if (brake)
            currentForwardSpeed = Mathf.MoveTowards(currentForwardSpeed, minSpeed, acceleration * 1.8f * Time.deltaTime);
        else
            currentForwardSpeed = Mathf.MoveTowards(currentForwardSpeed, baseSpeed, acceleration * 0.55f * Time.deltaTime);

        UpdateDrift(driftHeld, steer);

        float speedFactor = Mathf.Lerp(0.9f, 1f, Mathf.InverseLerp(minSpeed, maxSpeed, currentForwardSpeed));
        float desiredSteer = steer * steerSpeed * speedFactor;
        float response = steerInRate;
        if (IsDrifting)
        {
            // Steering into the slide tightens the line; steering against it widens it.
            desiredSteer = driftDirection * DriftLine + steer * DriftLineControl;
            response = DriftResponse;
        }
        else if (desiredSteer * steerVelocity < 0f)
            response = counterSteerRate;
        else if (Mathf.Abs(desiredSteer) < Mathf.Abs(steerVelocity))
            response = steerReleaseRate;
        steerVelocity = Mathf.MoveTowards(steerVelocity, desiredSteer, response * Time.deltaTime);
    }

    void UpdateDrift(bool driftHeld, float steer)
    {
        if (!driftHeld) driftNeedsRelease = false;

        if (IsDrifting)
        {
            if (!driftHeld || currentForwardSpeed < DriftStopSpeed)
            {
                if (bendDriftTime >= DriftRewardTime)
                    AddOverdriveCharge(DriftRewardCharge);
                driftDirection = 0;
                return;
            }

            float curvature = RaceTrack.Instance.Curvature(distanceAlongTrack);
            if (curvature * driftDirection > DriftRewardCurvature)
                bendDriftTime += Time.deltaTime;
        }
        else if (driftHeld && !driftNeedsRelease
            && Mathf.Abs(steer) > DriftStartSteer && currentForwardSpeed >= DriftStartSpeed)
        {
            driftDirection = steer > 0f ? 1 : -1;
            bendDriftTime = 0f;
        }
    }

    // A crash or wall hit ends the slide with no reward, until the button is pressed again.
    void CancelDrift()
    {
        driftDirection = 0;
        driftNeedsRelease = true;
    }

    void UpdateDraftAndBoost()
    {
        RivalCar target = FindDraftTarget();
        bool slingshot = target == null && draftCharge >= 1f && IsPullingOutFrom(draftTarget);
        drafting = target != null;
        draftTarget = target;
        draftCharge = Mathf.MoveTowards(draftCharge, drafting ? 1f : 0f,
            Time.deltaTime / (drafting ? DraftBuildTime : DraftDecayTime));

        slingshotBonus = Mathf.MoveTowards(slingshotBonus, 0f,
            SlingshotSpeedBonus / SlingshotFadeTime * Time.deltaTime);
        if (slingshot)
        {
            slingshotBonus = SlingshotSpeedBonus;
            draftCharge = 0f;
        }

        bool boostPressed = false;
        Keyboard kb = Keyboard.current;
        Gamepad pad = Gamepad.current;
        if (kb != null && kb.spaceKey.wasPressedThisFrame) boostPressed = true;
        if (pad != null && pad.buttonSouth.wasPressedThisFrame) boostPressed = true;

        if (boostPressed && BoostReady)
        {
            overdriveCharge -= OverdriveActivationCost;
            boostTimer = BoostDuration;
            boostCooldown = BoostCooldownTime;
        }
        else if (boostPressed)
        {
            RaceHud.ShowOverdriveCharging();
        }

        float extra = boostTimer > 0f ? OverdriveSpeedBonus : 0f;
        float rate = extra > overdriveBonus ? OverdriveRampUp : OverdriveRampDown;
        overdriveBonus = Mathf.MoveTowards(overdriveBonus, extra, rate * Time.deltaTime);
        bonusSpeed = Mathf.Min(draftCharge * DraftSpeedBonus + slingshotBonus + overdriveBonus, MaxBonusSpeed);
    }

    RivalCar FindDraftTarget()
    {
        RivalCar nearest = null;
        float nearestGap = DraftRange;
        for (int i = 0; i < RivalCar.Active.Count; i++)
        {
            RivalCar rival = RivalCar.Active[i];
            if (rival == null || !rival.IsAlive) continue;

            float gap = rival.Distance - distanceAlongTrack;
            float side = Mathf.Abs(lateralOffset - RaceTrack.Instance.LateralOf(rival.transform.position));
            if (gap > DraftMinGap && gap < nearestGap && side < DraftHalfWidth)
            {
                nearest = rival;
                nearestGap = gap;
            }
        }
        return nearest;
    }

    // Only the player's own steering counts, not the rival changing lanes away.
    bool IsPullingOutFrom(RivalCar rival)
    {
        if (rival == null || !rival.IsAlive) return false;

        float gap = rival.Distance - distanceAlongTrack;
        float offset = lateralOffset - RaceTrack.Instance.LateralOf(rival.transform.position);
        return gap > -2f && gap < DraftRange
            && Mathf.Abs(offset) >= DraftHalfWidth && offset * steerVelocity > 0f;
    }

    void ResetDraft()
    {
        draftCharge = 0f;
        slingshotBonus = 0f;
        draftTarget = null;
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

        float curveDrift = Mathf.Clamp(-track.Curvature(z) * speed * curveDriftStrength, -maxCurveDrift, maxCurveDrift);
        lateralVelocity = Mathf.Clamp(steerVelocity + curveDrift + knockbackVelocity, -steerSpeed, steerSpeed);
        knockbackVelocity = Mathf.MoveTowards(knockbackVelocity, 0f, KnockbackDecay * dt);

        float limit = track.HalfWidth - 1.15f;
        lateralOffset += lateralVelocity * dt;
        // At a wall, keep only enough steering to cancel a drift pulling away from it.
        if (IsDrifting && Mathf.Abs(lateralOffset) > limit)
            CancelDrift();
        if (lateralOffset > limit)
        {
            lateralOffset = limit;
            lateralVelocity = Mathf.Min(lateralVelocity, 0f);
            steerVelocity = Mathf.Min(steerVelocity, Mathf.Max(0f, -curveDrift));
            knockbackVelocity = Mathf.Min(knockbackVelocity, 0f);
        }
        else if (lateralOffset < -limit)
        {
            lateralOffset = -limit;
            lateralVelocity = Mathf.Max(lateralVelocity, 0f);
            steerVelocity = Mathf.Max(steerVelocity, Mathf.Min(0f, -curveDrift));
            knockbackVelocity = Mathf.Max(knockbackVelocity, 0f);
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
        float steerVisual = Mathf.Clamp(steerVelocity / Mathf.Max(0.01f, steerSpeed), -1f, 1f);
        float curve = RaceTrack.Instance.Curvature(distanceAlongTrack) * Mathf.Min(TravelSpeed, 38f);
        float targetBank = Mathf.Clamp(-steerVisual * 4f - curve * 3f, -MaxVisualBank, MaxVisualBank);
        displayedBank = Mathf.Lerp(displayedBank, targetBank, 1f - Mathf.Exp(-8f * dt));

        driftYaw = Mathf.Lerp(driftYaw, driftDirection * DriftYawAngle, 1f - Mathf.Exp(-10f * dt));
        float heading = RaceTrack.Instance.HeadingDegrees(distanceAlongTrack) + steerVisual * 8f + driftYaw;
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

        bool repairHeld = (mouse != null && mouse.middleButton.isPressed)
            || (pad != null && pad.leftTrigger.isPressed);
        repairing = repairHeld && currentHullHealth < maxHullHealth;
        if (repairing)
        {
            currentHullHealth = Mathf.Min(maxHullHealth, currentHullHealth + RepairPerSecond * Time.deltaTime);
            return;
        }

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
    }

    public void ApplyCollisionDamage(float damage, float slowPenalty)
    {
        ApplyCollisionDamage(damage, slowPenalty, transform.position + transform.forward);
    }

    public void ApplyCollisionDamage(float damage, float slowPenalty, Vector3 sourceWorldPosition)
    {
        if (invulnTimer > 0f || currentHullHealth <= 0f || raceFinished) return;

        invulnTimer = 0.7f;
        ResetDraft();
        CancelDrift();
        currentHullHealth -= damage * GameSettings.DamageScale;
        speedScale = Mathf.Clamp(slowPenalty, 0.35f, 1f);

        float side = Vector3.Dot(sourceWorldPosition - transform.position, transform.right);
        if (Mathf.Abs(side) > 0.08f)
            knockbackVelocity = -Mathf.Sign(side) * 11f;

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
        ResetDraft();
        CancelDrift();
        float side = Vector3.Dot(sourceWorldPosition - transform.position, transform.right);
        float knockDirection = Mathf.Abs(side) > 0.08f ? -Mathf.Sign(side) : -Mathf.Sign(lateralVelocity);
        if (Mathf.Approximately(knockDirection, 0f))
            knockDirection = Random.value < 0.5f ? -1f : 1f;
        knockbackVelocity = knockDirection * 12f;
        RaceCamera.Shake(0.2f);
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
        PixelCar.Attach(gameObject, body, "player", new Color(0.82f, 0.9f, 1f));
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
        engine.clip = EngineClip();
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
        engine.volume = GameFlow.Busy ? 0f : IsBoosting ? 0.16f : IsDrafting ? 0.13f : 0.09f;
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
