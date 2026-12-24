#if UNITY_EDITOR
using UnityEditor;

/// İnsan dokularının içe aktarma ayarları.
public sealed class HumanTextures : AssetPostprocessor
{
    void OnPreprocessTexture()
    {
        if (!assetPath.Contains("Hamal/Resources/Humans/")) return; var t = (TextureImporter)assetImporter; t.maxTextureSize = 2048; t.mipmapEnabled = true; t.anisoLevel = 8; t.textureCompression = TextureImporterCompression.CompressedHQ; if (assetPath.Contains("_normal")) t.sRGBTexture = false;
        if (assetPath.EndsWith(".png")) { t.alphaIsTransparency = true; t.mipMapsPreserveCoverage = true; t.alphaTestReferenceValue = .4f; t.wrapMode = UnityEngine.TextureWrapMode.Clamp; }
    }
}
#endif
