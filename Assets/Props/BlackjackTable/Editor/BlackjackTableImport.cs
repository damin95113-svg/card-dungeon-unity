// Unity's OBJ importer drops every Kd colour and puts a map_Kd texture on ALL materials, so the .mtl has no map_Kd
// and this puts the felt texture (bj_felt.png next to the .obj) on the Felt material only.
using UnityEditor;
using UnityEngine;

class BlackjackTableImport : AssetPostprocessor
{
    public override uint GetVersion() => 1; // bump to reimport
    void OnPostprocessModel(GameObject g)
    {
        if (!assetPath.EndsWith("blackjack_table.obj")) return;
        var tex = System.IO.Path.GetDirectoryName(assetPath).Replace('\\', '/') + "/bj_felt.png";
        context.DependsOnSourceAsset(tex);
        var t = AssetDatabase.LoadAssetAtPath<Texture2D>(tex);
        if (!t) Debug.LogWarning("BlackjackTableImport: felt texture not imported yet: " + tex);
        foreach (var r in g.GetComponentsInChildren<Renderer>())
            foreach (var m in r.sharedMaterials) if (m && m.name == "Felt") m.mainTexture = t;
    }
}
