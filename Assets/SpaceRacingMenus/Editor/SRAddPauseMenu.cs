#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;

// One click adds the pause menu (RESUME / RESTART / QUIT) to the scene that is open, e.g. the race.
// Menu: Tools > Galactica > Add Pause Menu To This Scene
// Esc pauses and resumes. A small pause button goes in the top-left corner.
public static class SRAddPauseMenu
{
    [MenuItem("Tools/Galactica/Add Pause Menu To This Scene")]
    static void Add()
    {
        // remove an older copy first, so running it twice is safe
        foreach (var n in new[] { "UI_GameScreen", "UI_PauseMenu", "UI_QuitDialog" })
        {
            var old = GameObject.Find(n);
            if (old != null) Object.DestroyImmediate(old);
        }

        var gameGO = Spawn("UI_GameScreen");
        var pauseGO = Spawn("UI_PauseMenu");
        var quitGO = Spawn("UI_QuitDialog");
        if (gameGO == null || pauseGO == null || quitGO == null)
        {
            EditorUtility.DisplayDialog("Pause menu", "I couldn't find the UI_GameScreen, UI_PauseMenu and UI_QuitDialog prefabs in SpaceRacingMenus/Prefabs.", "OK");
            return;
        }

        var game = gameGO.GetComponent<SRGameScreen>();
        var pause = pauseGO.GetComponent<SRPauseMenu>();
        var quit = quitGO.GetComponent<SRConfirmDialog>();

        // the race has its own HUD, so hide the placeholder text and the "ESC = PAUSE" hint
        foreach (Transform t in gameGO.transform)
            if (t.name.StartsWith("Placeholder") || t.name == "Hint") t.gameObject.SetActive(false);

        // pause button top-left (the race shows its position box top-right)
        var btn = gameGO.transform.Find("PauseButton") as RectTransform;
        if (btn != null)
        {
            btn.anchorMin = btn.anchorMax = btn.pivot = new Vector2(0, 1);
            btn.anchoredPosition = new Vector2(40, -40);
            btn.sizeDelta = new Vector2(80, 80);
        }

        // wire them together
        game.pauseMenu = pause;
        game.quitDialog = quit;
        pause.quitDialog = quit;
        quit.yesAction = SRConfirmDialog.Action.QuitToMainMenu;
        quit.mainMenuScene = "MainMenu";

        // buttons need an EventSystem
        if (Object.FindFirstObjectByType<EventSystem>() == null)
        {
            var es = new GameObject("EventSystem", typeof(EventSystem));
#if ENABLE_INPUT_SYSTEM
            es.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
#else
            es.AddComponent<StandaloneInputModule>();
#endif
            Undo.RegisterCreatedObjectUndo(es, "Create EventSystem");
        }

        EditorUtility.SetDirty(game); EditorUtility.SetDirty(pause); EditorUtility.SetDirty(quit);
        EditorSceneManager.MarkSceneDirty(gameGO.scene);
        Selection.activeGameObject = pauseGO;
        EditorUtility.DisplayDialog("Pause menu", "Done! Press Ctrl + S to save the scene, then Play and press Esc.", "OK");
    }

    static GameObject Spawn(string name)
    {
        foreach (var g in AssetDatabase.FindAssets(name + " t:Prefab"))
        {
            var path = AssetDatabase.GUIDToAssetPath(g);
            if (System.IO.Path.GetFileNameWithoutExtension(path) != name) continue;
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            Undo.RegisterCreatedObjectUndo(go, "Add " + name);
            return go;
        }
        return null;
    }
}
#endif
