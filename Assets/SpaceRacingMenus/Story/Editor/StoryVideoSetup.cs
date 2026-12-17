#if UNITY_EDITOR
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.Video;

// One click sets up the Story scene for the animated story videos.
// Menu: Tools > Galactica > Set Up Story Scene
// It finds the Story_Frame..._Neon videos, adds a Video Player with the StoryFrames script,
// and makes Next and Back buttons in your purple and pink style.
public static class StoryVideoSetup
{
    static readonly Color Bg = new Color32(0x1B, 0x0A, 0x34, 0xFF);
    static readonly Color Panel = new Color32(0x2B, 0x12, 0x56, 0xFF);
    static readonly Color Pink = new Color32(0xFF, 0x4F, 0xD8, 0xFF);

    [MenuItem("Tools/Galactica/Set Up Story Scene")]
    static void Setup()
    {
        // 1. find the videos, in order
        var paths = AssetDatabase.FindAssets("Story_Frame t:VideoClip")
            .Select(AssetDatabase.GUIDToAssetPath).OrderBy(p => p).ToList();
        var neon = paths.Where(p => p.Contains("_Neon")).ToList();
        if (neon.Count > 0) paths = neon;
        // if there are old copies somewhere else, use only the ones in SpaceRacingMenus
        var mine = paths.Where(p => p.Contains("/SpaceRacingMenus/")).ToList();
        if (mine.Count > 0) paths = mine;
        var clips = paths.Select(AssetDatabase.LoadAssetAtPath<VideoClip>).Where(c => c != null).ToArray();
        if (clips.Length == 0)
        {
            EditorUtility.DisplayDialog("Story setup",
                "I couldn't find the Story_Frame videos. Drag the 5 Story_Frame_Neon .mp4 files into your Assets first.", "OK");
            return;
        }

        // 2. camera with a dark purple background
        var cam = Camera.main;
        if (cam == null)
        {
            var camGO = new GameObject("Main Camera");
            camGO.tag = "MainCamera";
            cam = camGO.AddComponent<Camera>();
        }
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Bg;

        // 3. turn off the old picture version (StoryImages) if it's in the scene
        foreach (var mb in Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
            if (mb != null && mb.GetType().Name == "StoryImages")
                mb.gameObject.SetActive(false);

        // 4. the video player + StoryFrames script
        var player = GameObject.Find("Story Player");
        if (player == null) player = new GameObject("Story Player");
        // note: Unity's GetComponent returns a "fake null", so use == null, not ??
        var vp = player.GetComponent<VideoPlayer>();
        if (vp == null) vp = player.AddComponent<VideoPlayer>();
        vp.renderMode = VideoRenderMode.CameraFarPlane;
        vp.targetCamera = cam;
        vp.aspectRatio = VideoAspectRatio.FitInside;
        vp.playOnAwake = false;
        vp.isLooping = true;
        vp.audioOutputMode = VideoAudioOutputMode.None;
        var story = player.GetComponent<StoryFrames>();
        if (story == null) story = player.AddComponent<StoryFrames>();
        story.frames = clips;

        // 5. buttons
        var old = GameObject.Find("Story Buttons");
        if (old != null) Object.DestroyImmediate(old);
        var canvasGO = new GameObject("Story Buttons", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = canvasGO.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10;
        var scaler = canvasGO.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

        // a 16:9 box that sits exactly on top of the video, so the buttons line up with it on any screen
        var area = new GameObject("Video Area 16x9", typeof(RectTransform), typeof(AspectRatioFitter)).GetComponent<RectTransform>();
        area.SetParent(canvasGO.transform, false);
        area.anchorMin = Vector2.zero; area.anchorMax = Vector2.one;
        area.offsetMin = area.offsetMax = Vector2.zero;
        var fitter = area.GetComponent<AspectRatioFitter>();
        fitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
        fitter.aspectRatio = 16f / 9f;

        // the video is shown a bit smaller (85%) at the top, so the bottom strip has room for full-size buttons
        var screen = new GameObject("Video Screen", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
        screen.transform.SetParent(area, false);
        var srt = screen.rectTransform;
        srt.anchorMin = srt.anchorMax = new Vector2(0.5f, 1f);
        srt.pivot = new Vector2(0.5f, 1f);
        srt.anchoredPosition = new Vector2(0, -12);
        srt.sizeDelta = new Vector2(1632, 918);
        screen.color = Bg;
        screen.raycastTarget = false;
        story.screen = screen;

        // BACK and NEXT line up with the left and right edges of the video's pink frame (x 280 and 1640)
        Text nextText;
        story.nextButton = MakeButton(area, "NEXT", "pink", new Vector2(1, 0), new Vector2(-280, 26), new Vector2(300, 100), 24, out nextText);
        story.nextLabel = nextText;
        story.nextText = "NEXT";
        story.lastText = "START RACE";
        Text backText;
        story.backButton = MakeButton(area, "BACK", "gray", new Vector2(0, 0), new Vector2(280, 26), new Vector2(240, 100), 24, out backText);
        // SKIP sits top right, beside the frame
        Text skipText;
        story.skipButton = MakeButton(area, "SKIP", "blue", new Vector2(1, 1), new Vector2(-40, -24), new Vector2(190, 86), 20, out skipText);

        // 6. event system so the buttons can be clicked
        if (Object.FindFirstObjectByType<EventSystem>() == null)
        {
            var es = new GameObject("EventSystem", typeof(EventSystem));
#if ENABLE_INPUT_SYSTEM
            es.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
#else
            es.AddComponent<StandaloneInputModule>();
#endif
        }

        Selection.activeGameObject = player;
        EditorSceneManager.MarkSceneDirty(player.scene);
        EditorUtility.DisplayDialog("Story setup",
            "Done! Found " + clips.Length + " videos.\n\nNow click 'Story Player' and type your menu scene's name in 'Next Scene'. Then press Ctrl + S and Play.", "OK");
    }

    // ---------- buttons in the same pixel style as the main menu (PLAY / EXIT) ----------

    static T FindAsset<T>(string name, string type) where T : Object
    {
        foreach (var g in AssetDatabase.FindAssets(name + " t:" + type))
        {
            var p = AssetDatabase.GUIDToAssetPath(g);
            if (System.IO.Path.GetFileNameWithoutExtension(p) == name) return AssetDatabase.LoadAssetAtPath<T>(p);
        }
        return null;
    }

    static Color Hex(string h) { Color c; ColorUtility.TryParseHtmlString(h, out c); return c; }

    static Button MakeButton(Transform parent, string label, string color, Vector2 corner, Vector2 pos, Vector2 size, int fontSize, out Text text)
    {
        var sprite = FindAsset<Sprite>("btn_" + color, "Sprite");
        var frameSprite = FindAsset<Sprite>("select_frame", "Sprite");
        var arrowSprite = FindAsset<Sprite>("select_arrow", "Sprite");
        var font = FindAsset<Font>("PressStart2P", "Font");

        var go = new GameObject(label.Substring(0, 1) + label.Substring(1).ToLower() + " Button", typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = corner;
        rt.pivot = corner;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;

        var im = go.GetComponent<Image>();
        if (sprite != null) { im.sprite = sprite; im.type = Image.Type.Sliced; }
        else im.color = Panel;   // no menu sprites found: plain purple box

        var button = go.GetComponent<Button>();
        button.targetGraphic = im;
        var cb = button.colors;
        cb.normalColor = Color.white; cb.highlightedColor = Color.white; cb.selectedColor = Color.white;
        cb.pressedColor = new Color(0.78f, 0.78f, 0.78f); cb.fadeDuration = 0.05f;
        button.colors = cb;

        // label, sitting on the button face above the 3D lip
        var textGO = new GameObject("Label", typeof(RectTransform), typeof(Text));
        textGO.transform.SetParent(go.transform, false);
        var trt = (RectTransform)textGO.transform;
        trt.anchorMin = Vector2.zero;
        trt.anchorMax = Vector2.one;
        trt.offsetMin = new Vector2(10, 18);
        trt.offsetMax = new Vector2(-10, -2);
        text = textGO.GetComponent<Text>();
        text.text = label;
        text.font = font != null ? font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontSize = fontSize;
        text.alignment = TextAnchor.MiddleCenter;
        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        text.raycastTarget = false;
        text.color = sprite != null ? Hex("#1B0A2A") : Pink;
        var sh = textGO.AddComponent<Shadow>();
        sh.effectColor = Hex(color == "pink" ? "#9B3A93" : color == "blue" ? "#1A6FA8" : "#5B6478");
        sh.effectDistance = new Vector2(3, -3);

        // yellow frame + arrow when the mouse is over it, like the main menu
        if (frameSprite != null)
        {
            var marker = new GameObject("Selected", typeof(RectTransform)).GetComponent<RectTransform>();
            marker.SetParent(go.transform, false);
            marker.anchorMin = Vector2.zero; marker.anchorMax = Vector2.one;
            marker.offsetMin = marker.offsetMax = Vector2.zero;

            var frame = new GameObject("Frame", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            frame.transform.SetParent(marker, false);
            frame.sprite = frameSprite; frame.type = Image.Type.Sliced; frame.raycastTarget = false;
            frame.rectTransform.anchorMin = Vector2.zero; frame.rectTransform.anchorMax = Vector2.one;
            frame.rectTransform.offsetMin = new Vector2(-12, -12);
            frame.rectTransform.offsetMax = new Vector2(12, 12);

            if (arrowSprite != null)
            {
                var arrow = new GameObject("Arrow", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                arrow.transform.SetParent(marker, false);
                arrow.sprite = arrowSprite; arrow.raycastTarget = false;
                var art = arrow.rectTransform;
                art.anchorMin = art.anchorMax = new Vector2(0, 0.5f);
                art.pivot = new Vector2(1, 0.5f);
                art.anchoredPosition = new Vector2(-24, 0);
                art.sizeDelta = new Vector2(24, 36);
            }
            marker.gameObject.SetActive(false);

            // SRMenuButton comes with the Space Racing menus; add it only if it's in the project
            var srType = System.Type.GetType("SRMenuButton, Assembly-CSharp");
            if (srType != null)
            {
                var mb = go.AddComponent(srType);
                var f = srType.GetField("selectedMarker");
                if (f != null) f.SetValue(mb, marker.gameObject);
            }
        }
        return button;
    }
}
#endif
