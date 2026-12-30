using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Portrait radio messages during the race and on the end screen.
/// Portraits are by Michele 'Buch' Bucelli (CC-BY 3.0), see README.
/// </summary>
public class RadioChatter : MonoBehaviour
{
    // Cell numbers in the 5 x 2 portrait sheet, counted left to right from the top.
    class Speaker
    {
        public string Name;
        public int Cell;
        public Color Color;
    }

    static readonly Speaker Aino = new Speaker { Name = "AINO", Cell = 3, Color = DemoMaterials.Amber };
    static readonly Speaker SeoMin = new Speaker { Name = "SEO MIN", Cell = 4, Color = Color.white };
    static readonly Speaker Warden = new Speaker { Name = "WARDEN", Cell = 9, Color = new Color(0.3f, 0.45f, 1f) };
    static readonly Speaker Gumiho = new Speaker { Name = "GUMIHO", Cell = 8, Color = new Color(1f, 0.25f, 0.75f) };
    static readonly Speaker Dokkaebi = new Speaker { Name = "DOKKAEBI", Cell = 5, Color = new Color(0.35f, 0.95f, 0.35f) };
    static readonly Speaker Halla = new Speaker { Name = "HALLA", Cell = 2, Color = new Color(0.55f, 0.95f, 1f) };

    const float LineDuration = 3.6f;
    const float TauntCooldown = 15f;
    const float LowHull = 0.35f;

    readonly Queue<(Speaker speaker, string text)> queue = new Queue<(Speaker, string)>();
    GalacticaCoreController ship;
    Canvas canvas;
    RawImage portrait;
    Image speakerAccent;
    Text nameLabel;
    Text lineLabel;
    float lineTimer;
    float tauntTimer = TauntCooldown;
    int lastLap = 1;
    int lastRank;
    bool started;
    bool ended;
    bool warnedLowHull;

    public static RadioChatter Create(Transform parent, Font font)
    {
        RadioChatter radio = new GameObject("RadioChatter").AddComponent<RadioChatter>();
        radio.transform.SetParent(parent, false);
        radio.Build(font);
        return radio;
    }

    void Build(Font font)
    {
        canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 30;
        CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        Image panel = new GameObject("Panel").AddComponent<Image>();
        panel.transform.SetParent(transform, false);
        panel.color = new Color(0.025f, 0.035f, 0.085f, 0.94f);
        panel.raycastTarget = false;
        Place(panel.rectTransform, new Vector2(0f, 0.5f), new Vector2(24f, -20f), new Vector2(460f, 168f));
        speakerAccent = ArcadePanel.Style(panel, DemoMaterials.Cyan);

        portrait = new GameObject("Portrait").AddComponent<RawImage>();
        portrait.transform.SetParent(panel.transform, false);
        portrait.texture = Resources.Load<Texture2D>("Portraits/BuchPortraits");
        portrait.raycastTarget = false;
        Place(portrait.rectTransform, new Vector2(0f, 0.5f), new Vector2(12f, 0f), new Vector2(96f, 144f));

        nameLabel = MakeText(panel.transform, font, 24, new Vector2(122f, -14f), new Vector2(326f, 30f));
        lineLabel = MakeText(panel.transform, font, 21, new Vector2(122f, -50f), new Vector2(326f, 108f));
        RetroFont.UseBody(lineLabel, 21);

        canvas.enabled = false;
    }

    void Update()
    {
        if (GameFlow.Busy) return;

        // Time stops for the pause menu and the end screen; only the ending keeps talking.
        bool paused = Time.timeScale <= 0f && !ended;
        canvas.enabled = !paused && lineTimer > 0f;
        if (paused) return;

        if (!ended) WatchRace();

        lineTimer -= Time.unscaledDeltaTime;
        if (lineTimer > 0f || queue.Count == 0) return;

        (Speaker speaker, string text) = queue.Dequeue();
        Show(speaker, text);
        // The last line of an ending stays on screen.
        lineTimer = ended && queue.Count == 0 ? float.MaxValue : LineDuration;
        canvas.enabled = true;
    }

