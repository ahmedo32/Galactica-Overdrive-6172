using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// One-click setup for the Space Racing menus. Menu: Tools > Space Racing Menus.
/// Every screen is its own Canvas (its own UI), saved as a prefab in SpaceRacingMenus/Prefabs.
/// </summary>
public static class SRMenuBuilder
{
    // ---------- colours ----------
    static readonly Color Ink = Hex("#1B0A2A");
    static readonly Color Pink = Hex("#F45BD9");
    static readonly Color PinkShadow = Hex("#3A0838");
    static readonly Color TextLight = Hex("#E9E0FF");
    static readonly Color TextSoft = Hex("#C9B8FF");
    static readonly Color DimColor = new Color(0.04f, 0.016f, 0.125f, 0.75f);

    static readonly Dictionary<string, string> LipColor = new Dictionary<string, string> {
        { "green", "#23913A" }, { "blue", "#1A6FA8" }, { "pink", "#9B3A93" },
        { "orange", "#C66A10" }, { "red", "#A52A1C" }, { "gray", "#5B6478" } };

    static readonly Vector2 C = new Vector2(0.5f, 0.5f);

    // =====================================================================
    // Menu items
    // =====================================================================

    [MenuItem("Tools/Space Racing Menus/1. Create MainMenu + Game scenes (easiest)", false, 1)]
    public static void CreateScenes()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        FixImportSettings();
        string folder = Root + "/Scenes";
        if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder(Root, "Scenes");
        string menuPath = folder + "/MainMenu.unity";
        string gamePath = folder + "/Game.unity";
        if ((File.Exists(menuPath) || File.Exists(gamePath)) &&
            !EditorUtility.DisplayDialog("Space Racing Menus", "MainMenu / Game scenes already exist. Replace them?", "Replace", "Cancel"))
            return;

        var game = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        MakeCamera();
        BuildGameUIs();
        EditorSceneManager.SaveScene(game, gamePath);

        var menu = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        MakeCamera();
        BuildMenuUIs();
        EditorSceneManager.SaveScene(menu, menuPath);

