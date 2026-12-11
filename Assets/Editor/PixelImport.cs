using UnityEditor;
// Keeps the pixel sprites crisp and at their real size (no power-of-two rescale, no filtering, no compression).
public class PixelImport : AssetPostprocessor
{
    void OnPreprocessTexture()
    {
        var t = (TextureImporter)assetImporter;
        if (assetPath.Contains("Resources/FloorTiles/")) // floor masks are data: linear, repeat, mipmapped (same as FloorTileImport)
        { t.sRGBTexture = false; t.wrapMode = UnityEngine.TextureWrapMode.Repeat; t.mipmapEnabled = true; t.filterMode = UnityEngine.FilterMode.Trilinear; t.anisoLevel = 4; t.maxTextureSize = 512; return; }
        if (!assetPath.Contains("Resources/Pixel")) return;
        t.textureType = TextureImporterType.Default; t.npotScale = TextureImporterNPOTScale.None; t.mipmapEnabled = false;
        t.filterMode = UnityEngine.FilterMode.Point; t.textureCompression = TextureImporterCompression.Uncompressed; t.alphaIsTransparency = true;
    }
}
