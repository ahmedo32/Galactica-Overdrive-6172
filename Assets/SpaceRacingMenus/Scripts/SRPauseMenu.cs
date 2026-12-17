using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Pause menu: RESUME, RESTART, QUIT. Freezes the game while open.</summary>
public class SRPauseMenu : MonoBehaviour
{
    public GameObject root;          // dim + box; hidden when closed
    public GameObject firstButton;   // RESUME
    public SRConfirmDialog quitDialog;

    public bool IsOpen { get { return root && root.activeSelf; } }

    // the race may hide/lock the mouse for aiming; show it while paused and put it back after
    CursorLockMode savedLock;
    bool savedVisible;

    void Awake() { if (root) root.SetActive(false); }

    public void Open()
    {
        Time.timeScale = 0f;
        savedLock = Cursor.lockState;
        savedVisible = Cursor.visible;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        root.SetActive(true);
        SRInput.Select(firstButton);
    }

    public void Resume()
    {
        if (quitDialog && quitDialog.IsOpen) quitDialog.Close();
        root.SetActive(false);
        Time.timeScale = 1f;
        Cursor.lockState = savedLock;
        Cursor.visible = savedVisible;
    }

    public void Restart()
    {
        Time.timeScale = 1f;
        Cursor.lockState = savedLock;
        Cursor.visible = savedVisible;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    public void Quit() { if (quitDialog) quitDialog.Open(firstButton); }
}
