using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.Video;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

// Shows the 5 sketch story frames one after another.
// Each frame is a looping video clip. Next goes forward, Back goes back,
// and on the last frame Next becomes "Start race" and loads the next scene.
// Keys: Right arrow / Space / Enter = Next, Left arrow = Back, Esc = skip the story.
[RequireComponent(typeof(VideoPlayer))]
public class StoryFrames : MonoBehaviour
{
    [Tooltip("Story_Frame1 ... Story_Frame5, in order.")]
    public VideoClip[] frames;

    [Tooltip("Scene to load after the last frame (must be in Build Settings).")]
    public string nextScene = "MainMenu";

    [Tooltip("Optional: a RawImage in the UI to show the video in (so it can be smaller than the screen). Empty = full screen behind the UI.")]
    public RawImage screen;

    [Header("Buttons (optional but recommended)")]
    public Button nextButton;
    public Button backButton;
    [Tooltip("Skips the whole story and loads the next scene.")]
    public Button skipButton;
    [Tooltip("The Text on the Next button, so it can change to Start race.")]
    public Text nextLabel;
    public string nextText = "Next";
    public string lastText = "Start race";

    [Header("Fade between frames (optional)")]
    [Tooltip("A full-screen black UI Image with a CanvasGroup. Leave empty for no fade.")]
    public CanvasGroup fade;
    public float fadeTime = 0.25f;

    VideoPlayer vp;
    int index;
    bool busy, loading;

    void Start()
    {
        vp = GetComponent<VideoPlayer>();
        vp.isLooping = true;
        vp.playOnAwake = false;
        if (screen)
        {
            // play the video into a texture and show it on the RawImage
            var rt = new RenderTexture(1920, 1080, 0);
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            GL.Clear(true, true, new Color32(0x1B, 0x0A, 0x34, 0xFF));
            RenderTexture.active = prev;
            vp.renderMode = VideoRenderMode.RenderTexture;
            vp.targetTexture = rt;
            screen.texture = rt;
            screen.color = Color.white;
        }
        if (nextButton) nextButton.onClick.AddListener(Next);
        if (backButton) backButton.onClick.AddListener(Back);
        if (skipButton) skipButton.onClick.AddListener(LoadNextScene);
        if (fade) fade.alpha = 0f;
        Show(0);
    }

    void Update()
    {
#if ENABLE_INPUT_SYSTEM
        var k = Keyboard.current;
        if (k == null) return;
        if (k.rightArrowKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame) Next();
        if (k.leftArrowKey.wasPressedThisFrame) Back();
        if (k.escapeKey.wasPressedThisFrame) LoadNextScene();
#else
        if (Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return)) Next();
        if (Input.GetKeyDown(KeyCode.LeftArrow)) Back();
        if (Input.GetKeyDown(KeyCode.Escape)) LoadNextScene();
#endif
    }

    public void Next()
    {
        if (busy) return;
        if (index >= frames.Length - 1) { LoadNextScene(); return; }
        StartCoroutine(Switch(index + 1));
    }

    public void Back()
    {
        if (busy || index == 0) return;
        StartCoroutine(Switch(index - 1));
    }

    System.Collections.IEnumerator Switch(int to)
    {
        busy = true;
        if (fade) yield return Fade(0f, 1f);
        Show(to);
        // wait until the new clip is ready so there is no white flash
        float t = 0f;
        while (!vp.isPrepared && t < 1f) { t += Time.unscaledDeltaTime; yield return null; }
        if (fade) yield return Fade(1f, 0f);
        busy = false;
    }

    System.Collections.IEnumerator Fade(float from, float to)
    {
        for (float t = 0f; t < fadeTime; t += Time.unscaledDeltaTime)
        {
            fade.alpha = Mathf.Lerp(from, to, t / fadeTime);
            yield return null;
        }
        fade.alpha = to;
    }

    void Show(int i)
    {
        index = i;
        if (frames == null || frames.Length == 0) return;
        vp.clip = frames[i];
        vp.Play();

        bool last = i == frames.Length - 1;
        if (nextLabel) nextLabel.text = last ? lastText : nextText;
        if (backButton) backButton.gameObject.SetActive(i > 0);
    }

    public void LoadNextScene()
    {
        if (loading) return;
        loading = true;
        SceneManager.LoadScene(nextScene);
    }
}
