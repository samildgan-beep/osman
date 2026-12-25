#if UNITY_EDITOR
using UnityEditor;

/// İnsan ve hazır eşya dokularının içe aktarma ayarları.
public sealed class HumanTextures : AssetPostprocessor
{
    /// Ayar değişince Unity dokuları kendiliğinden yeniden içe aktarır.
    public override uint GetVersion() { return 2; }
    void OnPreprocessTexture()
    {
        bool model = assetPath.Contains("Hamal/Resources/Models/"); if (!model && !assetPath.Contains("Hamal/Resources/Humans/")) return; var t = (TextureImporter)assetImporter; t.maxTextureSize = 2048; t.mipmapEnabled = true; t.anisoLevel = 8; t.textureCompression = TextureImporterCompression.CompressedHQ; if (assetPath.Contains("/suitn_") || model && (assetPath.EndsWith("_n.jpg") || assetPath.EndsWith("_m.jpg"))) t.sRGBTexture = false;
        if (assetPath.EndsWith(".png")) { t.alphaIsTransparency = true; t.mipMapsPreserveCoverage = true; t.alphaTestReferenceValue = .4f; if (!model) t.wrapMode = UnityEngine.TextureWrapMode.Clamp; }
    }
}
#endif
