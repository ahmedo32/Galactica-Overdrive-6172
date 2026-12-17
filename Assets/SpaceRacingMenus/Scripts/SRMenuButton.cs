using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>Shows the yellow frame + arrow when this button is selected. Hovering with the mouse selects it.</summary>
[RequireComponent(typeof(Selectable))]
public class SRMenuButton : MonoBehaviour, ISelectHandler, IDeselectHandler, IPointerEnterHandler, IPointerDownHandler, ISubmitHandler
{
    public GameObject selectedMarker;   // child with the yellow frame and arrow
    [Header("UI Audio")]
    [SerializeField] private AudioClip hoverSound;
    [SerializeField] private AudioClip clickSound;

    private static AudioSource uiAudioSource;

    void OnEnable() { Show(EventSystem.current && EventSystem.current.currentSelectedGameObject == gameObject); }
    void OnDisable() { Show(false); }

    public void OnSelect(BaseEventData e)
    {
        Show(true);

        if (hoverSound != null && uiAudioSource != null)
        {
            uiAudioSource.PlayOneShot(hoverSound, 0.5f);
        }
    }
    public void OnDeselect(BaseEventData e) { Show(false); }
    public void OnPointerEnter(PointerEventData e) { SRInput.Select(gameObject); }

    void Show(bool on) { if (selectedMarker) selectedMarker.SetActive(on); }

    private void Awake()
    {
        if (uiAudioSource == null)
        {
            GameObject audioObject = new GameObject("UI_Audio");

            DontDestroyOnLoad(audioObject);

            uiAudioSource = audioObject.AddComponent<AudioSource>();
            uiAudioSource.playOnAwake = false;
            uiAudioSource.spatialBlend = 0f;
            uiAudioSource.ignoreListenerPause = true;
        }
    }
    private void PlayClickSound()
    {
        if (clickSound != null && uiAudioSource != null)
        {
            uiAudioSource.PlayOneShot(clickSound, 0.8f);
        }
    }
    public void OnPointerDown(PointerEventData e)
    {
        if (e.button == PointerEventData.InputButton.Left)
        {
            PlayClickSound();
        }
    }

    public void OnSubmit(BaseEventData e)
    {
        PlayClickSound();
    }
    
}
