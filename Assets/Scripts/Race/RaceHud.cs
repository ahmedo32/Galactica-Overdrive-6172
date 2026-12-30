using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using System.Collections.Generic;

public class RaceHud : MonoBehaviour
{
    public static RaceHud Instance { get; private set; }
    public static bool RaceStarted { get; private set; }
    [Header("Countdown Audio")]
    public AudioClip countdownSound;
    public AudioClip raceStartSound;

    private AudioSource countdownAudio;
    private int lastCountdownNumber = -1;

    GalacticaCoreController ship;
    OrbBossController orbBoss;
    Font uiFont;
    Text speedText;
    Text unitText;
    Text distanceText;
    Text calloutText;
    Text stageText;
    Text timeText;
    float raceTime;
    Text hintText;
    Text rankText;
    Text rankCountText;
    Text orbWarningText;
    Image hullFill;
    Text hullText;
    Image overdriveFill;
    Text overdriveLevelText;
    Text weaponModeText;
    GameObject powerCooldownPanel;
    Image powerCooldownFill;
    Image orbHealthFill;
    Text orbBossStatusText;
    GameObject orbBossPanel;
    Image flash;
    Image orbWarningPanel;
    RectTransform[] speedLines;
    GameObject endOverlay;
    Text endTitle;
    Text endSubtitle;
    Text retryLabel;
    Button retryButton;
    GameObject pauseOverlay;
    Text countdownText;
    RectTransform standingsContainer;
    readonly List<GameObject> standingRows = new List<GameObject>();
    float flashAlpha;
    float hintTimer = 7.5f;
    float overdriveMessageTimer;
    float countdownRemaining = 3f;
    float goMessageTimer;
    bool retrying;
    Transform nameTagRoot;
    readonly Dictionary<RivalCar, Text> nameTags = new Dictionary<RivalCar, Text>();
    const float NameTagRange = 90f;
    const float HullWidth = 280f;
    const float OverdriveMessageDuration = 1.5f;

    public static void PulseDamage()
    {
        if (Instance != null) Instance.flashAlpha = 0.42f;
    }

    RadioChatter radio;
    Canvas hudCanvas;
    GameObject endMenuButton;

    public static void ShowRaceEnd(bool completed)
    {
        if (Instance != null)
            Instance.ShowEndOverlay(completed);
    }

    public static void SetOrbWarning(bool visible, int lane)
    {
        if (Instance == null || Instance.orbWarningPanel == null) return;

        if (visible && RaceTrack.Instance != null)
        {
            string[] laneNames = { "LEFT", "CENTER", "RIGHT" };
            int safeLane = Mathf.Clamp(lane, 0, laneNames.Length - 1);
            Instance.orbWarningText.text = "ORB TARGETING " + laneNames[safeLane] + " LANE";
        }

        Instance.orbWarningPanel.gameObject.SetActive(visible);
    }

    public static void ShowOverdriveCharging()
    {
        if (Instance == null) return;

        Instance.overdriveMessageTimer = OverdriveMessageDuration;
        Instance.calloutText.text = "OVERDRIVE CHARGING";
        Instance.calloutText.color = DemoMaterials.Cyan;
    }

    void Awake()
    {
        Instance = this;
        RaceStarted = false;
    }

    void Start()
    {
        Time.timeScale = 1f;
        ship = FindAnyObjectByType<GalacticaCoreController>();
        orbBoss = FindAnyObjectByType<OrbBossController>();
        uiFont = LoadFont();
        Build(uiFont);
        
        countdownAudio = gameObject.AddComponent<AudioSource>();
        countdownAudio.playOnAwake = false;
        countdownAudio.loop = false;
        countdownAudio.volume = 0.6f;

        radio = RadioChatter.Create(transform, uiFont);
        GameFlow.Begin(uiFont);
    }

    void LateUpdate()
    {
        // Keep the HUD off the title and menu screens before a race.
        if (hudCanvas != null) hudCanvas.enabled = RaceStarted || !GameFlow.ScreenOpen;
        UpdateNameTags();
    }

    void UpdateNameTags()
    {
        Camera cam = Camera.main;
        if (cam == null || nameTagRoot == null) return;

        for (int i = 0; i < RivalCar.Active.Count; i++)
        {
            RivalCar rival = RivalCar.Active[i];
            if (!nameTags.TryGetValue(rival, out Text tag))
            {
                tag = MakeText(nameTagRoot, uiFont, "", 22, TextAnchor.LowerCenter,
                    new Vector2(0.5f, 0f), Vector2.zero, new Vector2(200f, 28f), Color.white);
                tag.gameObject.AddComponent<Outline>().effectColor = Color.black;
                nameTags.Add(rival, tag);
            }

            Vector3 point = cam.WorldToScreenPoint(rival.transform.position + Vector3.up * 1.3f);
            tag.enabled = point.z > 0f && point.z < NameTagRange;
            tag.text = rival.RacerName;
            tag.color = rival.BodyColor;
            tag.rectTransform.position = new Vector3(point.x, point.y, 0f);
        }
    }