    void WatchRace()
    {
        if (!RaceHud.RaceStarted || RaceTrack.Instance == null) return;
        if (ship == null) ship = FindAnyObjectByType<GalacticaCoreController>();
        if (ship == null) return;

        int rank = RaceTrack.Instance.PlayerRank(ship.Distance);
        if (!started)
        {
            started = true;
            lastRank = rank;
            Say(Aino, "Engine's warm. I drive, you shoot. Try not to scratch her.");
            Say(SeoMin, "I used to hunt ships like this one.");
            Say(Warden, "Little brother. Pull over, while I'm still asking.");
        }

        int lap = RaceTrack.Instance.LapNumber(ship.Distance);
        if (lap > lastLap)
        {
            lastLap = lap;
            if (lap == 2)
            {
                Say(Halla, "Still in one piece, Aino? The war made better drivers than this.");
                Say(Aino, "The war made a lot of things. Watch me.");
            }
            else
            {
                Say(SeoMin, "Last lap. Whatever my brother says... I'm staying.");
                Say(Aino, "Then hold on.");
            }
        }

        if (!warnedLowHull && ship.HullNormalized < LowHull)
        {
            warnedLowHull = true;
            Say(Aino, "Hull's failing! Hold the wheel button and patch her up!");
        }
        else if (warnedLowHull && ship.HullNormalized > 0.6f)
            warnedLowHull = false;

        tauntTimer -= Time.deltaTime;
        if (rank > lastRank && tauntTimer <= 0f && queue.Count == 0)
            Taunt();
        lastRank = rank;
    }

    // The rival now directly ahead is the one who just passed.
    void Taunt()
    {
        RivalCar passer = null;
        for (int i = 0; i < RivalCar.Active.Count; i++)
        {
            RivalCar rival = RivalCar.Active[i];
            if (rival.Distance >= ship.Distance && (passer == null || rival.Distance < passer.Distance))
                passer = rival;
        }
        if (passer == null) return;

        tauntTimer = TauntCooldown;
        switch (passer.RacerName)
        {
            case "WARDEN": Say(Warden, "You cannot outrun the Council. Or your family."); break;
            case "GUMIHO": Say(Gumiho, "Too slow, darlings. I'll send a postcard from the treasure."); break;
            case "DOKKAEBI": Say(Dokkaebi, "HA! Did that bump hurt? Want another?"); break;
            case "HALLA": Say(Halla, "Clean line, steady hands. You should try it."); break;
        }
    }

    public void PlayEnding(bool completed, int place)
    {
        ended = true;
        queue.Clear();
        lineTimer = 0f;

        if (!completed)
        {
            Say(Warden, "It's over. Cut your engine, brother.");
            Say(SeoMin, "Aino... get up. We are not finished.");
        }
        else if (place == 1)
        {
            Say(Aino, "We did it. The ORB blinked first.");
            Say(SeoMin, "Then the treasure goes to the people the war left behind.");
            Say(Aino, "Partners?");
            Say(SeoMin, "Partners.");
        }
        else
        {
            Say(Aino, "Not tonight.");
            Say(SeoMin, "Then tomorrow night. Together.");
        }
    }

    void Say(Speaker speaker, string text)
    {
        if (GameSettings.Radio) queue.Enqueue((speaker, text));
    }

    void Show(Speaker speaker, string text)
    {
        const int columns = 5;
        const int rows = 2;
        int column = speaker.Cell % columns;
        int rowFromBottom = rows - 1 - speaker.Cell / columns;
        portrait.uvRect = new Rect(column / (float)columns, rowFromBottom / (float)rows, 1f / columns, 1f / rows);
        nameLabel.text = speaker.Name;
        nameLabel.color = speaker.Color;
        speakerAccent.color = speaker.Color;
        lineLabel.text = text;
    }

    static void Place(RectTransform rect, Vector2 anchor, Vector2 position, Vector2 size)
    {
        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.pivot = anchor;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }

    static Text MakeText(Transform parent, Font font, int size, Vector2 position, Vector2 box)
    {
        Text text = new GameObject("Label").AddComponent<Text>();
        text.transform.SetParent(parent, false);
        text.font = font;
        text.fontSize = RetroFont.ArcadeSize(size);
        text.color = Color.white;
        text.raycastTarget = false;
        text.alignment = TextAnchor.UpperLeft;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        Place(text.rectTransform, new Vector2(0f, 1f), position, box);
        return text;
    }
}
