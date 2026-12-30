using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The two pixel fonts (both SIL OFL, see Assets/Resources/Fonts).
/// Arcade is the wide 8-bit face for headings and HUD; Body is narrower for sentences.
/// </summary>
public static class RetroFont
{
    public static Font Arcade => Load("Fonts/PressStart2P-Regular");
    static Font Body => Load("Fonts/VT323-Regular");

    // Press Start 2P is much wider than a normal font and only crisp in steps of 8.
    public static int ArcadeSize(int size)
    {
        return Mathf.Max(16, Mathf.RoundToInt(size * 0.7f / 8f) * 8);
    }

    public static void UseBody(Text text, int size)
    {
        text.font = Body;
        text.fontSize = Mathf.RoundToInt(size * 1.25f);
    }

    static Font Load(string path)
    {
        Font font = Resources.Load<Font>(path);
        return font != null ? font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
    }
}