    void Update()
    {
        if (GameFlow.Busy) return;

        Keyboard keyboard = Keyboard.current;
        Gamepad startPad = Gamepad.current;
        if (((keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
                || (startPad != null && startPad.startButton.wasPressedThisFrame))
            && (endOverlay == null || !endOverlay.activeSelf))
        {
            if (pauseOverlay.activeSelf)
                ResumeGame();
            else
                PauseGame();
        }

        if (pauseOverlay != null && pauseOverlay.activeSelf) return;

        if (endOverlay != null && endOverlay.activeSelf)
        {
            Gamepad gamepad = Gamepad.current;
            bool onMenuButton = EventSystem.current != null
                && EventSystem.current.currentSelectedGameObject == endMenuButton;
            if (!onMenuButton
                && ((keyboard != null && (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame || keyboard.spaceKey.wasPressedThisFrame))
                    || (gamepad != null && gamepad.buttonSouth.wasPressedThisFrame)))
                RetryRace();
            return;
        }

        UpdateRaceCountdown();
        if (ship == null) return;
        if (orbBoss == null)
            orbBoss = FindAnyObjectByType<OrbBossController>();

        int kmh = Mathf.RoundToInt(ship.TravelSpeed * 7f);
        speedText.text = kmh.ToString();
        unitText.color = ship.IsBoosting ? DemoMaterials.Magenta : ship.IsDrafting ? DemoMaterials.Cyan : DemoMaterials.Amber;

        if (RaceTrack.Instance != null)
        {
            int rank = RaceTrack.Instance.PlayerRank(ship.Distance);
            rankText.text = Ordinal(rank);
            rankCountText.text = "OF " + RaceTrack.Instance.RacerCount.ToString("00");
        }

        int meters = Mathf.Max(0, Mathf.FloorToInt(ship.Distance));
        distanceText.text = meters.ToString("00000") + " M";

        float hull = ship.HullNormalized;
        hullFill.rectTransform.sizeDelta = new Vector2(HullWidth * hull, 12f);
        hullFill.color = Color.Lerp(new Color(1f, 0.28f, 0.38f), new Color(0.45f, 1f, 0.75f), hull);

        hullText.text = ship.IsRepairing ? "REPAIRING  -  GUNS OFFLINE" : "HULL";
        hullText.color = ship.IsRepairing ? new Color(0.45f, 1f, 0.75f) : new Color(1f, 1f, 1f, 0.7f);

        float overdrive = ship.OverdriveNormalized;
        overdriveFill.rectTransform.sizeDelta = new Vector2(HullWidth * overdrive, 12f);
        overdriveFill.color = ship.IsBoosting || ship.BoostReady ? DemoMaterials.Magenta : DemoMaterials.Cyan;
        overdriveLevelText.text = "OVERDRIVE  " + Mathf.RoundToInt(overdrive * 100f) + "%";

        bool powerShotMode = ship.IsPowerShotMode;
        float powerCooldown = ship.PowerShotCooldownNormalized;
        weaponModeText.text = powerShotMode
            ? powerCooldown > 0f ? "[POWER] RECHARGING" : "[POWER] READY"
            : "[RAPID]";
        weaponModeText.color = powerShotMode ? DemoMaterials.Magenta : DemoMaterials.Cyan;
        powerCooldownPanel.SetActive(powerShotMode);
        powerCooldownFill.rectTransform.sizeDelta = new Vector2(220f * (1f - powerCooldown), 10f);
        powerCooldownFill.color = powerCooldown > 0f ? DemoMaterials.Amber : DemoMaterials.Magenta;

        if (orbBossPanel.activeSelf != (orbBoss != null))
            orbBossPanel.SetActive(orbBoss != null);
        if (orbBoss != null)
        {
            float orbHealth = orbBoss.HealthNormalized;
            orbHealthFill.rectTransform.sizeDelta = new Vector2(460f * orbHealth, 12f);
            orbHealthFill.color = orbBoss.IsStunned ? Color.gray : DemoMaterials.Magenta;
            orbBossStatusText.text = orbBoss.IsStunned ? "ORB  -  STUNNED" : "ORB";
            orbBossStatusText.color = orbBoss.IsStunned ? DemoMaterials.Amber : Color.white;
        }

        if (ship.IsBoosting)
        {
            calloutText.text = "OVERDRIVE";
            overdriveMessageTimer = 0f;
        }
        else if (overdriveMessageTimer > 0f)
            overdriveMessageTimer = Mathf.Max(0f, overdriveMessageTimer - Time.unscaledDeltaTime);
        else
            calloutText.text = "";

        calloutText.color = ship.IsBoosting ? DemoMaterials.Magenta : DemoMaterials.Cyan;
        float pulse = 1f + Mathf.Sin(Time.unscaledTime * 16f) * 0.05f;
        calloutText.rectTransform.localScale = ship.IsBoosting ? Vector3.one * pulse : Vector3.one;

        if (RaceTrack.Instance != null)
            stageText.text = RaceTrack.Instance.LapNumber(ship.Distance).ToString("00")
                + " / " + RaceTrack.Instance.TotalLapCount.ToString("00");

        hintTimer -= Time.deltaTime;
        Color hint = hintText.color;
        hint.a = Mathf.Clamp01(hintTimer) * 0.75f;
        hintText.color = hint;

        flashAlpha = Mathf.MoveTowards(flashAlpha, 0f, Time.deltaTime * 0.8f);
        flash.color = new Color(1f, 0.15f, 0.35f, flashAlpha);

        float lineAlpha = Mathf.Clamp01((ship.Speed01 - 0.35f) / 0.6f);
        if (ship.IsDrafting) lineAlpha = Mathf.Max(lineAlpha, 0.55f);
        if (ship.IsBoosting) lineAlpha = 0.9f;
        float lineLength = Mathf.Lerp(70f, 210f, ship.Speed01);
        for (int i = 0; i < speedLines.Length; i++)
        {
            speedLines[i].sizeDelta = new Vector2(2.5f, lineLength);
            Image image = speedLines[i].GetComponent<Image>();
            Color c = (i % 2 == 0) ? DemoMaterials.Cyan : DemoMaterials.Magenta;
            c.a = lineAlpha * 0.55f;
            image.color = c;
        }

        if (orbWarningPanel.gameObject.activeSelf)
        {
            float warningPulse = 0.72f + Mathf.PingPong(Time.unscaledTime * 1.8f, 0.28f);
            Color color = DemoMaterials.Magenta;
            color.a = warningPulse;
            orbWarningPanel.color = color;
        }
    }

    void ShowEndOverlay(bool completed)
    {
        List<RaceTrack.RacerStanding> standings = RaceTrack.Instance != null
            ? RaceTrack.Instance.GetRaceStandings()
            : new List<RaceTrack.RacerStanding>();
        int playerPlace = 1;
        for (int i = 0; i < standings.Count; i++)
        {
            if (standings[i].IsPlayer)
            {
                playerPlace = i + 1;
                break;
            }
        }

        endTitle.text = completed
            ? playerPlace == 1 ? "YOU WON!" : "YOU LOST"
            : "RACE OVER";
        endTitle.color = completed && playerPlace == 1 ? DemoMaterials.Cyan : DemoMaterials.Magenta;
        endSubtitle.text = completed
            ? "FINISHED " + Ordinal(playerPlace) + " OF " + standings.Count
            : "YOU WERE IN " + Ordinal(playerPlace) + " OF " + standings.Count + " WHEN DESTROYED";
        if (completed)
        {
            bool newBest = RaceRecords.Submit(GameSettings.Difficulty, raceTime);
            endSubtitle.text += "\nTIME " + RaceRecords.Format(raceTime) + (newBest ? "  NEW BEST!" : "");
        }
        retryLabel.text = completed ? "RACE AGAIN" : "TRY AGAIN";
        BuildStandings(standings);
        endOverlay.SetActive(true);
        if (radio != null) radio.PlayEnding(completed, playerPlace);
        Time.timeScale = 0f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(retryButton.gameObject);
    }

    void RetryRace()
    {
        if (retrying) return;
        retrying = true;
        GameFlow.RestartRace();
    }

    void ReturnToMenu()
    {
        if (retrying) return;
        retrying = true;
        GameFlow.ReturnToMainMenu();
    }

    void OpenPauseSettings()
    {
        GameObject selected = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
        GameMenu.Open(MenuPages.Settings(), uiFont, () =>
        {
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(selected);
        });
    }

    void PauseGame()
    {
        pauseOverlay.SetActive(true);
        pauseOverlay.transform.SetAsLastSibling();
        Time.timeScale = 0f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(pauseOverlay.GetComponentInChildren<Button>().gameObject);
    }

    void ResumeGame()
    {
        pauseOverlay.SetActive(false);
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.Confined;
        Cursor.visible = false;
        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(null);
    }

    void UpdateRaceCountdown(){
        if (RaceStarted){
            if (ship != null && !ship.IsRaceFinished)
            {
                raceTime += Time.deltaTime;
                timeText.text = "TIME " + RaceRecords.Format(raceTime);
            }
            if (goMessageTimer > 0f)
            {
                goMessageTimer -= Time.deltaTime;
                if (goMessageTimer <= 0f)
                    countdownText.gameObject.SetActive(false);
            }
            return;
        }

        countdownRemaining -= Time.deltaTime;

        if (countdownRemaining > 0f){
            int countdownNumber = Mathf.CeilToInt(countdownRemaining);
            countdownText.text = countdownNumber.ToString();

            if (countdownNumber != lastCountdownNumber){
                lastCountdownNumber = countdownNumber;

                if (countdownSound != null)
                    countdownAudio.PlayOneShot(countdownSound);
            }

            return;
        }

    RaceStarted = true;
    countdownText.text = "GO!";
    goMessageTimer = 0.75f;

    if (raceStartSound != null)
        countdownAudio.PlayOneShot(raceStartSound);
}

    void Build(Font font)
    {
        GameObject canvasGo = new GameObject("RaceOverlay");
        canvasGo.transform.SetParent(transform, false);
        Canvas canvas = canvasGo.AddComponent<Canvas>();
        hudCanvas = canvas;
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 20;
        canvasGo.AddComponent<GraphicRaycaster>();
        CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        // Built first so the rest of the HUD draws over the name tags.
        nameTagRoot = new GameObject("NameTags", typeof(RectTransform)).transform;
        nameTagRoot.SetParent(canvasGo.transform, false);

        CreateText(canvasGo.transform, font, "G A L A C T I C A   O V E R D R I V E   6172", 26, TextAnchor.UpperCenter,
            new Vector2(0.5f, 1f), new Vector2(0f, -28f), new Vector2(900f, 36f), DemoMaterials.Cyan, out _);

        Image rankPanel = MakeImage(canvasGo.transform, new Color(0.025f, 0.035f, 0.085f, 0.92f));
        RectTransform rankPanelRect = rankPanel.rectTransform;
        rankPanelRect.anchorMin = new Vector2(0f, 1f);
        rankPanelRect.anchorMax = new Vector2(0f, 1f);
        rankPanelRect.pivot = new Vector2(0f, 1f);
        rankPanelRect.anchoredPosition = new Vector2(32f, -96f);
        rankPanelRect.sizeDelta = new Vector2(240f, 224f);
        ArcadePanel.Style(rankPanel, DemoMaterials.Cyan);

        MakeText(canvasGo.transform, font, "LAP", 16, TextAnchor.UpperLeft,
            new Vector2(0f, 1f), new Vector2(50f, -108f), new Vector2(200f, 24f), Color.white);
        stageText = MakeText(canvasGo.transform, font, "01 / 03", 36, TextAnchor.UpperLeft,
            new Vector2(0f, 1f), new Vector2(50f, -128f), new Vector2(200f, 54f), DemoMaterials.Amber);

        MakeText(canvasGo.transform, font, "RACE POSITION", 16, TextAnchor.UpperLeft,
            new Vector2(0f, 1f), new Vector2(50f, -184f), new Vector2(200f, 24f), Color.white);
        rankText = MakeText(canvasGo.transform, font, "1ST", 42, TextAnchor.UpperLeft,
            new Vector2(0f, 1f), new Vector2(50f, -202f), new Vector2(200f, 48f), DemoMaterials.Amber);
        rankCountText = MakeText(canvasGo.transform, font, "OF 05", 18, TextAnchor.UpperLeft,
            new Vector2(0f, 1f), new Vector2(50f, -250f), new Vector2(200f, 24f), new Color(0.85f, 0.93f, 1f));

        timeText = MakeText(canvasGo.transform, font, "TIME 0:00.00", 22, TextAnchor.UpperLeft,
            new Vector2(0f, 1f), new Vector2(50f, -332f), new Vector2(300f, 30f), Color.white);
        timeText.horizontalOverflow = HorizontalWrapMode.Overflow;

        speedText = MakeText(canvasGo.transform, font, "0", 78, TextAnchor.LowerRight,
            new Vector2(1f, 0f), new Vector2(-48f, 78f), new Vector2(320f, 90f), DemoMaterials.Amber);
        unitText = MakeText(canvasGo.transform, font, "KM/H", 18, TextAnchor.LowerRight,
            new Vector2(1f, 0f), new Vector2(-52f, 46f), new Vector2(160f, 24f), DemoMaterials.Amber);

        distanceText = MakeText(canvasGo.transform, font, "00000 M", 26, TextAnchor.LowerCenter,
            new Vector2(0.5f, 0f), new Vector2(0f, 36f), new Vector2(260f, 36f), Color.white);

        hullText = MakeText(canvasGo.transform, font, "HULL", 16, TextAnchor.LowerLeft,
            new Vector2(0f, 0f), new Vector2(48f, 74f), new Vector2(320f, 22f), new Color(1f, 1f, 1f, 0.7f));

        Image hullBg = MakeImage(canvasGo.transform, new Color(1f, 1f, 1f, 0.12f));
        RectTransform hullBgRect = hullBg.rectTransform;
        hullBgRect.anchorMin = new Vector2(0f, 0f);
        hullBgRect.anchorMax = new Vector2(0f, 0f);
        hullBgRect.pivot = new Vector2(0f, 0f);
        hullBgRect.anchoredPosition = new Vector2(48f, 48f);
        hullBgRect.sizeDelta = new Vector2(HullWidth, 12f);

        hullFill = MakeImage(hullBg.transform, new Color(0.45f, 1f, 0.75f));
        hullFill.rectTransform.anchorMin = new Vector2(0f, 0f);
        hullFill.rectTransform.anchorMax = new Vector2(0f, 0f);
        hullFill.rectTransform.pivot = new Vector2(0f, 0f);
        hullFill.rectTransform.anchoredPosition = Vector2.zero;
        hullFill.rectTransform.sizeDelta = new Vector2(HullWidth, 12f);

        overdriveLevelText = MakeText(canvasGo.transform, font, "OVERDRIVE  0%", 16, TextAnchor.LowerLeft,
            new Vector2(0f, 0f), new Vector2(48f, 122f), new Vector2(220f, 22f), DemoMaterials.Cyan);
        Image overdriveBg = MakeImage(canvasGo.transform, new Color(1f, 1f, 1f, 0.12f));
        RectTransform overdriveBgRect = overdriveBg.rectTransform;
        overdriveBgRect.anchorMin = new Vector2(0f, 0f);
        overdriveBgRect.anchorMax = new Vector2(0f, 0f);
        overdriveBgRect.pivot = new Vector2(0f, 0f);
        overdriveBgRect.anchoredPosition = new Vector2(48f, 98f);
        overdriveBgRect.sizeDelta = new Vector2(HullWidth, 12f);

        overdriveFill = MakeImage(overdriveBg.transform, DemoMaterials.Cyan);
        overdriveFill.rectTransform.anchorMin = new Vector2(0f, 0f);
        overdriveFill.rectTransform.anchorMax = new Vector2(0f, 0f);
        overdriveFill.rectTransform.pivot = new Vector2(0f, 0f);
        overdriveFill.rectTransform.anchoredPosition = Vector2.zero;
        overdriveFill.rectTransform.sizeDelta = new Vector2(0f, 12f);

        weaponModeText = MakeText(canvasGo.transform, font, "[RAPID]", 17, TextAnchor.LowerRight,
            new Vector2(1f, 0f), new Vector2(-48f, 210f), new Vector2(300f, 24f), DemoMaterials.Cyan);
        powerCooldownPanel = new GameObject("PowerShotCooldown");
        powerCooldownPanel.transform.SetParent(canvasGo.transform, false);
        RectTransform powerCooldownPanelRect = powerCooldownPanel.AddComponent<RectTransform>();
        powerCooldownPanelRect.anchorMin = new Vector2(1f, 0f);
        powerCooldownPanelRect.anchorMax = new Vector2(1f, 0f);
        powerCooldownPanelRect.pivot = new Vector2(1f, 0f);
        powerCooldownPanelRect.anchoredPosition = new Vector2(-48f, 184f);
        powerCooldownPanelRect.sizeDelta = new Vector2(220f, 10f);

        Image powerCooldownBackground = MakeImage(powerCooldownPanel.transform, new Color(1f, 1f, 1f, 0.16f));
        RectTransform powerCooldownBackgroundRect = powerCooldownBackground.rectTransform;
        powerCooldownBackgroundRect.anchorMin = Vector2.zero;
        powerCooldownBackgroundRect.anchorMax = Vector2.one;
        powerCooldownBackgroundRect.offsetMin = Vector2.zero;
        powerCooldownBackgroundRect.offsetMax = Vector2.zero;

        powerCooldownFill = MakeImage(powerCooldownPanel.transform, DemoMaterials.Magenta);
        powerCooldownFill.rectTransform.anchorMin = new Vector2(0f, 0f);
        powerCooldownFill.rectTransform.anchorMax = new Vector2(0f, 0f);
        powerCooldownFill.rectTransform.pivot = new Vector2(0f, 0f);
        powerCooldownFill.rectTransform.anchoredPosition = Vector2.zero;
        powerCooldownFill.rectTransform.sizeDelta = new Vector2(220f, 10f);
        powerCooldownPanel.SetActive(false);

        orbBossPanel = new GameObject("OrbBossHealth");
        orbBossPanel.transform.SetParent(canvasGo.transform, false);
        RectTransform orbPanelRect = orbBossPanel.AddComponent<RectTransform>();
        orbPanelRect.anchorMin = new Vector2(0.5f, 1f);
        orbPanelRect.anchorMax = new Vector2(0.5f, 1f);
        orbPanelRect.pivot = new Vector2(0.5f, 1f);
        orbPanelRect.anchoredPosition = new Vector2(0f, -82f);
        orbPanelRect.sizeDelta = new Vector2(500f, 44f);

        orbBossStatusText = MakeText(orbBossPanel.transform, font, "ORB", 16, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 1f), new Vector2(0f, -2f), new Vector2(480f, 22f), Color.white);

        Image orbHealthBg = MakeImage(orbBossPanel.transform, new Color(1f, 1f, 1f, 0.16f));
        RectTransform orbHealthBgRect = orbHealthBg.rectTransform;
        orbHealthBgRect.anchorMin = new Vector2(0.5f, 0f);
        orbHealthBgRect.anchorMax = new Vector2(0.5f, 0f);
        orbHealthBgRect.pivot = new Vector2(0.5f, 0f);
        orbHealthBgRect.anchoredPosition = new Vector2(0f, 4f);
        orbHealthBgRect.sizeDelta = new Vector2(460f, 12f);

        orbHealthFill = MakeImage(orbHealthBg.transform, DemoMaterials.Magenta);
        orbHealthFill.rectTransform.anchorMin = new Vector2(0f, 0f);
        orbHealthFill.rectTransform.anchorMax = new Vector2(0f, 0f);
        orbHealthFill.rectTransform.pivot = new Vector2(0f, 0f);
        orbHealthFill.rectTransform.anchoredPosition = Vector2.zero;
        orbHealthFill.rectTransform.sizeDelta = new Vector2(460f, 12f);
        orbBossPanel.SetActive(false);

        calloutText = MakeText(canvasGo.transform, font, "", 26, TextAnchor.LowerLeft,
            new Vector2(0f, 0f), new Vector2(48f, 150f), new Vector2(340f, 38f), DemoMaterials.Cyan);

        hintText = MakeText(canvasGo.transform, font,
            "A D  STEER    W S  SPEED    SHIFT  DRIFT    MOUSE  AIM    CLICK / CTRL  FIRE                RMB / TAB / LB  WEAPON MODE    HOLD WHEEL  REPAIR    SPACE  OVERDRIVE    ESC  MENU",
                        15, TextAnchor.LowerCenter, new Vector2(0.5f, 0f), new Vector2(0f, 96f), new Vector2(1700f, 24f),
            new Color(1f, 1f, 1f, 0.75f));
        RetroFont.UseBody(hintText, 15);

        flash = MakeImage(canvasGo.transform, new Color(1f, 0.15f, 0.35f, 0f));
        RectTransform flashRect = flash.rectTransform;
        flashRect.anchorMin = Vector2.zero;
        flashRect.anchorMax = Vector2.one;
        flashRect.offsetMin = Vector2.zero;
        flashRect.offsetMax = Vector2.zero;

        speedLines = new RectTransform[12];
        for (int i = 0; i < speedLines.Length; i++)
        {
            Image line = MakeImage(canvasGo.transform, new Color(1f, 1f, 1f, 0f));
            RectTransform rect = line.rectTransform;
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0f);
            float angle = (i / (float)speedLines.Length) * 360f + 8f;
            float radius = 430f;
            rect.anchoredPosition = new Vector2(Mathf.Sin(angle * Mathf.Deg2Rad), Mathf.Cos(angle * Mathf.Deg2Rad)) * radius;
            rect.localRotation = Quaternion.Euler(0f, 0f, -angle);
            rect.sizeDelta = new Vector2(2.5f, 120f);
            speedLines[i] = rect;
        }

