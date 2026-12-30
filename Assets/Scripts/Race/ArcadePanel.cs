using UnityEngine;
using UnityEngine.UI;

/// <summary>Shared, non-interactive trim for the arcade interface.</summary>
public static class ArcadePanel
{
    static Sprite panelSprite;

    public static Image Style(Image panel, Color accent, bool compact = false)
    {
        if (panelSprite == null) panelSprite = CreateSprite();
        panel.sprite = panelSprite;
        panel.type = Image.Type.Sliced;

        Image stripe = Line(panel.transform, "Accent", accent);
        RectTransform stripeRect = stripe.rectTransform;
        stripeRect.anchorMin = new Vector2(0f, 0f);
        stripeRect.anchorMax = new Vector2(0f, 1f);
        stripeRect.pivot = new Vector2(0f, 0.5f);
        stripeRect.offsetMin = new Vector2(0f, compact ? 9f : 14f);
        stripeRect.offsetMax = new Vector2(compact ? 4f : 5f, compact ? -9f : -14f);

        Image edge = Line(panel.transform, "TopEdge", new Color(accent.r, accent.g, accent.b, 0.45f));
        RectTransform edgeRect = edge.rectTransform;
        edgeRect.anchorMin = new Vector2(0f, 1f);
        edgeRect.anchorMax = new Vector2(1f, 1f);
        edgeRect.pivot = new Vector2(0.5f, 1f);
        edgeRect.offsetMin = new Vector2(compact ? 12f : 18f, -3f);
        edgeRect.offsetMax = new Vector2(compact ? -12f : -18f, -1f);
        return stripe;
    }

    static Image Line(Transform parent, string name, Color color)
    {
        Image line = new GameObject(name).AddComponent<Image>();
        line.transform.SetParent(parent, false);
        line.color = color;
        line.raycastTarget = false;
        return line;
    }

    static Sprite CreateSprite()
    {
        const int size = 16;
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp
        };
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            int cornerX = Mathf.Min(x, size - 1 - x);
            int cornerY = Mathf.Min(y, size - 1 - y);
            bool cut = cornerX + cornerY < 3;
            texture.SetPixel(x, y, cut ? Color.clear : Color.white);
        }
        texture.Apply();
        return Sprite.Create(texture, new Rect(0f, 0f, size, size),
            new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect,
            new Vector4(4f, 4f, 4f, 4f));
    }
}
