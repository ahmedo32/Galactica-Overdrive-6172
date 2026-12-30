using System;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Music and menu sounds. The built-in tracks are synthesised in code; to use your own,
/// add clips named "menu" and "race" to Assets/Resources/Music.
/// </summary>
public class GameAudio : MonoBehaviour
{
    const int Rate = 22050;
    const float FadeSpeed = 1.2f;
    const float TrackVolume = 0.45f;
    const float PausedScale = 0.45f;

    static GameAudio instance;

    AudioSource menuMusic;
    AudioSource raceMusic;
    AudioSource effects;
    AudioClip moveClip;
    AudioClip clickClip;
    AudioClip backClip;
    GameObject lastSelected;
    float menuLevel;
    float raceLevel;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Create()
    {
        if (instance != null) return;

        GameObject go = new GameObject("GameAudio");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<GameAudio>();
        instance.Build();
    }

    public static void Click() => Play(instance != null ? instance.clickClip : null);
    public static void Back() => Play(instance != null ? instance.backClip : null);

    static void Play(AudioClip clip)
    {
        if (instance != null && clip != null) instance.effects.PlayOneShot(clip, 0.22f);
    }

    void Build()
    {
        AudioClip menuClip = Resources.Load<AudioClip>("Music/menu");
        AudioClip raceClip = Resources.Load<AudioClip>("Music/race");
        menuMusic = MakeSource(menuClip != null ? menuClip : Compose("menu-theme", 88f, false));
        raceMusic = MakeSource(raceClip != null ? raceClip : Compose("race-theme", 126f, true));
        effects = gameObject.AddComponent<AudioSource>();
        effects.playOnAwake = false;

        moveClip = Blip("menu-move", 0.05f, 660f, 660f);
        clickClip = Blip("menu-click", 0.11f, 660f, 1320f);
        backClip = Blip("menu-back", 0.11f, 520f, 260f);
    }

    AudioSource MakeSource(AudioClip clip)
    {
        AudioSource source = gameObject.AddComponent<AudioSource>();
        source.clip = clip;
        source.loop = true;
        source.playOnAwake = false;
        source.volume = 0f;
        return source;
    }

    void Update()
    {
        bool menu = !RaceHud.RaceStarted && GameFlow.Busy;
        bool silent = StudioSplash.IsPlaying;
        float volume = GameSettings.Music / (float)GameSettings.MaxVolume * TrackVolume;
        if (Time.timeScale <= 0f) volume *= PausedScale;

        Fade(menuMusic, ref menuLevel, !silent && menu);
        Fade(raceMusic, ref raceLevel, !silent && !menu);
        menuMusic.volume = menuLevel * volume;
        raceMusic.volume = raceLevel * volume;

        PlaySelectionSound();
    }

    static void Fade(AudioSource source, ref float level, bool wanted)
    {
        level = Mathf.MoveTowards(level, wanted ? 1f : 0f, FadeSpeed * Time.unscaledDeltaTime);
        if (wanted && !source.isPlaying) source.Play();
        else if (!wanted && level <= 0f && source.isPlaying) source.Stop();
    }

    void PlaySelectionSound()
    {
        GameObject selected = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
        if (selected == lastSelected) return;

        // Only moves between two live buttons make a sound, not a screen opening.
        if (selected != null && lastSelected != null && lastSelected.activeInHierarchy
            && (GameMenu.IsOpen || Time.timeScale <= 0f))
            Play(moveClip);
        lastSelected = selected;
    }

    static AudioClip Blip(string name, float length, float from, float to)
    {
        float[] data = new float[(int)(length * Rate)];
        float phase = 0f;
        for (int i = 0; i < data.Length; i++)
        {
            float t = i / (float)data.Length;
            phase += Mathf.Lerp(from, to, t) / Rate;
            data[i] = (Mathf.Repeat(phase, 1f) < 0.5f ? 1f : -1f) * (1f - t);
        }
        return MakeClip(name, data);
    }

