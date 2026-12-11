using System.Collections.Generic;
using UnityEngine;

namespace CardDungeon
{
    // One call per spawned model: Toonify.Apply(root, outline: true).
    // Standard -> Toon/ToonOutline, FloorTile -> ToonFloorTile. Materials are cloned once per source and shared,
    // keeping their names (WheelStandTint matches "WheelAccent*") and values; property blocks keep working.
    public static class Toonify
    {
        static readonly Dictionary<(Material, bool), Material> clones = new();
        static Shader toon, toonOutline, toonFloor;

        public static void Apply(GameObject root, bool outline = true, bool floor = true)
        {
            if (!toon) { toon = Shader.Find("CardDungeon/Toon"); toonOutline = Shader.Find("CardDungeon/ToonOutline"); toonFloor = Shader.Find("CardDungeon/ToonFloorTile"); }
            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
            {
                if (r is SpriteRenderer) continue;
                var mats = r.sharedMaterials; bool any = false, usesOutline = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    var m = mats[i]; if (!m) continue;
                    var to = m.shader.name switch
                    {
                        "Standard" => outline ? toonOutline : toon,
                        "CardDungeon/FloorTile" => floor ? toonFloor : null, // floor=false keeps the plain tile floor (no light-band edges)
                        _ => null
                    };
                    if (!to) continue;
                    if (!clones.TryGetValue((m, outline), out var c))
                        clones[(m, outline)] = c = new Material(m) { name = m.name, shader = to };
                    mats[i] = c; any = true; usesOutline |= to == toonOutline;
                }
                if (!any) continue;
                r.sharedMaterials = mats;
                if (usesOutline && r.TryGetComponent<MeshFilter>(out var mf)) ToonOutlineNormals.Bake(mf.sharedMesh);
            }
        }
    }

    public static class ToonOutlineNormals
    {
        static readonly HashSet<Mesh> done = new();

        // Averages normals of vertices sharing a position into UV3, so the outline doesn't split at hard edges.
        public static void Bake(Mesh mesh)
        {
            if (!mesh || !mesh.isReadable || !done.Add(mesh)) return;
            var v = mesh.vertices; var n = mesh.normals;
            if (n.Length != v.Length) return;
            var sum = new Dictionary<Vector3Int, Vector3>();
            Vector3Int Key(Vector3 p) => Vector3Int.RoundToInt(p * 10000f);
            for (int i = 0; i < v.Length; i++) { var k = Key(v[i]); sum.TryGetValue(k, out var s); sum[k] = s + n[i]; }
            var outN = new List<Vector3>(v.Length);
            for (int i = 0; i < v.Length; i++) outN.Add(sum[Key(v[i])].normalized);
            mesh.SetUVs(3, outN);
        }
    }
}
