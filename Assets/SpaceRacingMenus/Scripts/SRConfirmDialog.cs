using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// A YES / NO dialog. Used twice:
///  - Quit dialog (in the race): YES goes back to the main menu.
///  - Exit dialog (on the main menu): YES closes the game.
/// </summary>
public class SRConfirmDialog : MonoBehaviour
{
    public enum Action { QuitToMainMenu, ExitGame }

    public Action yesAction = Action.ExitGame;
    [Tooltip("Main menu scene name (used by Quit To Main Menu).")]
    public string mainMenuScene = "MainMenu";
    public GameObject root;        // the dialog's content (dim + box); hidden when closed
    public GameObject noButton;    // selected first so Enter never quits by accident

    GameObject returnTo;

    public bool IsOpen { get { return root && root.activeSelf; } }

    void Awake() { if (root) root.SetActive(false); }

    public void Open(GameObject selectWhenClosed)
    {
        returnTo = selectWhenClosed;
        root.SetActive(true);
        SRInput.Select(noButton);
    }

    public void Close()
    {
        root.SetActive(false);
        SRInput.Select(returnTo);
    }

    public void Yes()
    {
        Time.timeScale = 1f;
        if (yesAction == Action.QuitToMainMenu)
        {
            SceneManager.LoadScene(mainMenuScene);
            return;
        }
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