    // Eight bars of synthwave in A minor: Am, F, C, G.
    static AudioClip Compose(string name, float bpm, bool driving)
    {
        int[][] chords =
        {
            new[] { 57, 60, 64 }, new[] { 53, 57, 60 }, new[] { 48, 52, 55 }, new[] { 55, 59, 62 }
        };
        int[] melody =
        {
            76, 0, 74, 72, 74, 0, 0, 0,  72, 0, 69, 0, 72, 74, 0, 0,
            76, 0, 79, 0, 76, 74, 72, 0,  74, 0, 0, 71, 74, 0, 0, 0
        };

        float beat = 60f / bpm;
        float step = beat / 4f;
        float bar = beat * 4f;
        float[] data = new float[(int)(bar * 8f * Rate)];
        System.Random noise = new System.Random(6172);

        for (int b = 0; b < 8; b++)
        {
            int[] chord = chords[b % chords.Length];
            float start = b * bar;

            for (int n = 0; n < chord.Length; n++)
            {
                Note(data, start, bar * 1.05f, chord[n], driving ? 0.045f : 0.085f, Saw, 0.2f);
                Note(data, start, bar * 1.05f, chord[n] + 0.12f, driving ? 0.045f : 0.085f, Saw, 0.2f);
            }

            for (int s = 0; s < 16; s++)
            {
                float time = start + s * step;
                if (driving || s % 2 == 0)
                    Note(data, time, step * 1.6f, chord[s % chord.Length] + 12, driving ? 0.05f : 0.06f, Square, 0.005f);

                if (!driving)
                {
                    if (s == 0 || s == 8) Note(data, time, beat * 2f, chord[0] - 12, 0.16f, Triangle, 0.02f);
                    continue;
                }

                if (s % 2 == 0)
                    Note(data, time, step * 1.8f, chord[0] - (s % 4 == 0 ? 24 : 12), 0.17f, Saw, 0.004f);
                if (s % 4 == 0) Kick(data, time);
                if (s == 4 || s == 12) Noise(data, time, 0.16f, 0.2f, noise);
                if (s % 4 == 2) Noise(data, time, 0.04f, 0.09f, noise);
            }

            // The lead joins for the second half of the loop.
            if (b < 4) continue;
            for (int s = 0; s < 8; s++)
            {
                int pitch = melody[(b - 4) * 8 + s];
                if (pitch > 0)
                    Note(data, start + s * beat / 2f, beat * 0.9f, pitch, driving ? 0.07f : 0.05f, Square, 0.02f);
            }
        }

        for (int i = 0; i < data.Length; i++)
            data[i] = Mathf.Clamp(data[i], -1f, 1f);
        return MakeClip(name, data);
    }

    static float Saw(float phase) => 2f * Mathf.Repeat(phase, 1f) - 1f;
    static float Square(float phase) => Mathf.Repeat(phase, 1f) < 0.35f ? 1f : -0.55f;
    static float Triangle(float phase) => Mathf.PingPong(phase * 4f, 2f) - 1f;

    // Tails wrap round to the start so the loop has no seam.
    static void Note(float[] data, float start, float length, float midi, float gain,
        Func<float, float> wave, float attack)
    {
        float frequency = 440f * Mathf.Pow(2f, (midi - 69f) / 12f);
        int first = (int)(start * Rate);
        int count = (int)(length * Rate);
        for (int i = 0; i < count; i++)
        {
            float time = i / (float)Rate;
            float envelope = Mathf.Min(1f, time / attack) * (1f - i / (float)count);
            data[(first + i) % data.Length] += wave(time * frequency) * envelope * gain;
        }
    }

    static void Kick(float[] data, float start)
    {
        int first = (int)(start * Rate);
        int count = (int)(0.18f * Rate);
        float phase = 0f;
        for (int i = 0; i < count; i++)
        {
            float t = i / (float)count;
            phase += Mathf.Lerp(130f, 45f, t) / Rate;
            data[(first + i) % data.Length] += Mathf.Sin(phase * 2f * Mathf.PI) * (1f - t) * 0.4f;
        }
    }

    static void Noise(float[] data, float start, float length, float gain, System.Random random)
    {
        int first = (int)(start * Rate);
        int count = (int)(length * Rate);
        for (int i = 0; i < count; i++)
        {
            float fade = 1f - i / (float)count;
            data[(first + i) % data.Length] += ((float)random.NextDouble() * 2f - 1f) * fade * fade * gain;
        }
    }

    static AudioClip MakeClip(string name, float[] data)
    {
        AudioClip clip = AudioClip.Create(name, data.Length, 1, Rate, false);
        clip.SetData(data, 0);
        return clip;
    }
}
