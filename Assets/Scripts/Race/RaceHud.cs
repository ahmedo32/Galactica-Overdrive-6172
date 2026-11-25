using UnityEngine;
using UnityEngine.UI;

public class RaceHud : MonoBehaviour
{
    public static RaceHud Instance { get; private set; }

    GalacticaCoreController ship;
    Text speedText;
    Text unitText;
    Text distanceText;
    Text calloutText;
    Text stageText;
    Text hintText;
    Text rankText;
    Text rankCountText;
    Image hullFill;
    Image flash;
    RectTransform[] speedLines;
    float flashAlpha;
    float hintTimer = 7.5f;
    const float HullWidth = 280f;

    public static void PulseDamage()
    {
        if (Instance != null) Instance.flashAlpha = 0.42f;
    }

    void Awake()
    {
        Instance = this;
    }

    void Start()
    {
        ship = FindAnyObjectByType<GalacticaCoreController>();
        Font font = LoadFont();
        Build(font);
    }

    void Update()
    {
        if (ship == null) return;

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

        if (ship.IsRaceFinished) calloutText.text = "FINISH!";
        else if (ship.IsBoosting) calloutText.text = "BOOST";
        else if (ship.IsDrafting) calloutText.text = "OVERDRIVE";
        else if (!ship.BoostReady) calloutText.text = "BOOST CHARGING";
        else calloutText.text = "";

        calloutText.color = ship.IsBoosting ? DemoMaterials.Magenta : DemoMaterials.Cyan;
        float pulse = 1f + Mathf.Sin(Time.unscaledTime * 16f) * 0.05f;
        calloutText.rectTransform.localScale = (ship.IsDrafting || ship.IsBoosting) ? Vector3.one * pulse : Vector3.one;

        if (RaceTrack.Instance != null)
            stageText.text = "LAP " + RaceTrack.Instance.LapNumber(ship.Distance).ToString("00")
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
    }

    void Build(Font font)
    {
        GameObject canvasGo = new GameObject("RaceOverlay");
        canvasGo.transform.SetParent(transform, false);
        Canvas canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 20;
        CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        CreateText(canvasGo.transform, font, "G A L A C T I C A   O V E R D R I V E", 26, TextAnchor.UpperCenter,
            new Vector2(0.5f, 1f), new Vector2(0f, -28f), new Vector2(900f, 36f), DemoMaterials.Cyan, out _);

        stageText = MakeText(canvasGo.transform, font, "STAGE 01    NEON CAUSEWAY", 22, TextAnchor.UpperCenter,
            new Vector2(0.5f, 1f), new Vector2(0f, -64f), new Vector2(700f, 34f), new Color(1f, 0.8f, 0.9f, 1f));
        stageText.fontStyle = FontStyle.Bold;

        Image rankPanel = MakeImage(canvasGo.transform, new Color(0.02f, 0.04f, 0.1f, 0.86f));
        RectTransform rankPanelRect = rankPanel.rectTransform;
        rankPanelRect.anchorMin = Vector2.one;
        rankPanelRect.anchorMax = Vector2.one;
        rankPanelRect.pivot = Vector2.one;
        rankPanelRect.anchoredPosition = new Vector2(-32f, -96f);
        rankPanelRect.sizeDelta = new Vector2(220f, 132f);

        MakeText(canvasGo.transform, font, "RACE POSITION", 16, TextAnchor.UpperRight,
            Vector2.one, new Vector2(-50f, -108f), new Vector2(184f, 24f), Color.white);
        rankText = MakeText(canvasGo.transform, font, "1ST", 58, TextAnchor.UpperRight,
            Vector2.one, new Vector2(-50f, -128f), new Vector2(184f, 66f), DemoMaterials.Amber);
        rankText.fontStyle = FontStyle.Bold;
        rankCountText = MakeText(canvasGo.transform, font, "OF 05", 20, TextAnchor.UpperRight,
            Vector2.one, new Vector2(-50f, -194f), new Vector2(184f, 28f), new Color(0.85f, 0.93f, 1f));

        speedText = MakeText(canvasGo.transform, font, "0", 78, TextAnchor.LowerRight,
            new Vector2(1f, 0f), new Vector2(-48f, 78f), new Vector2(320f, 90f), DemoMaterials.Amber);
        unitText = MakeText(canvasGo.transform, font, "KM/H", 18, TextAnchor.LowerRight,
            new Vector2(1f, 0f), new Vector2(-52f, 46f), new Vector2(160f, 24f), DemoMaterials.Amber);

        distanceText = MakeText(canvasGo.transform, font, "00000 M", 26, TextAnchor.LowerCenter,
            new Vector2(0.5f, 0f), new Vector2(0f, 36f), new Vector2(260f, 36f), Color.white);
        distanceText.fontStyle = FontStyle.Bold;

        MakeText(canvasGo.transform, font, "HULL", 16, TextAnchor.LowerLeft,
            new Vector2(0f, 0f), new Vector2(48f, 74f), new Vector2(120f, 22f), new Color(1f, 1f, 1f, 0.7f));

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

        calloutText = MakeText(canvasGo.transform, font, "", 42, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 0.5f), new Vector2(0f, -150f), new Vector2(640f, 60f), DemoMaterials.Cyan);

        hintText = MakeText(canvasGo.transform, font,
            "A D  STEER     W S  SPEED     MOUSE  AIM     CLICK  FIRE     RIGHT CLICK  BOOST",
            15, TextAnchor.LowerCenter, new Vector2(0.5f, 0f), new Vector2(0f, 96f), new Vector2(1400f, 24f),
            new Color(1f, 1f, 1f, 0.75f));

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
        text.fontSize = size;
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
        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (font == null) font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        return font;
    }
}
