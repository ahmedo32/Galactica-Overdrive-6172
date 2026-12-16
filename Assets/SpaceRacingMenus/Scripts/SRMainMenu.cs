using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>Main menu screen: PLAY, EXIT and the sound button. Esc opens the Exit dialog.</summary>
public class SRMainMenu : MonoBehaviour
{
    [Tooltip("Name of your race scene. It must be in File > Build Profiles / Build Settings.")]
    public string gameScene = "Game";
    public GameObject firstButton;
    public SRConfirmDialog exitDialog;

    [Header("Sound button")]
    public Image soundIcon;
    public Sprite soundOn;
    public Sprite soundOff;

    void Start()
    {
        Time.timeScale = 1f;
        ApplySound(PlayerPrefs.GetInt("sr_sound", 1) == 1);
        SRInput.Select(firstButton);
    }

    void Update()
    {
        if (!SRInput.EscPressed()) return;
        if (exitDialog && exitDialog.IsOpen) exitDialog.Close();
        else OpenExit();
    }

    public void Play() { SceneManager.LoadScene(gameScene); }

    public void OpenExit() { if (exitDialog) exitDialog.Open(firstButton); }

    public void ToggleSound()
    {
        bool on = PlayerPrefs.GetInt("sr_sound", 1) != 1;
        PlayerPrefs.SetInt("sr_sound", on ? 1 : 0);
        ApplySound(on);
    }

    void ApplySound(bool on)
    {
        AudioListener.volume = on ? 1f : 0f;
        if (soundIcon) soundIcon.sprite = on ? soundOn : soundOff;
    }
}
