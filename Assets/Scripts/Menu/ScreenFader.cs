using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Fades through black between screens. Survives scene reloads.
/// </summary>
public class ScreenFader : MonoBehaviour
{
    const float OutTime = 0.25f;
    const float InTime = 0.35f;

    static ScreenFader instance;

    CanvasGroup group;
    Coroutine routine;
    bool covering;

    public static bool IsFading => instance != null && instance.routine != null;

    /// <summary>Fades to black, runs the change, then fades back in.</summary>
    public static void To(Action change)
    {
        ScreenFader fader = Get();
        // A second press while fading out must not queue another change.
        if (fader.covering) return;
        fader.Run(fader.CoverThenReveal(change));
    }

    /// <summary>Starts black and fades in, for screens that replaced the last one already.</summary>
    public static void FadeIn()
    {
        ScreenFader fader = Get();
        if (fader.covering) return;
        fader.group.alpha = 1f;
        fader.Run(fader.Reveal());
    }

    static ScreenFader Get()
    {
        if (instance != null) return instance;

        GameObject go = new GameObject("ScreenFader");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<ScreenFader>();

        Canvas canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 200;
        go.AddComponent<GraphicRaycaster>();
        instance.group = go.AddComponent<CanvasGroup>();
        instance.group.alpha = 0f;
        instance.group.blocksRaycasts = false;

        Image black = new GameObject("Black").AddComponent<Image>();
        black.transform.SetParent(go.transform, false);
        black.color = Color.black;
        black.rectTransform.anchorMin = Vector2.zero;
        black.rectTransform.anchorMax = Vector2.one;
        black.rectTransform.sizeDelta = Vector2.zero;
        return instance;
    }

    void Run(IEnumerator fade)
    {
        if (routine != null) StopCoroutine(routine);
        routine = StartCoroutine(fade);
    }

    IEnumerator CoverThenReveal(Action change)
    {
        covering = true;
        group.blocksRaycasts = true;
        while (group.alpha < 1f)
        {
            group.alpha += Step() / OutTime;
            yield return null;
        }

        covering = false;
        change();
        // Give a reloaded scene time to build its screens.
        yield return null;
        yield return null;
        yield return Reveal();
    }

    IEnumerator Reveal()
    {
        while (group.alpha > 0f)
        {
            group.alpha -= Step() / InTime;
            yield return null;
        }

        group.blocksRaycasts = false;
        routine = null;
    }

    // Capped so a loading hitch does not skip the fade.
    static float Step() => Mathf.Min(Time.unscaledDeltaTime, 0.05f);
}
