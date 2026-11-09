using UnityEngine;

public static class DemoMaterials
{
    static Shader unlit;

    public static readonly Color Magenta = new Color(1f, 0.28f, 0.62f);
    public static readonly Color Cyan = new Color(0.35f, 0.95f, 1f);
    public static readonly Color Amber = new Color(1f, 0.82f, 0.38f);
    public static readonly Color Asphalt = new Color(0.1f, 0.09f, 0.14f);
    public static readonly Color Sky = new Color(0.07f, 0.01f, 0.12f);
    public static readonly Color FogColor = new Color(0.42f, 0.1f, 0.38f);

    public static Material Unlit(Color color)
    {
        Shader shader = UnlitShader();
        Material mat = new Material(shader);
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
        if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
        if (mat.HasProperty("_Cull")) mat.SetInt("_Cull", 0);
        return mat;
    }

    public static Material UnlitTextured(Texture texture)
    {
        Material mat = Unlit(Color.white);
        if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", texture);
        if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", texture);
        return mat;
    }

    public static void Paint(Renderer renderer, Color color)
    {
        if (renderer == null) return;
        renderer.sharedMaterial = Unlit(color);
    }

    static Shader UnlitShader()
    {
        if (unlit != null) return unlit;
        unlit = Shader.Find("Universal Render Pipeline/Unlit");
        if (unlit == null) unlit = Shader.Find("Unlit/Color");
        if (unlit == null) unlit = Shader.Find("Sprites/Default");
        return unlit;
    }
}
