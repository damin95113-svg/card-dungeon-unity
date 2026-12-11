using System.Linq;
using UnityEditor;
using UnityEngine;
// KayKit test: character + animation FBX import as Legacy so separate animation files can be played on the mannequin by name.
public class KayKitImport : AssetPostprocessor
{
    void OnPreprocessModel()
    {
        if (!assetPath.Contains("/KayKit/")) return;
        var m = (ModelImporter)assetImporter;
        m.animationType = ModelImporterAnimationType.Legacy;
        m.importAnimation = !assetPath.Contains("Mannequin");
        m.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
    }
    [MenuItem("Tools/KayKit Dump")]
    public static void Dump()
    {
        AssetDatabase.Refresh();
        foreach (var p in AssetDatabase.FindAssets("t:Model", new[] { "Assets/Resources/KayKit" }).Select(AssetDatabase.GUIDToAssetPath))
        {
            var clips = AssetDatabase.LoadAllAssetsAtPath(p).OfType<AnimationClip>().Where(c => !c.name.StartsWith("__preview")).Select(c => c.name + "(" + c.length.ToString("0.00") + ")");
            Debug.Log("KK " + p + " :: " + string.Join(", ", clips));
            var go = AssetDatabase.LoadAssetAtPath<GameObject>(p);
            foreach (var r in go.GetComponentsInChildren<Renderer>()) Debug.Log("KK R " + r.name + " " + r.GetType().Name + " bounds " + r.bounds + " mats " + string.Join(",", r.sharedMaterials.Select(x => x ? x.name + "/" + x.shader.name + "/" + (x.mainTexture ? x.mainTexture.name : "-") : "null")));
        }
    }
}
