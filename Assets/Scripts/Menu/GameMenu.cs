using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Draws MenuPages and keeps a back stack. Works with mouse, keyboard and gamepad.
/// </summary>
public class GameMenu : MonoBehaviour
{
    const float InputDelay = 0.2f;
    const float RowSpacing = 76f;

    static GameMenu instance;
    static int closedFrame = -1;

    readonly Stack<MenuPage> pages = new Stack<MenuPage>();
    readonly List<Button> buttons = new List<Button>();
    Font font;
    RectTransform content;
    Action onClosed;
    float shownAt;

    // Stays true for the closing frame so the same key press is not handled twice.
    public static bool IsOpen => instance != null || Time.frameCount == closedFrame;

    /// <param name="closed">Given for menus that Esc may close, such as pause settings.</param>
    public static void Open(MenuPage page, Font uiFont, Action closed = null)
    {
        if (instance == null)
        {
            instance = new GameObject("GameMenu").AddComponent<GameMenu>();
            instance.Build(uiFont);
        }
        instance.onClosed = closed;
        instance.pages.Clear();
        Push(page);
    }

    public static void Push(MenuPage page)
    {
        instance.pages.Push(page);
        instance.Show();
    }

    public static void Back()
    {
        if (instance.pages.Count > 1)
        {
            GameAudio.Back();
            instance.pages.Pop();
            instance.Show();
        }
        else if (instance.onClosed != null)
        {
            GameAudio.Back();
            Action closed = instance.onClosed;
            CloseAll();
            closed();
        }
    }

    public static void CloseAll()
    {
        if (instance == null) return;

        closedFrame = Time.frameCount;
        Destroy(instance.gameObject);
        instance = null;
        PlayerPrefs.Save();
        if (Time.timeScale > 0f)
        {
            Cursor.lockState = CursorLockMode.Confined;
            Cursor.visible = false;
        }
    }

    void Build(Font uiFont)
    {
        font = uiFont;
        Canvas canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 90;
        gameObject.AddComponent<GraphicRaycaster>();
        CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        // The live track shows faintly behind the menu.
        Image backdrop = new GameObject("Backdrop").AddComponent<Image>();
        backdrop.transform.SetParent(transform, false);
        backdrop.color = new Color(0.01f, 0.01f, 0.05f, 0.84f);
        backdrop.rectTransform.anchorMin = Vector2.zero;
        backdrop.rectTransform.anchorMax = Vector2.one;
        backdrop.rectTransform.sizeDelta = Vector2.zero;
    }

    void Show()
    {
        MenuPage page = pages.Peek();
        shownAt = Time.unscaledTime;
        if (content != null)
        {
            content.gameObject.SetActive(false);
            Destroy(content.gameObject);
        }
        content = (RectTransform)new GameObject("Page", typeof(RectTransform)).transform;
        content.SetParent(transform, false);

        MakeText(content, page.Title, 92, new Vector2(0f, 370f), new Vector2(1700f, 100f), DemoMaterials.Cyan);
        bool hasBody = page.Body.Length > 0;
        if (hasBody)
        {
            Text body = MakeText(content, page.Body, 30, new Vector2(0f, 30f), new Vector2(1400f, 500f), Color.white);
            RetroFont.UseBody(body, 30);
        }

        buttons.Clear();
        float top = hasBody ? -320f : 220f;
        for (int i = 0; i < page.Items.Count; i++)
            buttons.Add(MakeButton(page.Items[i], new Vector2(0f, top - i * RowSpacing)));
        LinkButtons();

        MakeText(content, "ARROWS  SELECT     ENTER  CONFIRM     ESC  BACK", 22,
            new Vector2(0f, -470f), new Vector2(1700f, 30f), new Color(1f, 1f, 1f, 0.45f));

        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(buttons[0].gameObject);
    }

    void Update()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        Keyboard kb = Keyboard.current;
        Gamepad pad = Gamepad.current;
        if ((kb != null && kb.escapeKey.wasPressedThisFrame) || (pad != null && pad.buttonEast.wasPressedThisFrame))
        {
            Back();
            return;
        }

        // Clicking empty space drops the selection, which would strand keyboard players.
        EventSystem events = EventSystem.current;
        if (events != null && events.currentSelectedGameObject == null && buttons.Count > 0)
            events.SetSelectedGameObject(buttons[0].gameObject);
    }

    Button MakeButton(MenuItem item, Vector2 position)
    {
        Image image = new GameObject("MenuButton").AddComponent<Image>();
        image.transform.SetParent(content, false);
        image.rectTransform.anchoredPosition = position;
        image.rectTransform.sizeDelta = new Vector2(560f, 62f);
        ArcadePanel.Style(image, DemoMaterials.Cyan, true);

        Button button = image.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        ColorBlock colors = button.colors;
        colors.normalColor = new Color(0.07f, 0.08f, 0.16f, 0.94f);
        colors.highlightedColor = new Color(0.26f, 0.15f, 0.36f);
        colors.selectedColor = new Color(0.26f, 0.15f, 0.36f);
        colors.pressedColor = new Color(0.12f, 0.42f, 0.48f);
        colors.fadeDuration = 0.05f;
        button.colors = colors;

        Text label = MakeText(image.transform, item.Label(), 34, Vector2.zero, new Vector2(540f, 56f), Color.white);
        MenuButton row = image.gameObject.AddComponent<MenuButton>();
        row.Adjusted = step =>
        {
            if (item.Adjust == null) return;
            item.Adjust(step);
            label.text = item.Label();
            GameAudio.Click();
        };
        button.onClick.AddListener(() =>
        {
            // Ignore the key press that opened this page.
            if (Time.unscaledTime - shownAt < InputDelay) return;
            GameAudio.Click();
            item.Press();
            if (label != null) label.text = item.Label();
        });
        return button;
    }

    // Explicit links keep the selection from wandering to buttons behind the menu.
    void LinkButtons()
    {
        for (int i = 0; i < buttons.Count; i++)
        {
            Navigation navigation = new Navigation { mode = Navigation.Mode.Explicit };
            navigation.selectOnUp = buttons[(i + buttons.Count - 1) % buttons.Count];
            navigation.selectOnDown = buttons[(i + 1) % buttons.Count];
            buttons[i].navigation = navigation;
        }
    }

    Text MakeText(Transform parent, string content, int size, Vector2 position, Vector2 box, Color color)
    {
        Text text = new GameObject("Label").AddComponent<Text>();
        text.transform.SetParent(parent, false);
        text.font = font;
        text.text = content;
        text.fontSize = RetroFont.ArcadeSize(size);
        text.color = color;
        text.raycastTarget = false;
        text.alignment = TextAnchor.MiddleCenter;
        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        text.rectTransform.anchoredPosition = position;
        text.rectTransform.sizeDelta = box;
        return text;
    }
}

/// <summary>Mouse hover selects a row; left/right changes its value.</summary>
public class MenuButton : MonoBehaviour, IPointerEnterHandler, IMoveHandler
{
    public Action<int> Adjusted;

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(gameObject);
    }

    public void OnMove(AxisEventData eventData)
    {
        if (eventData.moveDir == MoveDirection.Left) Adjusted?.Invoke(-1);
        else if (eventData.moveDir == MoveDirection.Right) Adjusted?.Invoke(1);
    }
}
