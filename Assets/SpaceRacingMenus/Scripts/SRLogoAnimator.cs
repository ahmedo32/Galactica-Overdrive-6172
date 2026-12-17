using UnityEngine;
using UnityEngine.UI;

/// <summary>Plays the logo GIF frames on a UI Image (works while the game is paused).</summary>
[RequireComponent(typeof(Image))]
public class SRLogoAnimator : MonoBehaviour
{
    public Sprite[] frames;
    public float secondsPerFrame = 0.1f;

    Image image;

    void Awake() { image = GetComponent<Image>(); }

    void Update()
    {
        if (frames == null || frames.Length == 0) return;
        int i = (int)(Time.unscaledTime / secondsPerFrame) % frames.Length;
        image.sprite = frames[i];
    }
}
