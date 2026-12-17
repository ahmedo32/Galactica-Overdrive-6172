using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>Shows the yellow frame + arrow when this button is selected. Hovering with the mouse selects it.</summary>
[RequireComponent(typeof(Selectable))]
public class SRMenuButton : MonoBehaviour, ISelectHandler, IDeselectHandler, IPointerEnterHandler
{
    public GameObject selectedMarker;   // child with the yellow frame and arrow

    void OnEnable() { Show(EventSystem.current && EventSystem.current.currentSelectedGameObject == gameObject); }
    void OnDisable() { Show(false); }

    public void OnSelect(BaseEventData e) { Show(true); }
    public void OnDeselect(BaseEventData e) { Show(false); }
    public void OnPointerEnter(PointerEventData e) { SRInput.Select(gameObject); }

    void Show(bool on) { if (selectedMarker) selectedMarker.SetActive(on); }
}