        BuildOrbWarning(canvasGo.transform, font);
        BuildPauseOverlay(canvasGo.transform, font);
        BuildEndOverlay(canvasGo.transform, font);

        countdownText = MakeText(canvasGo.transform, font, "3", 96, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 0.5f), new Vector2(0f, 70f), new Vector2(500f, 140f), DemoMaterials.Amber);
    }

    void BuildOrbWarning(Transform parent, Font font)
    {
        orbWarningPanel = MakeImage(parent, DemoMaterials.Magenta);
        RectTransform panelRect = orbWarningPanel.rectTransform;
        panelRect.anchorMin = new Vector2(0.5f, 1f);
        panelRect.anchorMax = new Vector2(0.5f, 1f);
        panelRect.pivot = new Vector2(0.5f, 1f);
        panelRect.anchoredPosition = new Vector2(0f, -138f);
        panelRect.sizeDelta = new Vector2(420f, 48f);
        ArcadePanel.Style(orbWarningPanel, DemoMaterials.Amber, true);
        orbWarningText = MakeText(orbWarningPanel.transform, font, "ORB TARGETING CENTER LANE", 22,
            TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), Vector2.zero,
            new Vector2(400f, 44f), Color.white);
        orbWarningPanel.gameObject.SetActive(false);
    }

    void BuildEndOverlay(Transform parent, Font font)
    {
        endOverlay = new GameObject("RaceEndOverlay");
        endOverlay.transform.SetParent(parent, false);
        Image backdrop = endOverlay.AddComponent<Image>();
        backdrop.color = new Color(0.015f, 0.02f, 0.06f, 0.86f);
        RectTransform backdropRect = backdrop.rectTransform;
        backdropRect.anchorMin = Vector2.zero;
        backdropRect.anchorMax = Vector2.one;
        backdropRect.offsetMin = Vector2.zero;
        backdropRect.offsetMax = Vector2.zero;

        Image panel = MakeImage(endOverlay.transform, new Color(0.035f, 0.055f, 0.12f, 0.98f));
        RectTransform panelRect = panel.rectTransform;
        panelRect.anchorMin = new Vector2(0.5f, 0.5f);
        panelRect.anchorMax = new Vector2(0.5f, 0.5f);
        panelRect.pivot = new Vector2(0.5f, 0.5f);
        panelRect.anchoredPosition = Vector2.zero;
        panelRect.sizeDelta = new Vector2(820f, 560f);
        ArcadePanel.Style(panel, DemoMaterials.Cyan);

        endTitle = MakeText(panel.transform, font, "RACE OVER", 48, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 1f), new Vector2(0f, -48f), new Vector2(740f, 68f), DemoMaterials.Cyan);
        endSubtitle = MakeText(panel.transform, font, "", 22, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 1f), new Vector2(0f, -112f), new Vector2(740f, 38f), Color.white);

        MakeText(panel.transform, font, "FINAL STANDINGS", 20, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 1f), new Vector2(0f, -158f), new Vector2(700f, 32f), DemoMaterials.Amber);
        MakeText(panel.transform, font, "POS", 15, TextAnchor.MiddleLeft,
            new Vector2(0.5f, 1f), new Vector2(-335f, -184f), new Vector2(60f, 24f), Color.white);
        MakeText(panel.transform, font, "RACER", 15, TextAnchor.MiddleLeft,
            new Vector2(0.5f, 1f), new Vector2(-255f, -184f), new Vector2(380f, 24f), Color.white);
        MakeText(panel.transform, font, "DISTANCE", 15, TextAnchor.MiddleRight,
            new Vector2(0.5f, 1f), new Vector2(335f, -184f), new Vector2(180f, 24f), Color.white);
        GameObject standingsObject = new GameObject("Standings", typeof(RectTransform));
        standingsContainer = standingsObject.GetComponent<RectTransform>();
        standingsContainer.SetParent(panel.transform, false);
        standingsContainer.anchorMin = new Vector2(0.5f, 1f);
        standingsContainer.anchorMax = new Vector2(0.5f, 1f);
        standingsContainer.pivot = new Vector2(0.5f, 1f);
        standingsContainer.anchoredPosition = new Vector2(0f, -210f);
        standingsContainer.sizeDelta = new Vector2(720f, 220f);

        GameObject buttonObject = new GameObject("RetryButton");
        buttonObject.transform.SetParent(panel.transform, false);
        Image buttonImage = buttonObject.AddComponent<Image>();
        buttonImage.color = Color.white;
        ArcadePanel.Style(buttonImage, DemoMaterials.Magenta, true);
        retryButton = buttonObject.AddComponent<Button>();
        retryButton.targetGraphic = buttonImage;
        HighlightSelection(retryButton);
        retryButton.onClick.AddListener(GameAudio.Click);
        retryButton.onClick.AddListener(RetryRace);
        retryButton.navigation = new Navigation { mode = Navigation.Mode.Automatic };

        RectTransform buttonRect = buttonObject.GetComponent<RectTransform>();
        buttonRect.anchorMin = new Vector2(0.5f, 0f);
        buttonRect.anchorMax = new Vector2(0.5f, 0f);
        buttonRect.pivot = new Vector2(0.5f, 0f);
        buttonRect.anchoredPosition = new Vector2(-170f, 24f);
        buttonRect.sizeDelta = new Vector2(300f, 68f);

        retryLabel = MakeText(buttonObject.transform, font, "TRY AGAIN", 25, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(280f, 60f), Color.white);

        CreatePauseButton(panel.transform, font, "MAIN MENU", new Vector2(170f, -222f), ReturnToMenu);
        endMenuButton = panel.transform.Find("MAIN MENUButton").gameObject;
        endOverlay.SetActive(false);

        if (EventSystem.current == null)
        {
            GameObject eventSystem = new GameObject("EventSystem");
            eventSystem.AddComponent<EventSystem>();
            eventSystem.AddComponent<InputSystemUIInputModule>();
        }
    }

    void BuildPauseOverlay(Transform parent, Font font)
    {
        pauseOverlay = new GameObject("PauseOverlay");
        pauseOverlay.transform.SetParent(parent, false);
        Image backdrop = pauseOverlay.AddComponent<Image>();
        backdrop.color = new Color(0.015f, 0.02f, 0.06f, 0.82f);
        backdrop.raycastTarget = true;
        RectTransform backdropRect = backdrop.rectTransform;
        backdropRect.anchorMin = Vector2.zero;
        backdropRect.anchorMax = Vector2.one;
        backdropRect.offsetMin = Vector2.zero;
        backdropRect.offsetMax = Vector2.zero;

        Image panel = MakeImage(pauseOverlay.transform, new Color(0.035f, 0.055f, 0.12f, 0.98f));
        panel.raycastTarget = true;
        RectTransform panelRect = panel.rectTransform;
        panelRect.anchorMin = new Vector2(0.5f, 0.5f);
        panelRect.anchorMax = new Vector2(0.5f, 0.5f);
        panelRect.pivot = new Vector2(0.5f, 0.5f);
        panelRect.anchoredPosition = Vector2.zero;
        panelRect.sizeDelta = new Vector2(480f, 560f);
        ArcadePanel.Style(panel, DemoMaterials.Cyan);

        Text title = MakeText(panel.transform, font, "PAUSED", 44, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 1f), new Vector2(0f, -42f), new Vector2(420f, 64f), DemoMaterials.Cyan);

        CreatePauseButton(panel.transform, font, "RESUME", new Vector2(0f, 130f), ResumeGame);
        CreatePauseButton(panel.transform, font, "RESTART", new Vector2(0f, 50f), RetryRace);
        CreatePauseButton(panel.transform, font, "SETTINGS", new Vector2(0f, -30f), OpenPauseSettings);
        CreatePauseButton(panel.transform, font, "MAIN MENU", new Vector2(0f, -110f), ReturnToMenu);
        CreatePauseButton(panel.transform, font, "QUIT", new Vector2(0f, -190f), GameFlow.Quit);
        pauseOverlay.SetActive(false);
    }

    void CreatePauseButton(Transform parent, Font font, string label, Vector2 position,
        UnityEngine.Events.UnityAction onClick)
    {
        GameObject buttonObject = new GameObject(label + "Button");
        buttonObject.transform.SetParent(parent, false);
        Image image = buttonObject.AddComponent<Image>();
        image.color = Color.white;
        ArcadePanel.Style(image, DemoMaterials.Magenta, true);
        Button button = buttonObject.AddComponent<Button>();
        button.targetGraphic = image;
        HighlightSelection(button);
        button.navigation = new Navigation { mode = Navigation.Mode.Automatic };
        button.onClick.AddListener(GameAudio.Click);
        button.onClick.AddListener(onClick);

        RectTransform buttonRect = buttonObject.GetComponent<RectTransform>();
        buttonRect.anchorMin = new Vector2(0.5f, 0.5f);
        buttonRect.anchorMax = new Vector2(0.5f, 0.5f);
        buttonRect.pivot = new Vector2(0.5f, 0.5f);
        buttonRect.anchoredPosition = position;
        buttonRect.sizeDelta = new Vector2(300f, 64f);

        MakeText(buttonObject.transform, font, label, 24, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(280f, 58f), Color.white);
    }

    // Dim unselected buttons so keyboard and gamepad players can see where they are.
    static void HighlightSelection(Button button)
    {
        ColorBlock colors = button.colors;
        colors.normalColor = new Color(0.09f, 0.1f, 0.2f);
        colors.highlightedColor = new Color(0.38f, 0.17f, 0.38f);
        colors.selectedColor = colors.highlightedColor;
        colors.pressedColor = new Color(0.12f, 0.42f, 0.48f);
        button.colors = colors;
    }

    void BuildStandings(List<RaceTrack.RacerStanding> standings)
    {
        for (int i = 0; i < standingRows.Count; i++)
            Destroy(standingRows[i]);
        standingRows.Clear();

        for (int i = 0; i < standings.Count; i++)
        {
            RaceTrack.RacerStanding standing = standings[i];
            GameObject row = new GameObject("StandingRow", typeof(RectTransform), typeof(Image));
            row.transform.SetParent(standingsContainer, false);
            standingRows.Add(row);

            RectTransform rowRect = row.GetComponent<RectTransform>();
            rowRect.anchorMin = new Vector2(0f, 1f);
            rowRect.anchorMax = new Vector2(1f, 1f);
            rowRect.pivot = new Vector2(0.5f, 1f);
            rowRect.anchoredPosition = new Vector2(0f, -i * 40f);
            rowRect.sizeDelta = new Vector2(0f, 34f);

            Image rowBackground = row.GetComponent<Image>();
            rowBackground.color = standing.IsPlayer
                ? new Color(0.15f, 0.38f, 0.52f, 0.9f)
                : new Color(1f, 1f, 1f, i % 2 == 0 ? 0.08f : 0.03f);
            rowBackground.raycastTarget = false;

            Color textColor = standing.IsPlayer ? DemoMaterials.Cyan : Color.white;
            MakeText(row.transform, uiFont, (i + 1).ToString("00"), 20, TextAnchor.MiddleLeft,
                new Vector2(0f, 0.5f), new Vector2(18f, 0f), new Vector2(60f, 32f), textColor);
            MakeText(row.transform, uiFont, standing.Name, 20, TextAnchor.MiddleLeft,
                new Vector2(0f, 0.5f), new Vector2(92f, 0f), new Vector2(380f, 32f), textColor);
            MakeText(row.transform, uiFont, Mathf.FloorToInt(standing.Distance).ToString("N0") + " M",
                20, TextAnchor.MiddleRight, new Vector2(1f, 0.5f), new Vector2(-18f, 0f),
                new Vector2(180f, 32f), textColor);
        }
    }

    static void CreateText(Transform parent, Font font, string content, int size, TextAnchor align, Vector2 anchor, Vector2 pos, Vector2 sizeDelta, Color color, out Text text)
    {
        text = MakeText(parent, font, content, size, align, anchor, pos, sizeDelta, color);
    }

    static string Ordinal(int place)
    {
        int lastTwoDigits = place % 100;
        if (lastTwoDigits >= 11 && lastTwoDigits <= 13)
            return place + "TH";

        switch (place % 10)
        {
            case 1: return place + "ST";
            case 2: return place + "ND";
            case 3: return place + "RD";
            default: return place + "TH";
        }
    }

    static Text MakeText(Transform parent, Font font, string content, int size, TextAnchor align, Vector2 anchor, Vector2 pos, Vector2 sizeDelta, Color color)
    {
        GameObject go = new GameObject("Label");
        go.transform.SetParent(parent, false);
        Text text = go.AddComponent<Text>();
        text.font = font;
        text.text = content;
        text.fontSize = RetroFont.ArcadeSize(size);
        text.alignment = align;
        text.color = color;
        text.raycastTarget = false;
        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        RectTransform rect = text.rectTransform;
        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.pivot = anchor;
        rect.anchoredPosition = pos;
        rect.sizeDelta = sizeDelta;
        return text;
    }

    static Image MakeImage(Transform parent, Color color)
    {
        GameObject go = new GameObject("Image");
        go.transform.SetParent(parent, false);
        Image image = go.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    static Font LoadFont()
    {
        return RetroFont.Arcade;
    }
}
