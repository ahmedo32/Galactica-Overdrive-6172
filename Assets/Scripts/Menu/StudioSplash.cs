using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// "Pellium Studios presents" card with a short chip jingle. Any key skips it.
/// </summary>
public class StudioSplash : MonoBehaviour
{
    public static bool IsPlaying { get; private set; }

    const float FadeTime = 0.8f;
    const float Duration = 3.6f;
    const float SkipDelay = 0.3f;

    CanvasGroup card;
    Action onDone;
    float elapsed;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        IsPlaying = false;
    }

    public static void Show(Font font, Action done)
    {
        IsPlaying = true;
        StudioSplash splash = new GameObject("StudioSplash").AddComponent<StudioSplash>();
        splash.onDone = done;
        splash.Build(font);
    }

    void Build(Font font)
    {
        Canvas canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 110;
        CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        Image backdrop = new GameObject("Backdrop").AddComponent<Image>();
        backdrop.transform.SetParent(transform, false);
        backdrop.color = Color.black;
        backdrop.rectTransform.anchorMin = Vector2.zero;
        backdrop.rectTransform.anchorMax = Vector2.one;
        backdrop.rectTransform.sizeDelta = Vector2.zero;

        card = new GameObject("Card", typeof(RectTransform)).AddComponent<CanvasGroup>();
        card.transform.SetParent(transform, false);
        card.alpha = 0f;
        MakeText(font, "PELLIUM", 130, 90f, DemoMaterials.Cyan);
        MakeText(font, "STUDIOS", 130, -20f, DemoMaterials.Magenta);
        MakeText(font, "PRESENTS", 34, -170f, Color.white);

        AudioSource audio = gameObject.AddComponent<AudioSource>();
        audio.PlayOneShot(Jingle(), 0.25f);
    }

    void MakeText(Font font, string content, int size, float y, Color color)
    {
        Text text = new GameObject("Label").AddComponent<Text>();
        text.transform.SetParent(card.transform, false);
        text.font = font;
        text.text = content;
        text.fontSize = RetroFont.ArcadeSize(size);
        text.color = color;
        text.alignment = TextAnchor.MiddleCenter;
        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        text.rectTransform.anchoredPosition = new Vector2(0f, y);
    }

    void Update()
    {
        elapsed += Time.unscaledDeltaTime;
        card.alpha = Mathf.Min(Mathf.Clamp01(elapsed / FadeTime), Mathf.Clamp01((Duration - elapsed) / FadeTime));
        if (elapsed >= Duration || (elapsed > SkipDelay && SkipPressed()))
        {
            IsPlaying = false;
            Destroy(gameObject);
            onDone();
        }
    }

    static bool SkipPressed()
    {
        Keyboard kb = Keyboard.current;
        Mouse mouse = Mouse.current;
        Gamepad pad = Gamepad.current;
        return (kb != null && kb.anyKey.wasPressedThisFrame)
            || (mouse != null && mouse.leftButton.wasPressedThisFrame)
            || (pad != null && (pad.buttonSouth.wasPressedThisFrame || pad.startButton.wasPressedThisFrame));
    }

    // Rising square-wave arpeggio, generated so no audio file is needed.
    static AudioClip Jingle()
    {
        const int rate = 22050;
        float[] notes = { 523.25f, 659.25f, 783.99f, 1046.5f };
        float[] lengths = { 0.12f, 0.12f, 0.12f, 0.7f };

        var samples = new System.Collections.Generic.List<float>();
        for (int n = 0; n < notes.Length; n++)
        {
            int count = (int)(lengths[n] * rate);
            for (int i = 0; i < count; i++)
            {
                float wave = Mathf.Repeat(i * notes[n] / rate, 1f) < 0.5f ? 1f : -1f;
                samples.Add(wave * (1f - i / (float)count));
            }
        }

        AudioClip clip = AudioClip.Create("studio-jingle", samples.Count, 1, rate, false);
        clip.SetData(samples.ToArray(), 0);
        return clip;
    }
}
