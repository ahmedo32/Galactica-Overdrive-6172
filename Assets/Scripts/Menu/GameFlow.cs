using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Order of the game: studio splash, title screen, main menu, story, race.
/// </summary>
public static class GameFlow
{
    static bool booted;
    static bool menuOnLoad;
    static bool storySeen;
    static Font font;

    /// <summary>True while a splash, title, story or menu screen owns the input.</summary>
    public static bool Busy => ScreenOpen || ScreenFader.IsFading;

    public static bool ScreenOpen => StudioSplash.IsPlaying || IntroSequence.IsPlaying || GameMenu.IsOpen;

    // Statics survive between Play sessions when domain reload is disabled.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        booted = false;
        menuOnLoad = false;
        storySeen = false;
    }

    /// <summary>Called each time the race scene loads.</summary>
    public static void Begin(Font uiFont)
    {
        font = uiFont;
        if (!booted)
        {
            booted = true;
            StudioSplash.Show(font, () =>
            {
                IntroSequence.ShowTitle(font, () =>
                {
                    OpenMainMenu();
                    ScreenFader.FadeIn();
                });
                ScreenFader.FadeIn();
            });
        }
        else if (menuOnLoad)
            OpenMainMenu();
    }

    public static void OpenMainMenu()
    {
        GameMenu.Open(MenuPages.Main(), font);
    }

    public static void StartRace()
    {
        ScreenFader.To(() =>
        {
            GameMenu.CloseAll();
            if (storySeen) return;
            storySeen = true;
            IntroSequence.ShowStory(font, ScreenFader.FadeIn);
        });
    }

    public static void WatchStory()
    {
        ScreenFader.To(() =>
        {
            GameMenu.CloseAll();
            storySeen = true;
            IntroSequence.ShowStory(font, () =>
            {
                OpenMainMenu();
                ScreenFader.FadeIn();
            });
        });
    }

    public static void RestartRace()
    {
        Reload(false);
    }

    public static void ReturnToMainMenu()
    {
        Reload(true);
    }

    public static void Quit()
    {
        Time.timeScale = 1f;
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    static void Reload(bool showMenu)
    {
        ScreenFader.To(() =>
        {
            menuOnLoad = showMenu;
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        });
    }
}
