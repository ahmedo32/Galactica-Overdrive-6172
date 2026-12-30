using UnityEngine;

/// <summary>Camera-facing pixel art over the original, unchanged hazard collider.</summary>
[DefaultExecutionOrder(200)]
public class PixelHazard : MonoBehaviour
{
    public enum Kind { Orb, Bomb, Barrier }

    static readonly Sprite[] sprites = new Sprite[3];
    SpriteRenderer visual;

    public static PixelHazard Attach(GameObject target, Kind kind)
    {
        PixelHazard existing = target.GetComponent<PixelHazard>();
        if (existing != null) return existing;
        PixelHazard hazard = target.AddComponent<PixelHazard>();
        hazard.Build(kind);
        return hazard;
    }

    void Build(Kind kind)
    {
        foreach (MeshRenderer mesh in GetComponentsInChildren<MeshRenderer>())
            mesh.forceRenderingOff = true;

        int index = (int)kind;
        if (sprites[index] == null) sprites[index] = Draw(kind);
        visual = new GameObject(kind + " Pixel Art").AddComponent<SpriteRenderer>();
        visual.sprite = sprites[index];
    }

    public void SetStunned(bool stunned)
    {
        if (visual != null)
            visual.color = stunned ? new Color(0.52f, 0.58f, 0.65f) : Color.white;
    }

    void LateUpdate()
    {
        if (visual == null || Camera.main == null) return;
        Vector3 scale = transform.lossyScale;
        visual.transform.localScale = new Vector3(Mathf.Abs(scale.x), Mathf.Abs(scale.y), 1f);
        visual.transform.SetPositionAndRotation(transform.position, Camera.main.transform.rotation);
    }

    void OnEnable()
    {
        if (visual != null) visual.gameObject.SetActive(true);
    }

    void OnDisable()
    {
        if (visual != null) visual.gameObject.SetActive(false);
    }

    void OnDestroy()
    {
        if (visual != null) Destroy(visual.gameObject);
    }

    static Sprite Draw(Kind kind)
    {
        const int size = 32;
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp
        };
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
            texture.SetPixel(x, y, Pixel(kind, x, y));
        texture.Apply();
        return Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), size);
    }

    static Color Pixel(Kind kind, int x, int y)
    {
        Color ink = new Color(0.035f, 0.025f, 0.075f);
        Color shell = new Color(0.16f, 0.14f, 0.26f);
        Color light = new Color(0.42f, 0.43f, 0.56f);
        Color amber = new Color(1f, 0.68f, 0.22f);
        Color red = new Color(1f, 0.22f, 0.22f);
        float dx = x - 15.5f;
        float dy = y - 15.5f;
        float radius = Mathf.Sqrt(dx * dx + dy * dy);

        if (kind == Kind.Barrier)
        {
            if (x < 2 || x > 29 || y < 5 || y > 26 || (x < 5 || x > 26) && (y < 8 || y > 23))
                return Color.clear;
            if (x < 4 || x > 27 || y < 7 || y > 24) return ink;
            if (y < 10 || y > 21) return shell;
            return ((x + y) / 5) % 2 == 0 ? amber : shell;
        }

        if (radius > 14f) return Color.clear;
        if (radius > 12f) return ink;
        if (kind == Kind.Bomb)
        {
            if (radius > 10f) return red;
            if (Mathf.Abs(dy) < 2f) return amber;
            if (radius < 4f) return new Color(1f, 0.9f, 0.62f);
            return dy > 4f && dx < 0f ? light : shell;
        }

        if (radius > 10f) return new Color(0.75f, 0.18f, 0.58f);
        if (Mathf.Abs(dy) < 5f && Mathf.Abs(dx) < 8f)
        {
            if (Mathf.Abs(dy) > 3f || Mathf.Abs(dx) > 6f) return ink;
            if (Mathf.Abs(dx) < 2f) return Color.white;
            return DemoMaterials.Cyan;
        }
        return dy > 3f && dx < 0f ? light : shell;
    }
}
