// Space Racing menus: small runtime helpers shared by every screen.
using UnityEngine;
using UnityEngine.EventSystems;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public static class SRInput
{
    public static bool EscPressed()
    {
#if ENABLE_INPUT_SYSTEM
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) return true;
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
        if (Input.GetKeyDown(KeyCode.Escape)) return true;
#endif
        return false;
    }

    public static void Select(GameObject go)
    {
        if (go && EventSystem.current) EventSystem.current.SetSelectedGameObject(go);
    }
}
