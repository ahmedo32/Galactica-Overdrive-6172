using UnityEngine;

/// <summary>Game screen (empty, for your race). Has the pause button; Esc pauses / resumes / closes dialogs.</summary>
public class SRGameScreen : MonoBehaviour
{
    public SRPauseMenu pauseMenu;
    public SRConfirmDialog quitDialog;

    void Update()
    {
        if (!SRInput.EscPressed()) return;
        if (quitDialog && quitDialog.IsOpen) quitDialog.Close();
        else if (pauseMenu && pauseMenu.IsOpen) pauseMenu.Resume();
        else Pause();
    }
public void Pause() { if (pauseMenu && Time.timeScale > 0f) pauseMenu.Open(); }
    
}
