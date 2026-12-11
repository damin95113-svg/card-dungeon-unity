using UnityEditor;

// Floor tile masks are data, not colour: import linear, repeat-wrapped, mipmapped.
class FloorTileImport : AssetPostprocessor
{
    void OnPreprocessTexture()
    {
        if (!assetPath.Contains("Textures/FloorTiles/FloorTile_") || !assetPath.EndsWith("_mask.png")) return;
        var t = (TextureImporter)assetImporter;
        t.sRGBTexture = false;
        t.wrapMode = UnityEngine.TextureWrapMode.Repeat;
        t.mipmapEnabled = true;
        t.filterMode = UnityEngine.FilterMode.Trilinear;
        t.anisoLevel = 4;
        t.maxTextureSize = 512;
    }
}