        AddToBuild(menuPath, 0);
        AddToBuild(gamePath, 1);
        Debug.Log("Space Racing Menus: created MainMenu and Game scenes and added them to the build. Press Play!");
        EditorUtility.DisplayDialog("Space Racing Menus",
            "Done!\n\nMainMenu and Game scenes were created in SpaceRacingMenus/Scenes and added to the build.\n\nPress Play to try it.", "OK");
    }

    [MenuItem("Tools/Space Racing Menus/2. Add Main Menu + Exit dialog to this scene", false, 20)]
    public static void AddMenuToScene()
    {
        FixImportSettings();
        BuildMenuUIs();
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
    }

    [MenuItem("Tools/Space Racing Menus/3. Add Game screen + Pause + Quit dialog to this scene", false, 21)]
    public static void AddGameToScene()
    {
        FixImportSettings();
        BuildGameUIs();
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
    }

    [MenuItem("Tools/Space Racing Menus/Fix sprite import settings", false, 40)]
    public static void FixImportSettings()
    {
        foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { Root + "/Sprites" }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var ti = AssetImporter.GetAtPath(path) as TextureImporter;
            if (ti == null) continue;
            string n = Path.GetFileNameWithoutExtension(path);
            Vector4 border = n == "panel" ? new Vector4(40, 44, 40, 40)          // left, bottom, right, top
                           : n.StartsWith("btn_") ? new Vector4(24, 24, 24, 24)
                           : n == "select_frame" ? new Vector4(24, 24, 24, 24)
                           : Vector4.zero;
            bool ok = ti.textureType == TextureImporterType.Sprite && ti.filterMode == FilterMode.Point &&
                      ti.textureCompression == TextureImporterCompression.Uncompressed && !ti.mipmapEnabled &&
                      ti.spriteBorder == border;
            if (ok) continue;
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.filterMode = FilterMode.Point;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.mipmapEnabled = false;
            ti.alphaIsTransparency = true;
            ti.spriteBorder = border;
            ti.SaveAndReimport();
        }
    }

    // =====================================================================
    // Screens
    // =====================================================================

    static void BuildMenuUIs()
    {
        EnsureEventSystem();

        // ---- UI 1: Main menu ----
        var menuCanvas = MakeCanvas("UI_MainMenu", 0);
        var menu = menuCanvas.gameObject.AddComponent<SRMainMenu>();
        var bg = Img("Background", menuCanvas, S("bg_space"), C, Vector2.zero, Vector2.zero);
        Stretch(bg.rectTransform);

        var logo = Img("Logo", menuCanvas, S("logo_0"), C, new Vector2(0, 265), new Vector2(1482, 108));
        var anim = logo.gameObject.AddComponent<SRLogoAnimator>();
        anim.frames = new[] { S("logo_0"), S("logo_1"), S("logo_2") };

        var play = Btn("PLAY", "pink", menuCanvas, new Vector2(0, -15), new Vector2(400, 110), menu.Play);
        Btn("EXIT", "gray", menuCanvas, new Vector2(0, -175), new Vector2(400, 110), menu.OpenExit);

        var sound = IconBtn("SoundButton", S("icon_sound"), menuCanvas, new Vector2(1, 0), new Vector2(-40, 40), menu.ToggleSound);
        menu.soundIcon = sound.GetComponent<Image>();
        menu.soundOn = S("icon_sound");
        menu.soundOff = S("icon_sound_off");

        Hint(menuCanvas, "ARROWS = MOVE     ENTER = SELECT     ESC = EXIT");
        menu.firstButton = play.gameObject;

        // ---- UI 2: Exit dialog ----
        var exit = BuildConfirm("UI_ExitDialog", 10, "EXIT GAME?", "Close Space Racing", "and go back to desktop?",
                                SRConfirmDialog.Action.ExitGame);
        menu.exitDialog = exit;

        FindES().firstSelectedGameObject = play.gameObject;
        SavePrefab(menuCanvas.gameObject);
        SavePrefab(exit.gameObject);
        Selection.activeGameObject = menuCanvas.gameObject;
    }

    static void BuildGameUIs()
    {
        EnsureEventSystem();

        // ---- UI 3: Game screen (empty, for your race) ----
        var gameCanvas = MakeCanvas("UI_GameScreen", 0);
        var game = gameCanvas.gameObject.AddComponent<SRGameScreen>();
        var placeholder = Txt("Placeholder (delete me)", gameCanvas, "GAME SCREEN", F("PressStart2P"), 40,
                              new Color(1, 1, 1, 0.25f), TextAnchor.MiddleCenter, C, new Vector2(0, 20), new Vector2(900, 60));
        placeholder.gameObject.SetActive(true);
        IconBtn("PauseButton", S("icon_pause"), gameCanvas, new Vector2(1, 1), new Vector2(-40, -40), game.Pause);
        Hint(gameCanvas, "ESC = PAUSE");

        // ---- UI 4: Pause menu ----
        var pauseCanvas = MakeCanvas("UI_PauseMenu", 10);
        var pause = pauseCanvas.gameObject.AddComponent<SRPauseMenu>();
        var pRoot = Dim(pauseCanvas);
        var box = Img("Box", pRoot, S("panel"), C, Vector2.zero, new Vector2(600, 640), true).rectTransform;
        Title(box, "PAUSED", new Vector2(0, 238));
        var resume = Btn("RESUME", "green", box, new Vector2(0, 105), new Vector2(440, 110), pause.Resume);
        Btn("RESTART", "orange", box, new Vector2(0, -45), new Vector2(440, 110), pause.Restart);
        Btn("QUIT", "red", box, new Vector2(0, -195), new Vector2(440, 110), pause.Quit);
        Hint(pRoot, "ESC = RESUME");
        pause.root = pRoot.gameObject;
        pause.firstButton = resume.gameObject;
        game.pauseMenu = pause;

        // ---- UI 5: Quit dialog ----
        var quit = BuildConfirm("UI_QuitDialog", 20, "QUIT RACE?", "Go back to the main menu?", "This race will be lost.",
                                SRConfirmDialog.Action.QuitToMainMenu);
        pause.quitDialog = quit;
        game.quitDialog = quit;

        pRoot.gameObject.SetActive(false);
        SavePrefab(gameCanvas.gameObject);
        SavePrefab(pauseCanvas.gameObject);
        SavePrefab(quit.gameObject);
        Selection.activeGameObject = gameCanvas.gameObject;
    }

    static SRConfirmDialog BuildConfirm(string name, int order, string title, string line1, string line2, SRConfirmDialog.Action action)
    {
        var canvas = MakeCanvas(name, order);
        var dlg = canvas.gameObject.AddComponent<SRConfirmDialog>();
        dlg.yesAction = action;
        var root = Dim(canvas);
        var box = Img("Box", root, S("panel"), C, new Vector2(0, 10), new Vector2(720, 480), true).rectTransform;
        Title(box, title, new Vector2(0, 165));
        Txt("Line1", box, line1, F("VT323"), 40, TextLight, TextAnchor.MiddleCenter, C, new Vector2(0, 80), new Vector2(660, 44));
        Txt("Line2", box, line2, F("VT323"), 40, TextSoft, TextAnchor.MiddleCenter, C, new Vector2(0, 38), new Vector2(660, 44));
        var no = Btn("NO", "green", box, new Vector2(-140, -105), new Vector2(240, 110), dlg.Close);
        Btn("YES", "red", box, new Vector2(140, -105), new Vector2(240, 110), dlg.Yes);
        Hint(root, "ENTER = CONFIRM     ESC = CANCEL");
        dlg.root = root.gameObject;
        dlg.noButton = no.gameObject;
        root.gameObject.SetActive(false);
        return dlg;
    }

    // =====================================================================
    // Building blocks
    // =====================================================================

    static Button Btn(string label, string color, Transform parent, Vector2 pos, Vector2 size, UnityAction onClick)
    {
        var im = Img(Cap(label) + "Button", parent, S("btn_" + color), C, pos, size, true);
        var b = MakeButton(im, onClick);
        var t = Txt("Label", im.transform, label, F("PressStart2P"), size.y >= 100 ? 30 : 24, Ink, TextAnchor.MiddleCenter, C, Vector2.zero, Vector2.zero);
        var rt = t.rectTransform;
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(10, 18); rt.offsetMax = new Vector2(-10, -2);   // centre on the button face, above the 3D lip
        var sh = t.gameObject.AddComponent<Shadow>();
        sh.effectColor = Hex(LipColor[color]);
        sh.effectDistance = new Vector2(3, -3);
        return b;
    }

    static Button IconBtn(string name, Sprite icon, Transform parent, Vector2 corner, Vector2 pos, UnityAction onClick)
    {
        var im = Img(name, parent, icon, corner, pos, new Vector2(96, 96));
        var b = MakeButton(im, onClick);
        var nav = b.navigation; nav.mode = Navigation.Mode.None; b.navigation = nav;   // mouse only, keeps keyboard on the big buttons
        return b;
    }

    static Button MakeButton(Image im, UnityAction onClick)
    {
        im.raycastTarget = true;
        var b = im.gameObject.AddComponent<Button>();
        b.targetGraphic = im;
        b.transition = Selectable.Transition.ColorTint;
        var cb = b.colors;
        cb.normalColor = Color.white; cb.highlightedColor = Color.white; cb.selectedColor = Color.white;
        cb.pressedColor = new Color(0.78f, 0.78f, 0.78f); cb.fadeDuration = 0.05f;
        b.colors = cb;
        UnityEventTools.AddPersistentListener(b.onClick, onClick);

        // yellow frame + arrow, shown when selected
        var marker = new GameObject("Selected", typeof(RectTransform)).GetComponent<RectTransform>();
        marker.SetParent(im.transform, false);
        Stretch(marker);
        var frame = Img("Frame", marker, S("select_frame"), C, Vector2.zero, Vector2.zero, true);
        Stretch(frame.rectTransform);
        frame.rectTransform.offsetMin = new Vector2(-12, -12);
        frame.rectTransform.offsetMax = new Vector2(12, 12);
        var arrow = Img("Arrow", marker, S("select_arrow"), new Vector2(0, 0.5f), new Vector2(-24, 0), new Vector2(24, 36));
        arrow.rectTransform.pivot = new Vector2(1, 0.5f);
        marker.gameObject.SetActive(false);

        var mb = im.gameObject.AddComponent<SRMenuButton>();
        mb.selectedMarker = marker.gameObject;
        return b;
    }

    static void Title(Transform parent, string text, Vector2 pos)
    {
        var t = Txt("Title", parent, text, F("PressStart2P"), 48, Pink, TextAnchor.MiddleCenter, C, pos, new Vector2(660, 70));
        var sh = t.gameObject.AddComponent<Shadow>();
        sh.effectColor = PinkShadow;
        sh.effectDistance = new Vector2(5, -5);
        var ol = t.gameObject.AddComponent<Outline>();
        ol.effectColor = PinkShadow;
        ol.effectDistance = new Vector2(3, -3);
    }

    static void Hint(Transform parent, string text)
    {
        Txt("Hint", parent, text, F("VT323"), 36, TextSoft, TextAnchor.MiddleCenter, new Vector2(0.5f, 0), new Vector2(0, 40), new Vector2(1200, 40));
    }

    static RectTransform Dim(Transform canvas)
    {
        var im = Img("Root (dim)", canvas, null, C, Vector2.zero, Vector2.zero);
        Stretch(im.rectTransform);
        im.color = DimColor;
        im.raycastTarget = true;   // blocks clicks on the screen behind
        return im.rectTransform;
    }

    static Image Img(string name, Transform parent, Sprite sprite, Vector2 anchor, Vector2 pos, Vector2 size, bool sliced = false)
    {
        var rt = Rect(name, parent, anchor, pos, size);
        var im = rt.gameObject.AddComponent<Image>();
        im.sprite = sprite;
        im.type = sliced ? Image.Type.Sliced : Image.Type.Simple;
        im.raycastTarget = false;
        return im;
    }

    static Text Txt(string name, Transform parent, string s, Font font, int size, Color color, TextAnchor align,
                    Vector2 anchor, Vector2 pos, Vector2 box)
    {
        var rt = Rect(name, parent, anchor, pos, box);
        var t = rt.gameObject.AddComponent<Text>();
        t.text = s;
        if (font) t.font = font;
        t.fontSize = size;
        t.color = color;
        t.alignment = align;
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false;
        return t;
    }

    static RectTransform Rect(string name, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        var rt = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = rt.anchorMax = rt.pivot = anchor;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        return rt;
    }

    static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
    }

    static RectTransform MakeCanvas(string name, int order)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        go.layer = LayerMask.NameToLayer("UI");
        var c = go.GetComponent<Canvas>();
        c.renderMode = RenderMode.ScreenSpaceOverlay;
        c.sortingOrder = order;
        var cs = go.GetComponent<CanvasScaler>();
        cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        cs.referenceResolution = new Vector2(1920, 1080);
        cs.matchWidthOrHeight = 0.5f;
        Undo.RegisterCreatedObjectUndo(go, "Create " + name);
        return go.GetComponent<RectTransform>();
    }

    static void MakeCamera()
    {
        var go = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
        go.tag = "MainCamera";
        var cam = go.GetComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Hex("#0D0524");
        cam.orthographic = true;
        go.transform.position = new Vector3(0, 0, -10);
    }

    static void EnsureEventSystem()
    {
        if (FindES() != null) return;
        var go = new GameObject("EventSystem", typeof(EventSystem));
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
        go.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
#else
        go.AddComponent<StandaloneInputModule>();
#endif
        Undo.RegisterCreatedObjectUndo(go, "Create EventSystem");
    }

    static EventSystem FindES()
    {
#if UNITY_2023_1_OR_NEWER
        return Object.FindFirstObjectByType<EventSystem>();
#else
        return Object.FindObjectOfType<EventSystem>();
#endif
    }

    static void SavePrefab(GameObject go)
    {
        string folder = Root + "/Prefabs";
        if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder(Root, "Prefabs");
        PrefabUtility.SaveAsPrefabAssetAndConnect(go, folder + "/" + go.name + ".prefab", InteractionMode.AutomatedAction);
    }

    static void AddToBuild(string path, int index)
    {
        var list = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        list.RemoveAll(s => s.path == path);
        list.Insert(Mathf.Min(index, list.Count), new EditorBuildSettingsScene(path, true));
        EditorBuildSettings.scenes = list.ToArray();
    }

    // =====================================================================
    // Assets
    // =====================================================================

    static string Root
    {
        get
        {
            foreach (var g in AssetDatabase.FindAssets("SRMenuBuilder t:MonoScript"))
            {
                string p = AssetDatabase.GUIDToAssetPath(g);
                if (p.EndsWith("SRMenuBuilder.cs"))
                    return Path.GetDirectoryName(Path.GetDirectoryName(p)).Replace('\\', '/');
            }
            return "Assets/SpaceRacingMenus";
        }
    }

    static Sprite S(string name)
    {
        var s = AssetDatabase.LoadAssetAtPath<Sprite>(Root + "/Sprites/" + name + ".png");
        if (!s) Debug.LogWarning("Space Racing Menus: missing sprite " + name + ". Try Tools > Space Racing Menus > Fix sprite import settings.");
        return s;
    }

    static Font F(string name) { return AssetDatabase.LoadAssetAtPath<Font>(Root + "/Fonts/" + name + ".ttf"); }

    static string Cap(string s) { return s.Substring(0, 1) + s.Substring(1).ToLower(); }

    static Color Hex(string h) { Color c; ColorUtility.TryParseHtmlString(h, out c); return c; }
}
