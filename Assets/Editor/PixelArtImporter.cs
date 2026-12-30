using UnityEditor;
using UnityEngine;

// Keeps the portraits crisp and the in-game planets transparent.
public class PixelArtImporter : AssetPostprocessor
{
    public override uint GetVersion() => 4;

    void OnPreprocessAsset()
    {
        // Smooth font rendering would blur the pixel fonts.
        if (assetImporter is TrueTypeFontImporter font && assetPath.StartsWith("Assets/Resources/Fonts/"))
            font.fontRenderingMode = FontRenderingMode.HintedRaster;
    }

    void OnPreprocessTexture()
    {
        TextureImporter importer = (TextureImporter)assetImporter;
        if (assetPath.StartsWith("Assets/Resources/Portraits/") || assetPath.StartsWith("Assets/Resources/Cars/")
            || assetPath.StartsWith("Assets/Resources/Sprites/"))
        {
            importer.filterMode = FilterMode.Point;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
        }
        else if (assetPath.StartsWith("Assets/Resources/Backgrounds/"))
        {
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.wrapMode = assetPath.Contains("/Planet") ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
        }
    }
}
