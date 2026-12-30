using System;
using UnityEngine;
using UnityEngine.UI;
using Random = UnityEngine.Random;
using UnityEngine.InputSystem;

/// <summary>
/// The title screen and the story crawl.
/// </summary>
public class IntroSequence : MonoBehaviour
{
    public static bool IsPlaying { get; private set; }
    Action onDone;

    const float CrawlSpeed = 110f;
    const float InputDelay = 0.3f;
    const string Story =
        "GALACTICA OVERDRIVE 6172\n\n" +
        "It is the year 6172.\n\n" +
        "For 2,073 years, Finlandia and the Hwan Empire fought a war with no winner. When the Yakutsk Treaty banned the fighting on Earth, the war did not end. It moved into space, where there were no rules and nothing to stop it.\n\n" +
        "Those days are over. Now the Universal Security Council patrols every lane, and the wreckage of the war is a graveyard no one is allowed to enter.\n\n" +
        "But legends do not stay buried. Somewhere beyond the checkpoints lies Captain Cyborg's Treasure, guarded by the ORB, his ever-watching eye.\n\n" +
        "Two smugglers who once fought on opposite sides now share a single car and a single promise: to bring something back for the people the war left behind.\n\n" +
        "Tonight, they race for it.";

    RectTransform canvasRect;
    GameObject titleGroup;
    Text prompt;
    Text crawl;
    CrawlPerspective perspective;
    float inputTimer = InputDelay;

