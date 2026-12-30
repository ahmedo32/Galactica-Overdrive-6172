using UnityEngine;

/// <summary>Best finishing time for each difficulty, saved with PlayerPrefs.</summary>
public static class RaceRecords
{
    /// <summary>Zero when no race has been finished.</summary>
    public static float Best(int difficulty) => PlayerPrefs.GetFloat("best" + difficulty, 0f);

    /// <summary>Saves the time and returns true if it beats the record.</summary>
    public static bool Submit(int difficulty, float time)
    {
        float best = Best(difficulty);
        if (best > 0f && time >= best) return false;

        PlayerPrefs.SetFloat("best" + difficulty, time);
        PlayerPrefs.Save();
        return true;
    }

    public static string Format(float time)
    {
        if (time <= 0f) return "-:--.--";

        int hundredths = Mathf.FloorToInt(time * 100f);
        return hundredths / 6000 + ":" + (hundredths / 100 % 60).ToString("00") + "." + (hundredths % 100).ToString("00");
    }
}
