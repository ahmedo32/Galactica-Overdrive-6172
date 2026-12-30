using UnityEngine;

/// <summary>
/// Player options, saved between launches with PlayerPrefs.
/// </summary>
public static class GameSettings
{
    public const int MaxVolume = 10;

    public static int Volume
    {
        get => PlayerPrefs.GetInt("volume", MaxVolume);
        set
        {
            PlayerPrefs.SetInt("volume", Mathf.Clamp(value, 0, MaxVolume));
            ApplyVolume();
        }
    }

    public static int Music
    {
        get => PlayerPrefs.GetInt("music", 7);
        set => PlayerPrefs.SetInt("music", Mathf.Clamp(value, 0, MaxVolume));
    }

    public static readonly string[] DifficultyNames = { "EASY", "NORMAL", "HARD" };

    public static int Difficulty
    {
        get => Mathf.Clamp(PlayerPrefs.GetInt("difficulty", 1), 0, DifficultyNames.Length - 1);
        set => PlayerPrefs.SetInt("difficulty", Mathf.Clamp(value, 0, DifficultyNames.Length - 1));
    }

    public static float RivalSpeedScale => new[] { 0.93f, 1f, 1.04f }[Difficulty];
    public static float DamageScale => new[] { 0.6f, 1f, 1.3f }[Difficulty];
    public static float OrbIntervalScale => new[] { 1.4f, 1f, 0.75f }[Difficulty];

    public static bool PixelFilter
    {
        get => PlayerPrefs.GetInt("pixelFilter", 1) == 1;
        set => PlayerPrefs.SetInt("pixelFilter", value ? 1 : 0);
    }

    public static bool Fullscreen
    {
        get => PlayerPrefs.GetInt("fullscreen", Screen.fullScreen ? 1 : 0) == 1;
        set
        {
            PlayerPrefs.SetInt("fullscreen", value ? 1 : 0);
            Screen.fullScreen = value;
        }
    }

    public static bool ScreenShake
    {
        get => PlayerPrefs.GetInt("shake", 1) == 1;
        set => PlayerPrefs.SetInt("shake", value ? 1 : 0);
    }

    public static bool Radio
    {
        get => PlayerPrefs.GetInt("radio", 1) == 1;
        set => PlayerPrefs.SetInt("radio", value ? 1 : 0);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Apply()
    {
        ApplyVolume();
        if (PlayerPrefs.HasKey("fullscreen")) Screen.fullScreen = Fullscreen;
    }

    static void ApplyVolume()
    {
        AudioListener.volume = Volume / (float)MaxVolume;
    }
}