    // Statics survive between Play sessions when domain reload is disabled.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        IsPlaying = false;
    }

    public static void ShowTitle(Font font, Action done)
    {
        Create(font, done);
    }

    public static void ShowStory(Font font, Action done)
    {
        Create(font, done).StartCrawl();
    }

    static IntroSequence Create(Font font, Action done)
    {
        IsPlaying = true;
        IntroSequence intro = new GameObject("IntroSequence").AddComponent<IntroSequence>();
        intro.onDone = done;
        intro.Build(font);
        return intro;
    }

    void StartCrawl()
    {
        titleGroup.SetActive(false);
        crawl.gameObject.SetActive(true);
        inputTimer = InputDelay;
    }

    void Build(Font font)
    {
        Canvas canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;
        CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        canvasRect = (RectTransform)transform;

        Image backdrop = MakeImage(transform, new Color(0.01f, 0.01f, 0.04f, 1f));
        backdrop.rectTransform.anchorMin = Vector2.zero;
        backdrop.rectTransform.anchorMax = Vector2.one;
        backdrop.rectTransform.offsetMin = Vector2.zero;
        backdrop.rectTransform.offsetMax = Vector2.zero;

        for (int i = 0; i < 140; i++)
        {
            Image star = MakeImage(transform, new Color(1f, 1f, 1f, Random.Range(0.2f, 0.8f)));
            Vector2 point = new Vector2(Random.value, Random.value);
            star.rectTransform.anchorMin = point;
            star.rectTransform.anchorMax = point;
            star.rectTransform.sizeDelta = Vector2.one * Random.Range(2f, 4f);
        }

        titleGroup = new GameObject("Title", typeof(RectTransform));
        titleGroup.transform.SetParent(transform, false);
        Text title = MakeText(titleGroup.transform, font, "GALACTICA\nOVERDRIVE", 130, new Vector2(0f, 130f), DemoMaterials.Cyan);
        title.lineSpacing = 1.25f;
        MakeText(titleGroup.transform, font, "6 1 7 2", 70, new Vector2(0f, -100f), DemoMaterials.Magenta);
        prompt = MakeText(titleGroup.transform, font, "PRESS ENTER TO START", 34, new Vector2(0f, -320f), DemoMaterials.Amber);

        crawl = MakeText(transform, font, Story, 58, Vector2.zero, DemoMaterials.Amber);
        RetroFont.UseBody(crawl, 58);
        crawl.horizontalOverflow = HorizontalWrapMode.Wrap;
        RectTransform rect = crawl.rectTransform;
        rect.anchorMin = new Vector2(0.5f, 0f);
        rect.anchorMax = new Vector2(0.5f, 0f);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.sizeDelta = new Vector2(1500f, 100f);
        rect.anchoredPosition = new Vector2(0f, 120f);
        perspective = crawl.gameObject.AddComponent<CrawlPerspective>();
        crawl.gameObject.SetActive(false);

        Text skip = MakeText(transform, font, "ENTER / SPACE / CLICK  TO CONTINUE", 18, Vector2.zero,
            new Color(1f, 1f, 1f, 0.5f));
        skip.rectTransform.anchorMin = new Vector2(1f, 0f);
        skip.rectTransform.anchorMax = new Vector2(1f, 0f);
        skip.rectTransform.pivot = new Vector2(1f, 0f);
        skip.rectTransform.sizeDelta = new Vector2(600f, 30f);
        skip.rectTransform.anchoredPosition = new Vector2(-24f, 16f);
    }

    void Update()
    {
        inputTimer -= Time.unscaledDeltaTime;
        bool advance = inputTimer <= 0f && AdvancePressed();

        if (titleGroup.activeSelf)
        {
            prompt.enabled = Mathf.Repeat(Time.unscaledTime, 1f) < 0.65f;
            if (advance) Finish();
            return;
        }

        RectTransform rect = crawl.rectTransform;
        rect.anchoredPosition += Vector2.up * (CrawlSpeed * Time.unscaledDeltaTime);
        perspective.ScreenHeight = canvasRect.rect.height;
        crawl.SetVerticesDirty();

        float lastLine = rect.anchoredPosition.y - crawl.preferredHeight;
        if (advance || lastLine > canvasRect.rect.height * 1.9f)
            Finish();
    }

    static bool AdvancePressed()
    {
        Keyboard kb = Keyboard.current;
        Mouse mouse = Mouse.current;
        Gamepad pad = Gamepad.current;
        return (kb != null && (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame
                || kb.spaceKey.wasPressedThisFrame || kb.escapeKey.wasPressedThisFrame))
            || (mouse != null && mouse.leftButton.wasPressedThisFrame)
            || (pad != null && (pad.buttonSouth.wasPressedThisFrame || pad.startButton.wasPressedThisFrame));
    }

    void Finish()
    {
        IsPlaying = false;
        Destroy(gameObject);
        onDone?.Invoke();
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

    static Text MakeText(Transform parent, Font font, string content, int size, Vector2 position, Color color)
    {
        GameObject go = new GameObject("Label");
        go.transform.SetParent(parent, false);
        Text text = go.AddComponent<Text>();
        text.font = font;
        text.text = content;
        text.fontSize = RetroFont.ArcadeSize(size);
        text.alignment = TextAnchor.UpperCenter;
        text.color = color;
        text.raycastTarget = false;
        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        text.rectTransform.sizeDelta = new Vector2(1500f, size * 2.5f);
        text.rectTransform.anchoredPosition = position;
        return text;
    }
}

/// <summary>
/// Tilts flat UI text away from the viewer: higher lines get smaller, closer together and fade out.
/// </summary>
public class CrawlPerspective : BaseMeshEffect
{
    public float ScreenHeight = 1080f;

    public override void ModifyMesh(VertexHelper vertices)
    {
        if (!IsActive()) return;

        RectTransform rect = (RectTransform)transform;
        float baseY = rect.anchoredPosition.y;
        UIVertex vertex = default;
        for (int i = 0; i < vertices.currentVertCount; i++)
        {
            vertices.PopulateUIVertex(ref vertex, i);
            float flatY = baseY + vertex.position.y;
            float depth = Mathf.Max(0f, flatY);
            float scale = ScreenHeight / (depth + ScreenHeight);
            float screenY = flatY > 0f ? depth * scale : flatY;

            vertex.position.x *= scale;
            vertex.position.y = screenY - baseY;
            Color32 color = vertex.color;
            color.a = (byte)(color.a * Mathf.InverseLerp(0.66f, 0.5f, screenY / ScreenHeight));
            vertex.color = color;
            vertices.SetUIVertex(vertex, i);
        }
    }
}
